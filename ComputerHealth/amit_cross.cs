// amit_cross.cs - Amit Helper "Mouse and keyboard across two computers" (the crossing engine). Added 2026-12-01 (Ryan).
// Compiled by the bridge together with amit_whisper.cs (Add-Type), so it is part of the one shared Helper, not a new program or port.
// The engine is OFF until the person switches it on. It only talks to computers it has been paired with.
//   Same Hub login on both computers: no code. The Hub gives both Helpers one shared secret (Hub table hel_crossing); both computers can lead.
//   Different logins (a guest): the OWNER of the computer to be controlled makes a code with a lifetime (default 8 hours, or this session only, or until turned off).
//   The owner's Helper enforces that time. A guest pairing works ONE way only: the guest leads, the owner's computer receives.
// Messages on the local network (UDP 48731) are encrypted (AES-256) and signed (HMAC-SHA256). Prototype it was proven from: AmitHelper\Previews\MouseCross\MouseCross2.ps1.
// Compile rule: the bridge compiles with warnings as errors (no unused variables or fields).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

public class CrossKeys { public byte[] Enc; public byte[] Mac; }

public static class AmitCross
{
    const int PORT = 48731;
    delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out XPOINT p);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int dx, int dy, uint d, UIntPtr e);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string n);
    [StructLayout(LayoutKind.Sequential)] struct XPOINT { public int X; public int Y; }

    // ---------------------------------------------------------------- what is remembered
    class Pair
    {
        public string Id, Kind, Peer, Side, Role;      // Kind: account | guest ; Role: both | lead | receive ; Side: where the peer sits (account/lead pairings)
        public long Expires;                           // unix seconds, 0 = never
        public bool Session;                           // ends when the Helper stops or contact is lost for 5 minutes
        public CrossKeys Keys;
        public IPAddress Ip;
        public DateTime LastSeen = DateTime.MinValue;
        public bool Confirmed = true;                  // a guest pairing is confirmed once the owner answers
        public DateTime Created = DateTime.UtcNow;
    }
    class Offer { public string Id; public long Expires; public bool Session; public CrossKeys Keys; }

    static readonly object sync = new object();
    static List<Pair> pairs = new List<Pair>();
    static List<Offer> offers = new List<Offer>();
    static bool enabled = false;
    static bool loaded = false;
    static Thread engine;
    static volatile bool stopFlag;
    static string stateWord = "off";                   // off | idle | leading | receiving
    static string stateNote = "";
    static string myName = Environment.MachineName;
    static Dictionary<string, IPAddress> nearby = new Dictionary<string, IPAddress>();
    static Dictionary<string, DateTime> nearbySeen = new Dictionary<string, DateTime>();

    static string Dir() { string d = Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? Path.GetTempPath(), "AmitComputerHealth"); try { Directory.CreateDirectory(d); } catch { } return d; }
    static string CfgFile() { return Path.Combine(Dir(), "cross.txt"); }
    static string LogFile() { return Path.Combine(Dir(), "cross_log.txt"); }
    static void Log(string s)
    {
        try
        {
            string f = LogFile();
            FileInfo fi = new FileInfo(f);
            if (fi.Exists && fi.Length > 100000) File.Delete(f);
            File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + s + "\r\n");
        }
        catch { }
    }

    static long Now() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; }
    static string Hex(byte[] b) { StringBuilder sb = new StringBuilder(); for (int i = 0; i < b.Length; i++) sb.Append(b[i].ToString("x2")); return sb.ToString(); }
    static byte[] FromHex(string s) { byte[] b = new byte[s.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16); return b; }
    static string RandHex(int bytes) { byte[] b = new byte[bytes]; using (RNGCryptoServiceProvider r = new RNGCryptoServiceProvider()) { r.GetBytes(b); } return Hex(b); }
    static string J(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " "); }

    static CrossKeys FromSecret(string secret)
    {
        using (SHA256 h = SHA256.Create())
        {
            CrossKeys k = new CrossKeys();
            k.Enc = h.ComputeHash(Encoding.UTF8.GetBytes("enc|" + secret));
            k.Mac = h.ComputeHash(Encoding.UTF8.GetBytes("mac|" + secret));
            return k;
        }
    }
    static CrossKeys FromCode(string code)
    {
        using (Rfc2898DeriveBytes d = new Rfc2898DeriveBytes(code, Encoding.UTF8.GetBytes("AmitCross.guest.v1"), 100000))
        {
            CrossKeys k = new CrossKeys();
            k.Enc = d.GetBytes(32);
            k.Mac = d.GetBytes(32);
            return k;
        }
    }

    static void Load()
    {
        lock (sync)
        {
            if (loaded) return;
            loaded = true;
            try
            {
                string f = CfgFile();
                if (!File.Exists(f)) return;
                foreach (string line in File.ReadAllLines(f))
                {
                    if (line.StartsWith("enabled=")) enabled = line.Substring(8).Trim() == "1";
                    else if (line.StartsWith("pair="))
                    {
                        string[] p = line.Substring(5).Split('|');
                        if (p.Length < 9) continue;
                        Pair x = new Pair();
                        x.Id = p[0]; x.Kind = p[1]; x.Peer = p[2]; x.Side = p[3]; x.Role = p[4];
                        long.TryParse(p[5], out x.Expires);
                        x.Session = p[6] == "1";
                        x.Keys = new CrossKeys(); x.Keys.Enc = FromHex(p[7]); x.Keys.Mac = FromHex(p[8]);
                        if (x.Session) continue;           // a session pairing never survives a restart
                        pairs.Add(x);
                    }
                    else if (line.StartsWith("offer="))
                    {
                        string[] p = line.Substring(6).Split('|');
                        if (p.Length < 5) continue;
                        Offer o = new Offer(); o.Id = p[0];
                        long.TryParse(p[1], out o.Expires);
                        o.Session = p[2] == "1";
                        o.Keys = new CrossKeys(); o.Keys.Enc = FromHex(p[3]); o.Keys.Mac = FromHex(p[4]);
                        if (o.Session) continue;
                        offers.Add(o);
                    }
                }
            }
            catch (Exception ex) { Log("load failed: " + ex.Message); }
        }
    }
    static void Save()
    {
        try
        {
            StringBuilder sb = new StringBuilder();
            lock (sync)
            {
                sb.Append("enabled=").Append(enabled ? "1" : "0").Append("\r\n");
                foreach (Pair x in pairs)
                    if (x.Confirmed) sb.Append("pair=").Append(x.Id).Append("|").Append(x.Kind).Append("|").Append(x.Peer).Append("|").Append(x.Side).Append("|").Append(x.Role).Append("|").Append(x.Expires).Append("|").Append(x.Session ? "1" : "0").Append("|").Append(Hex(x.Keys.Enc)).Append("|").Append(Hex(x.Keys.Mac)).Append("\r\n");
                foreach (Offer o in offers)
                    sb.Append("offer=").Append(o.Id).Append("|").Append(o.Expires).Append("|").Append(o.Session ? "1" : "0").Append("|").Append(Hex(o.Keys.Enc)).Append("|").Append(Hex(o.Keys.Mac)).Append("\r\n");
            }
            File.WriteAllText(CfgFile(), sb.ToString());
        }
        catch (Exception ex) { Log("save failed: " + ex.Message); }
    }

    // ---------------------------------------------------------------- packets (same format as the prototype)
    static long lastTicks = 0;
    static long NextSeq() { long t = DateTime.UtcNow.Ticks; if (t <= lastTicks) t = lastTicks + 1; lastTicks = t; return t; }
    static string MacOf(byte[] key, string body)
    {
        using (HMACSHA256 h = new HMACSHA256(key))
        {
            byte[] b = h.ComputeHash(Encoding.UTF8.GetBytes(body));
            return Hex(b).Substring(0, 32);
        }
    }
    static bool SameText(string a, string b) { if (a.Length != b.Length) return false; int r = 0; for (int i = 0; i < a.Length; i++) r |= a[i] ^ b[i]; return r == 0; }

    static byte[] Build(string type, string payload, CrossKeys k)
    {
        if (k == null) return Encoding.UTF8.GetBytes("MC1|HELLO|" + payload);
        byte[] pt = Encoding.UTF8.GetBytes(type + "|" + NextSeq() + "|" + payload);
        using (Aes aes = Aes.Create())
        {
            aes.Key = k.Enc; aes.GenerateIV();
            byte[] ct;
            using (ICryptoTransform t = aes.CreateEncryptor()) { ct = t.TransformFinalBlock(pt, 0, pt.Length); }
            byte[] all = new byte[16 + ct.Length];
            Buffer.BlockCopy(aes.IV, 0, all, 0, 16);
            Buffer.BlockCopy(ct, 0, all, 16, ct.Length);
            string b64 = Convert.ToBase64String(all);
            return Encoding.UTF8.GetBytes("MC2|" + b64 + "|" + MacOf(k.Mac, b64));
        }
    }
    static bool Open(byte[] data, CrossKeys k, out string type, out long seq, out string payload)
    {
        type = ""; seq = 0; payload = "";
        string[] p = Encoding.UTF8.GetString(data).Split('|');
        if (p.Length != 3 || p[0] != "MC2") return false;
        if (!SameText(MacOf(k.Mac, p[1]), p[2])) return false;
        try
        {
            byte[] all = Convert.FromBase64String(p[1]);
            if (all.Length < 32) return false;
            byte[] iv = new byte[16]; Buffer.BlockCopy(all, 0, iv, 0, 16);
            byte[] ct = new byte[all.Length - 16]; Buffer.BlockCopy(all, 16, ct, 0, ct.Length);
            byte[] pt;
            using (Aes aes = Aes.Create())
            {
                aes.Key = k.Enc; aes.IV = iv;
                using (ICryptoTransform t = aes.CreateDecryptor()) { pt = t.TransformFinalBlock(ct, 0, ct.Length); }
            }
            string[] parts = Encoding.UTF8.GetString(pt).Split(new char[] { '|' }, 3);
            if (parts.Length != 3) return false;
            type = parts[0]; payload = parts[2];
            return long.TryParse(parts[1], out seq);
        }
        catch { return false; }
    }

    public static string SelfTest()
    {
        CrossKeys a = FromSecret("test-secret-1"), b = FromSecret("test-secret-2");
        byte[] pk = Build("KEY", "65,30,0,0", a);
        string t; long s; string p;
        bool good = Open(pk, a, out t, out s, out p) && t == "KEY" && p == "65,30,0,0";
        bool bad = Open(pk, b, out t, out s, out p);
        bool plain = Encoding.UTF8.GetString(pk).Contains("KEY");
        return "right key " + good + ", wrong key rejected " + (!bad) + ", readable on the wire " + plain;
    }

    // ---------------------------------------------------------------- public API (called by the bridge routes)
    public static string Status()
    {
        Load();
        StringBuilder sb = new StringBuilder("{\"ok\":true,\"enabled\":" + (enabled ? "true" : "false") + ",\"state\":\"" + J(stateWord) + "\",\"note\":\"" + J(stateNote) + "\",\"computer\":\"" + J(myName) + "\",\"pairs\":[");
        lock (sync)
        {
            bool first = true;
            foreach (Pair x in pairs)
            {
                if (!first) sb.Append(","); first = false;
                bool online = x.LastSeen != DateTime.MinValue && (DateTime.UtcNow - x.LastSeen).TotalSeconds < 15;
                sb.Append("{\"id\":\"" + x.Id + "\",\"kind\":\"" + x.Kind + "\",\"peer\":\"" + J(x.Peer) + "\",\"side\":\"" + J(x.Side) + "\",\"role\":\"" + x.Role + "\",\"expires\":" + x.Expires + ",\"session\":" + (x.Session ? "true" : "false") + ",\"confirmed\":" + (x.Confirmed ? "true" : "false") + ",\"online\":" + (online ? "true" : "false") + "}");
            }
            sb.Append("],\"offers\":[");
            first = true;
            foreach (Offer o in offers)
            {
                if (!first) sb.Append(","); first = false;
                sb.Append("{\"id\":\"" + o.Id + "\",\"expires\":" + o.Expires + ",\"session\":" + (o.Session ? "true" : "false") + "}");
            }
            sb.Append("],\"nearby\":[");
            first = true;
            foreach (KeyValuePair<string, IPAddress> kv in nearby)
            {
                DateTime seen; if (!nearbySeen.TryGetValue(kv.Key, out seen) || (DateTime.UtcNow - seen).TotalSeconds > 20) continue;
                if (!first) sb.Append(","); first = false;
                sb.Append("\"" + J(kv.Key) + "\"");
            }
            sb.Append("]}");
        }
        return sb.ToString();
    }

    public static string SetEnabled(bool on)
    {
        Load();
        lock (sync) { enabled = on; }
        Save();
        if (on) { stateNote = ""; StartEngine(); } else StopEngine("switched off");
        return Status();
    }

    // Same login: the Hub passes this computer's view. peer = the other computer's name, side = where it sits seen from THIS computer.
    public static string PairAccount(string peer, string secret, string side)
    {
        Load();
        if (string.IsNullOrEmpty(peer) || string.IsNullOrEmpty(secret) || secret.Length < 16) return "{\"ok\":false,\"reason\":\"missing details\"}";
        if (side != "right" && side != "left" && side != "above" && side != "below") return "{\"ok\":false,\"reason\":\"bad side\"}";
        lock (sync)
        {
            Pair keep = null;
            foreach (Pair x in pairs) if (x.Kind == "account" && x.Peer == peer) keep = x;
            if (keep == null) { keep = new Pair(); keep.Id = RandHex(6); keep.Kind = "account"; pairs.Add(keep); }
            keep.Peer = peer; keep.Side = side; keep.Role = "both"; keep.Expires = 0; keep.Session = false; keep.Keys = FromSecret(secret);
        }
        Save();
        if (enabled) StartEngine();
        return Status();
    }

    // Guest case, OWNER side: make a code. minutes: >0 = that long, 0 = until turned off, -1 = this session only. Default chosen by the screen: 480 (8 hours).
    public static string MakeOffer(int minutes)
    {
        Load();
        byte[] rnd = new byte[4];
        using (RNGCryptoServiceProvider r = new RNGCryptoServiceProvider()) { r.GetBytes(rnd); }
        string code = (BitConverter.ToUInt32(rnd, 0) % 100000000u).ToString("D8");
        Offer o = new Offer(); o.Id = RandHex(6); o.Session = minutes < 0; o.Expires = minutes > 0 ? Now() + minutes * 60L : 0; o.Keys = FromCode(code);
        lock (sync) { offers.Add(o); }
        Save();
        if (enabled) StartEngine();
        return "{\"ok\":true,\"code\":\"" + code + "\",\"id\":\"" + o.Id + "\",\"expires\":" + o.Expires + ",\"session\":" + (o.Session ? "true" : "false") + "}";
    }

    // Guest case, GUEST side: type the owner's code. peer = the owner's computer name (from Nearby), side = where that computer sits seen from here.
    public static string AcceptCode(string peer, string code, string side)
    {
        Load();
        code = (code ?? "").Replace(" ", "").Trim();
        if (string.IsNullOrEmpty(peer) || code.Length != 8) return "{\"ok\":false,\"reason\":\"need the computer and the 8-digit code\"}";
        if (side != "right" && side != "left" && side != "above" && side != "below") return "{\"ok\":false,\"reason\":\"bad side\"}";
        Pair x = new Pair(); x.Id = RandHex(6); x.Kind = "guest"; x.Peer = peer; x.Side = side; x.Role = "lead"; x.Keys = FromCode(code); x.Confirmed = false;
        lock (sync)
        {
            IPAddress ip; if (nearby.TryGetValue(peer, out ip)) x.Ip = ip;
            pairs.Add(x);
        }
        if (!enabled) { lock (sync) { enabled = true; } }
        Save();
        StartEngine();
        return Status();
    }

    public static string Remove(string id)
    {
        Load();
        lock (sync) { pairs.RemoveAll(delegate(Pair p) { return p.Id == id; }); offers.RemoveAll(delegate(Offer o) { return o.Id == id; }); }
        Save();
        return Status();
    }

    // ---------------------------------------------------------------- the engine
    public static void StartEngine()
    {
        Load();
        lock (sync)
        {
            // 2.62: a switched-on computer ALWAYS listens and announces itself, even with no pairing yet, so computers can find each other (Computers nearby)
            if (!enabled) return;
            if (engine != null && engine.IsAlive) return;
            stopFlag = false;
            engine = new Thread(Loop);
            engine.SetApartmentState(ApartmentState.STA);
            engine.IsBackground = true;
            engine.Name = "AmitCross";
            engine.Start();
        }
    }
    public static void StopEngine(string why)
    {
        stopFlag = true;
        Log("stopping: " + why);
        Thread t = engine;
        if (t != null && t.IsAlive) { try { t.Join(2500); } catch { } }
        stateWord = "off"; stateNote = why;
        lock (sync) { pairs.RemoveAll(delegate(Pair p) { return p.Session; }); offers.RemoveAll(delegate(Offer o) { return o.Session; }); }
        Save();
    }

    // state of the engine thread
    static UdpClient udp;
    static Form cover;
    static HashSet<int> pressed = new HashSet<int>();
    static string lastClip = null;
    static long lastSeqIn = 0;

    // leading
    static bool leading;
    static Pair leadPair;
    static string leadSide;
    static bool gotAck;
    static DateTime lastPong = DateTime.UtcNow, lastPingOut = DateTime.UtcNow, cooldown = DateTime.MinValue;
    static double returnFrac = -1;
    static bool quitCombo, ctrlDown, altDown;
    static IntPtr kbHook = IntPtr.Zero, msHook = IntPtr.Zero;
    static HookProc kbDel = new HookProc(KbProc);
    static HookProc msDel = new HookProc(MsProc);
    // receiving
    static bool receiving;
    static Pair recvPair;
    static string entrySide;
    static IPEndPoint recvFrom;
    static int overshoot;
    static DateTime lastLeaderPacket = DateTime.MinValue;

    static bool KeyDown(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }
    static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
    static string Inv(double d) { return d.ToString(System.Globalization.CultureInfo.InvariantCulture); }
    static double ParseD(string s) { double d; if (!double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) d = 0.5; return d; }
    static string Opposite(string s) { return s == "right" ? "left" : (s == "left" ? "right" : (s == "above" ? "below" : "above")); }

    static bool AtEdge(string side, XPOINT p, Rectangle s)
    {
        if (side == "right") return p.X >= s.Right - 1;
        if (side == "left") return p.X <= s.Left;
        if (side == "above") return p.Y <= s.Top;
        return p.Y >= s.Bottom - 1;
    }
    static double EdgeFrac(string side, XPOINT p, Rectangle s)
    {
        if (side == "right" || side == "left") return (double)(p.Y - s.Top) / s.Height;
        return (double)(p.X - s.Left) / s.Width;
    }
    // put the pointer just inside the screen at the given edge, at fraction f along it
    static void PlaceAt(string side, double f, Rectangle s, int inset)
    {
        int along = (side == "right" || side == "left") ? Clamp((int)(f * s.Height), 0, s.Height - 1) + s.Top : Clamp((int)(f * s.Width), 0, s.Width - 1) + s.Left;
        if (side == "left") SetCursorPos(s.Left + inset, along);
        else if (side == "right") SetCursorPos(s.Right - 1 - inset, along);
        else if (side == "above") SetCursorPos(along, s.Top + inset);
        else SetCursorPos(along, s.Bottom - 1 - inset);
    }
    // how far the pointer is pushing back out through the entry edge
    static int PushOut(string side, XPOINT p, int dx, int dy, Rectangle s)
    {
        if (side == "left") return (p.X + dx <= s.Left && dx < 0) ? -dx : 0;
        if (side == "right") return (p.X + dx >= s.Right - 1 && dx > 0) ? dx : 0;
        if (side == "above") return (p.Y + dy <= s.Top && dy < 0) ? -dy : 0;
        return (p.Y + dy >= s.Bottom - 1 && dy > 0) ? dy : 0;
    }

    // 2.62: remember which buttons the leader really pressed, so handing the mouse back lets go of ONLY those (a lone release can read as a click)
    static bool downL, downR, downM;
    static void ClickButton(string which, bool down)
    {
        uint f = 0;
        if (which == "L") { f = down ? 0x2u : 0x4u; downL = down; } else if (which == "R") { f = down ? 0x8u : 0x10u; downR = down; } else if (which == "M") { f = down ? 0x20u : 0x40u; downM = down; }
        if (f != 0) mouse_event(f, 0, 0, 0, UIntPtr.Zero);
    }
    static void ReleaseAll()
    {
        if (downL) ClickButton("L", false);
        if (downR) ClickButton("R", false);
        if (downM) ClickButton("M", false);
        foreach (int key in pressed) keybd_event((byte)(key & 0xFF), 0, 2u | (((key >> 8) & 1) != 0 ? 1u : 0u), UIntPtr.Zero);
        pressed.Clear();
    }

    static void SendTo(Pair p, IPEndPoint ep, string type, string payload)
    {
        try { byte[] b = Build(type, payload, p.Keys); udp.Send(b, b.Length, ep); } catch { }
    }
    static void SendLead(string type, string payload)
    {
        if (leadPair == null || leadPair.Ip == null) return;
        SendTo(leadPair, new IPEndPoint(leadPair.Ip, PORT), type, payload);
    }

    // 2.62: the clipboard carries text (small, in one message) AND pictures (large, over a second secured connection on port 48732, same keys)
    const int TCPPORT = 48732;
    const int MAXPICTURE = 25 * 1024 * 1024;
    static string lastImgHash = null;
    static long lastImgSeq = 0;
    static Bitmap pendingImg = null;
    static readonly object imgLock = new object();

    static void SendClip(Pair p, IPEndPoint ep)
    {
        string t = null; Image img = null;
        try { if (Clipboard.ContainsText()) t = Clipboard.GetText(); else if (Clipboard.ContainsImage()) img = Clipboard.GetImage(); } catch { }
        if (img != null) { SendImage(p, ep.Address, img); return; }
        if (t == null || t.Length == 0 || t.Length > 20000 || t == lastClip) return;
        lastClip = t;
        SendTo(p, ep, "CLIP", Convert.ToBase64String(Encoding.UTF8.GetBytes(t)));
    }
    static void SetClip(string b64)
    {
        try { string t = Encoding.UTF8.GetString(Convert.FromBase64String(b64)); lastClip = t; Clipboard.SetDataObject(t, true); } catch { }
    }

    static void SendImage(Pair p, IPAddress ip, Image img)
    {
        try
        {
            byte[] png;
            using (MemoryStream ms = new MemoryStream()) { img.Save(ms, ImageFormat.Png); png = ms.ToArray(); }
            img.Dispose();
            if (png.Length > MAXPICTURE) { Log("picture too large to send (" + png.Length + " bytes)"); return; }
            string h; using (MD5 md = MD5.Create()) { h = Hex(md.ComputeHash(png)); }
            if (h == lastImgHash) return;                    // already sent (or it came from the other computer): never echo it back
            lastImgHash = h;
            byte[] pkt = Build("IMG", Convert.ToBase64String(png), p.Keys);
            int pngLen = png.Length;
            ThreadPool.QueueUserWorkItem(delegate(object o)
            {
                try
                {
                    using (TcpClient c = new TcpClient())
                    {
                        c.SendTimeout = 20000;
                        c.Connect(ip, TCPPORT);
                        NetworkStream ns = c.GetStream();
                        byte[] len = BitConverter.GetBytes(pkt.Length);
                        ns.Write(len, 0, 4); ns.Write(pkt, 0, pkt.Length); ns.Flush();
                    }
                    Log("picture sent (" + pngLen + " bytes)");
                }
                catch (Exception ex) { Log("picture not sent: " + ex.Message); }
            });
        }
        catch (Exception ex) { Log("picture error: " + ex.Message); }
    }

    static byte[] ReadN(NetworkStream ns, int n)
    {
        byte[] b = new byte[n]; int got = 0;
        while (got < n) { int r = ns.Read(b, got, n - got); if (r <= 0) throw new IOException("connection closed"); got += r; }
        return b;
    }

    static void TcpLoop()
    {
        TcpListener l;
        try { l = new TcpListener(IPAddress.Any, TCPPORT); l.Start(); }
        catch (Exception ex) { Log("picture port not available: " + ex.Message); return; }
        while (!stopFlag)
        {
            try
            {
                if (!l.Pending()) { Thread.Sleep(100); continue; }
                TcpClient c = l.AcceptTcpClient();
                ThreadPool.QueueUserWorkItem(delegate(object o) { HandleTcp((TcpClient)o); }, c);
            }
            catch { Thread.Sleep(200); }
        }
        try { l.Stop(); } catch { }
    }

    static void HandleTcp(TcpClient c)
    {
        try
        {
            using (c)
            {
                c.ReceiveTimeout = 20000;
                NetworkStream ns = c.GetStream();
                int len = BitConverter.ToInt32(ReadN(ns, 4), 0);
                if (len <= 0 || len > 40 * 1024 * 1024) return;
                byte[] data = ReadN(ns, len);
                string type = "", payload = ""; long seq = 0; bool ok = false;
                lock (sync) { foreach (Pair x in pairs) { if (Open(data, x.Keys, out type, out seq, out payload)) { ok = true; break; } } }
                if (!ok || type != "IMG") return;             // nothing is looked at until the signature and the decryption check out
                if (seq <= lastImgSeq) return;
                lastImgSeq = seq;
                byte[] png = Convert.FromBase64String(payload);
                string h; using (MD5 md = MD5.Create()) { h = Hex(md.ComputeHash(png)); }
                lastImgHash = h;
                Bitmap bmp;
                using (MemoryStream ms = new MemoryStream(png)) { using (Bitmap tmp = new Bitmap(ms)) { bmp = new Bitmap(tmp); } }
                lock (imgLock) { pendingImg = bmp; }
                Log("picture received (" + png.Length + " bytes)");
            }
        }
        catch (Exception ex) { Log("picture not received: " + ex.Message); }
    }

    // the keyboard and mouse hooks, only while this computer is leading
    static IntPtr KbProc(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0 && leading)
        {
            int vk = Marshal.ReadInt32(l, 0), scan = Marshal.ReadInt32(l, 4), fl = Marshal.ReadInt32(l, 8);
            if ((fl & 0x10) == 0)
            {
                int msg = w.ToInt32();
                bool up = (msg == 0x101 || msg == 0x105);
                if (vk == 0xA2 || vk == 0xA3 || vk == 0x11) ctrlDown = !up;
                if (vk == 0xA4 || vk == 0xA5 || vk == 0x12) altDown = !up;
                if (!up && vk == 0x51 && ctrlDown && altDown) { quitCombo = true; return (IntPtr)1; }
                SendLead("KEY", vk + "," + scan + "," + ((fl & 1) != 0 ? 1 : 0) + "," + (up ? 1 : 0));
                return (IntPtr)1;
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, w, l);
    }
    static IntPtr MsProc(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0 && leading)
        {
            int msg = w.ToInt32();
            if (msg == 0x20A || msg == 0x20E)
            {
                int delta = (short)((Marshal.ReadInt32(l, 8) >> 16) & 0xFFFF);
                SendLead(msg == 0x20A ? "WHEEL" : "HWHEEL", delta.ToString());
                return (IntPtr)1;
            }
            string bt = null; bool bdown = false;
            if (msg == 0x201) { bt = "L"; bdown = true; } else if (msg == 0x202) { bt = "L"; }
            else if (msg == 0x204) { bt = "R"; bdown = true; } else if (msg == 0x205) { bt = "R"; }
            else if (msg == 0x207) { bt = "M"; bdown = true; } else if (msg == 0x208) { bt = "M"; }
            if (bt != null) { SendLead(bdown ? "DOWN" : "UP", bt); return (IntPtr)1; }   // swallowed here, so the Helper's own Aurora/bar/menu on THIS computer never see them
        }
        return CallNextHookEx(IntPtr.Zero, code, w, l);
    }

    static void StopLeading(Rectangle scr, double frac, bool sendRelease)
    {
        if (!leading) return;
        leading = false; returnFrac = -1;
        if (sendRelease) SendLead("RELEASE", "");
        if (kbHook != IntPtr.Zero) { UnhookWindowsHookEx(kbHook); kbHook = IntPtr.Zero; }
        if (msHook != IntPtr.Zero) { UnhookWindowsHookEx(msHook); msHook = IntPtr.Zero; }
        try { cover.Hide(); Cursor.Show(); } catch { }
        if (frac >= 0) PlaceAt(leadSide, frac, scr, 3);
        stateWord = "idle"; stateNote = "";
        Thread.Sleep(250);
    }

    static void Loop()
    {
        Log("engine started");
        try { udp = new UdpClient(); udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); udp.Client.Bind(new IPEndPoint(IPAddress.Any, PORT)); udp.EnableBroadcast = true; try { udp.Client.IOControl(-1744830452, new byte[] { 0 }, null); } catch { } }
        catch (Exception ex) { stateWord = "off"; stateNote = "could not open the network port: " + ex.Message; Log(stateNote); return; }
        Thread tcpThread = new Thread(TcpLoop); tcpThread.IsBackground = true; tcpThread.Name = "AmitCrossPictures"; tcpThread.Start();
        cover = new Form();
        cover.FormBorderStyle = FormBorderStyle.None; cover.StartPosition = FormStartPosition.Manual; cover.TopMost = true; cover.ShowInTaskbar = false; cover.Opacity = 0.02; cover.BackColor = Color.Black;
        stateWord = "idle"; stateNote = "";
        DateTime nextHello = DateTime.MinValue, nextHouse = DateTime.MinValue;
        int cx = 0, cy = 0;
        XPOINT p;

        while (!stopFlag)
        {
            try
            {
                Rectangle scr = Screen.PrimaryScreen.Bounds;
                cover.Bounds = scr; cx = scr.Left + scr.Width / 2; cy = scr.Top + scr.Height / 2;
                Application.DoEvents();

                // a picture that arrived from the other computer goes onto this computer's clipboard (it must be done on this STA thread)
                Bitmap pi = null;
                lock (imgLock) { pi = pendingImg; pendingImg = null; }
                if (pi != null) { try { Clipboard.SetDataObject(pi, true); Log("picture placed on the clipboard"); } catch (Exception ex) { Log("could not place the picture: " + ex.Message); } }

                if (DateTime.UtcNow >= nextHello) { try { byte[] h = Build("HELLO", myName, null); udp.Send(h, h.Length, new IPEndPoint(IPAddress.Broadcast, PORT)); } catch { } nextHello = DateTime.UtcNow.AddSeconds(2); }

                if (DateTime.UtcNow >= nextHouse)
                {
                    nextHouse = DateTime.UtcNow.AddSeconds(1);
                    long now = Now(); bool changed = false;
                    lock (sync)
                    {
                        foreach (Pair x in new List<Pair>(pairs))
                        {
                            bool timeUp = x.Expires > 0 && now > x.Expires;
                            bool silent = x.Session && x.LastSeen != DateTime.MinValue && (DateTime.UtcNow - x.LastSeen).TotalSeconds > 300;
                            bool neverAnswered = !x.Confirmed && (DateTime.UtcNow - x.Created).TotalSeconds > 90;
                            if (timeUp || silent || neverAnswered)
                            {
                                pairs.Remove(x); changed = true;
                                if ((leading && leadPair == x) || (receiving && recvPair == x)) { stateNote = "pairing ended"; if (receiving) { receiving = false; ReleaseAll(); } }
                                Log("pairing removed (" + (timeUp ? "time up" : (silent ? "session ended" : "no answer")) + "): " + x.Peer);
                            }
                        }
                        foreach (Offer o in new List<Offer>(offers)) if (o.Expires > 0 && now > o.Expires) { offers.Remove(o); changed = true; }
                    }
                    if (changed) { if (leading && leadPair != null && !pairs.Contains(leadPair)) StopLeading(scr, 0.5, false); Save(); }
                    // a guest asking the owner to confirm: ping until answered
                    lock (sync)
                    {
                        foreach (Pair x in pairs)
                            if (x.Kind == "guest" && x.Role == "lead" && !x.Confirmed && x.Ip != null) SendTo(x, new IPEndPoint(x.Ip, PORT), "PING", myName);
                    }
                }

                // ---- incoming
                while (udp.Client.Available > 0)
                {
                    IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data; try { data = udp.Receive(ref from); } catch { break; }
                    HandlePacket(data, from, scr);
                }

                if (receiving)
                {
                    if ((DateTime.UtcNow - lastLeaderPacket).TotalSeconds > 4) { receiving = false; ReleaseAll(); stateWord = "idle"; stateNote = ""; Log("leader went quiet, handed back"); }
                    Thread.Sleep(2);
                    continue;
                }

                if (!leading)
                {
                    Pair target = null;
                    lock (sync) { foreach (Pair x in pairs) if (x.Role != "receive" && x.Confirmed && x.Ip != null && x.Side != null && x.Side.Length > 0) { target = x; break; } }
                    // watch the edge facing the peer (a pair may appear to sit on any side; only the first usable pairing is watched in this version)
                    if (target != null && DateTime.UtcNow >= cooldown)
                    {
                        GetCursorPos(out p);
                        if (AtEdge(target.Side, p, scr))
                        {
                            leadPair = target; leadSide = target.Side; gotAck = false;
                            SendLead("ENTER", target.Side + "," + Inv(EdgeFrac(target.Side, p, scr)));
                            DateTime until = DateTime.UtcNow.AddMilliseconds(500);
                            while (DateTime.UtcNow < until && !gotAck) { while (udp.Client.Available > 0) { IPEndPoint f2 = new IPEndPoint(IPAddress.Any, 0); byte[] d2; try { d2 = udp.Receive(ref f2); } catch { break; } HandlePacket(d2, f2, scr); } Thread.Sleep(8); }
                            if (gotAck)
                            {
                                kbHook = SetWindowsHookEx(13, kbDel, GetModuleHandle(null), 0);
                                msHook = SetWindowsHookEx(14, msDel, GetModuleHandle(null), 0);
                                if (kbHook == IntPtr.Zero) { SendLead("RELEASE", ""); Log("could not capture the keyboard"); cooldown = DateTime.UtcNow.AddSeconds(5); }
                                else
                                {
                                    leading = true; lastPong = DateTime.UtcNow; lastPingOut = DateTime.UtcNow; returnFrac = -1; quitCombo = false; ctrlDown = false; altDown = false;
                                    cover.Show(); Cursor.Hide(); SetCursorPos(cx, cy);
                                    stateWord = "leading"; stateNote = "mouse and keyboard are on " + target.Peer;
                                    SendClip(leadPair, new IPEndPoint(leadPair.Ip, PORT));
                                }
                            }
                            else { PlaceAt(Opposite(target.Side), EdgeFrac(target.Side, p, scr), scr, 40); cooldown = DateTime.UtcNow.AddSeconds(5); }
                        }
                    }
                    if (KeyDown(0x11) && KeyDown(0x12) && KeyDown(0x51)) { Log("stop keys pressed"); lock (sync) { enabled = false; } Save(); stopFlag = true; }
                    Thread.Sleep(5);
                    continue;
                }

                // ---- leading
                if (quitCombo) { StopLeading(scr, 0.5, true); quitCombo = false; lock (sync) { enabled = false; } Save(); stopFlag = true; continue; }
                if (returnFrac >= 0) { StopLeading(scr, returnFrac, false); continue; }
                if ((DateTime.UtcNow - lastPong).TotalMilliseconds > 3000) { StopLeading(scr, 0.5, false); Log("lost contact, mouse is back here"); continue; }
                GetCursorPos(out p);
                int dx = p.X - cx, dy = p.Y - cy;
                if (dx != 0 || dy != 0) { SetCursorPos(cx, cy); SendLead("MOVE", dx + "," + dy); }
                if ((DateTime.UtcNow - lastPingOut).TotalMilliseconds > 1000) { SendLead("PING", myName); lastPingOut = DateTime.UtcNow; }
                Thread.Sleep(2);
            }
            catch (Exception ex) { Log("loop error: " + ex.Message); Thread.Sleep(200); }
        }
        try { if (leading) StopLeading(Screen.PrimaryScreen.Bounds, 0.5, true); } catch { }
        try { if (receiving) { receiving = false; ReleaseAll(); } } catch { }
        try { cover.Close(); } catch { }
        try { udp.Close(); } catch { }
        stateWord = enabled ? "idle" : "off";
        Log("engine stopped");
    }

    static void HandlePacket(byte[] data, IPEndPoint from, Rectangle scr)
    {
        string head = Encoding.UTF8.GetString(data, 0, Math.Min(data.Length, 16));
        if (head.StartsWith("MC1|HELLO|"))
        {
            string[] hp = Encoding.UTF8.GetString(data).Split('|');
            if (hp.Length == 3 && hp[2] != myName)
            {
                lock (sync)
                {
                    nearby[hp[2]] = from.Address; nearbySeen[hp[2]] = DateTime.UtcNow;
                    foreach (Pair x in pairs) if (x.Peer == hp[2]) x.Ip = from.Address;
                }
            }
            return;
        }
        string type = "", payload = ""; long seq = 0; Pair hit = null; Offer hitOffer = null;
        lock (sync)
        {
            foreach (Pair x in pairs) { if (Open(data, x.Keys, out type, out seq, out payload)) { hit = x; break; } }
            if (hit == null) foreach (Offer o in offers) { if (Open(data, o.Keys, out type, out seq, out payload)) { hitOffer = o; break; } }
        }
        if (hit == null && hitOffer == null) return;

        if (hitOffer != null)
        {
            // a guest's first message: only a PING that carries its computer name is accepted
            if (type != "PING" || string.IsNullOrEmpty(payload)) return;
            Pair np = new Pair(); np.Id = RandHex(6); np.Kind = "guest"; np.Peer = payload; np.Side = ""; np.Role = "receive"; np.Expires = hitOffer.Expires; np.Session = hitOffer.Session; np.Keys = hitOffer.Keys; np.Ip = from.Address; np.LastSeen = DateTime.UtcNow;
            lock (sync) { offers.Remove(hitOffer); pairs.Add(np); }
            Save(); Log("guest paired: " + payload);
            SendTo(np, from, "PONG", "ok|" + np.Expires + "|" + (np.Session ? "1" : "0"));
            return;
        }

        if (seq <= lastSeqIn && type != "PING") return;
        if (type != "PING") lastSeqIn = seq;
        hit.LastSeen = DateTime.UtcNow; hit.Ip = from.Address;

        if (type == "PING") { SendTo(hit, from, "PONG", "ok|" + hit.Expires + "|" + (hit.Session ? "1" : "0")); return; }
        if (type == "PONG")
        {
            lastPong = DateTime.UtcNow;
            string[] pp = payload.Split('|');
            if (!hit.Confirmed && pp.Length >= 3 && pp[0] == "ok") { long.TryParse(pp[1], out hit.Expires); hit.Session = pp[2] == "1"; hit.Confirmed = true; Save(); Log("guest pairing confirmed by " + hit.Peer); }
            return;
        }
        if (type == "ACK") { gotAck = true; lastPong = DateTime.UtcNow; return; }
        if (type == "LEAVE") { if (leading && leadPair == hit) returnFrac = ParseD(payload); return; }
        if (type == "CLIP") { SetClip(payload); return; }

        // everything below means "the peer is controlling THIS computer"
        if (hit.Role == "lead") return;                       // a pairing where this computer only leads never accepts input
        if (type == "ENTER")
        {
            if (leading) return;
            string[] ep = payload.Split(',');
            string exitSide = ep.Length > 0 ? ep[0] : "right";
            entrySide = Opposite(exitSide);
            PlaceAt(entrySide, ep.Length > 1 ? ParseD(ep[1]) : 0.5, scr, 1);
            receiving = true; recvPair = hit; recvFrom = from; overshoot = 0; lastLeaderPacket = DateTime.UtcNow;
            stateWord = "receiving"; stateNote = "controlled from " + hit.Peer;
            SendTo(hit, from, "ACK", "");
            return;
        }
        if (!receiving || recvPair != hit) return;
        lastLeaderPacket = DateTime.UtcNow;
        if (type == "MOVE")
        {
            string[] d = payload.Split(',');
            int dx = int.Parse(d[0]), dy = int.Parse(d[1]);
            XPOINT p; GetCursorPos(out p);
            int push = PushOut(entrySide, p, dx, dy, scr);
            if (push > 0) overshoot += push; else overshoot = 0;
            if (overshoot > 25)
            {
                receiving = false; overshoot = 0; ReleaseAll();
                SendTo(hit, recvFrom, "LEAVE", Inv(EdgeFrac(entrySide, p, scr)));
                SendClip(hit, recvFrom);
                stateWord = "idle"; stateNote = "";
            }
            else SetCursorPos(Clamp(p.X + dx, scr.Left, scr.Right - 1), Clamp(p.Y + dy, scr.Top, scr.Bottom - 1));
        }
        else if (type == "DOWN") ClickButton(payload, true);
        else if (type == "UP") ClickButton(payload, false);
        else if (type == "KEY")
        {
            string[] d = payload.Split(',');
            int vk = int.Parse(d[0]), scan = int.Parse(d[1]); bool ext = d[2] == "1", up = d[3] == "1";
            keybd_event((byte)vk, (byte)scan, (ext ? 1u : 0u) | (up ? 2u : 0u), UIntPtr.Zero);
            int id = vk | (ext ? 0x100 : 0);
            if (up) pressed.Remove(id); else pressed.Add(id);
        }
        else if (type == "WHEEL") mouse_event(0x800, 0, 0, unchecked((uint)int.Parse(payload)), UIntPtr.Zero);
        else if (type == "HWHEEL") mouse_event(0x1000, 0, 0, unchecked((uint)int.Parse(payload)), UIntPtr.Zero);
        else if (type == "RELEASE") { receiving = false; ReleaseAll(); stateWord = "idle"; stateNote = ""; }
    }
}
