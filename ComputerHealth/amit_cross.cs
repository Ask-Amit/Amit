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
using System.Diagnostics;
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
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetHandleInformation(IntPtr h, uint mask, uint flags);
    // 2.74: mark a socket "not inherited" so no program this helper starts (recorders, the AmitCoder engine, anything) can keep it alive after the helper is gone
    static void NoInherit(Socket s) { try { SetHandleInformation(s.Handle, 1u, 0u); } catch { } }
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern int GetMessage(out XMSG m, IntPtr hwnd, uint min, uint max);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref XMSG m);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref XMSG m);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint tid, uint msg, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct XPOINT { public int X; public int Y; }
    [StructLayout(LayoutKind.Sequential)] struct XMSG { public IntPtr hwnd; public uint message; public IntPtr wParam; public IntPtr lParam; public uint time; public int px; public int py; }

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
    static readonly object seqLock = new object();
    static long NextSeq() { lock (seqLock) { long t = DateTime.UtcNow.Ticks; if (t <= lastTicks) t = lastTicks + 1; lastTicks = t; return t; } }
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
            sb.Append("],\"viewing\":\"" + J(viewingPeer) + "\",\"viewedBy\":\"" + J(beingViewedPair != null ? viewedBy : "") + "\"}");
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
        bool alreadyLive = false;
        lock (sync)
        {
            // 2.73 (Ryan, 2026-12-02): a computer can only be connected ONCE, and a stale pairing must never block a new code. An earlier guest pairing with this same computer that is not
            // answering (or never answered) is removed FIRST, so the new code starts clean; one that is working is kept and the new code is not added a second time.
            foreach (Pair old in new List<Pair>(pairs))
            {
                if (old.Kind != "guest" || old.Peer != peer || old.Role != "lead") continue;
                bool live = old.Confirmed && old.LastSeen != DateTime.MinValue && (DateTime.UtcNow - old.LastSeen).TotalSeconds < 15;
                if (live) { alreadyLive = true; continue; }
                pairs.Remove(old);
                Log("an earlier pairing with " + peer + " was removed before the new code: it was not answering");
            }
            if (!alreadyLive)
            {
                IPAddress ip; if (nearby.TryGetValue(peer, out ip)) x.Ip = ip;
                pairs.Add(x);
            }
        }
        if (alreadyLive) { Log("new code for " + peer + " ignored: already connected to it"); return Status(); }
        if (!enabled) { lock (sync) { enabled = true; } }
        Save();
        StartEngine();
        return Status();
    }

    // 2.64: hand the mouse and keyboard back cleanly (called by the updater and the reload just before the Helper restarts, so the other computer is never left waiting)
    public static string HandBack()
    {
        handBackReq = true;
        return "{\"ok\":true,\"handBack\":true}";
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
            engineGen++;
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
        engineGen++;                                           // 2.73: every loop of the old engine (including the picture listener) now sees it is out of date, even if stopFlag is set back to false at once
        Log("stopping: " + why);
        try { ViewEnd(true); beingViewedPair = null; } catch { }
        Thread t = engine;
        if (t != null && t.IsAlive) { try { t.Join(2500); } catch { } }
        try { TcpListener tl = tcpListener; if (tl != null) tl.Stop(); } catch { }      // 2.73: release the picture port ourselves, then wait for its thread
        Thread tt = tcpThread;
        if (tt != null && tt.IsAlive) { try { tt.Join(1500); } catch { } }
        stateWord = "off"; stateNote = why;
        lock (sync) { pairs.RemoveAll(delegate(Pair p) { return p.Session; }); offers.RemoveAll(delegate(Offer o) { return o.Session; }); }
        Save();
    }

    // state of the engine thread
    static UdpClient udp;
    static HashSet<int> pressed = new HashSet<int>();
    static string lastClip = null;
    static long lastSeqIn = 0;

    // leading (read by the hook thread and the engine thread, so it is volatile)
    static volatile bool leading;
    static Pair leadPair;
    static string leadSide;
    static bool gotAck;
    static DateTime lastPong = DateTime.UtcNow, lastPingOut = DateTime.UtcNow, cooldown = DateTime.MinValue;
    static double returnFrac = -1;
    static bool ctrlDown, altDown, shiftDown;
    static volatile bool escapeQuit;            // Ctrl+Alt+Q: end the crossing and switch the engine off
    static volatile bool handBackNow;           // Ctrl+Alt+Shift+M, or a request from the updater: end the crossing, keep the engine on
    static volatile bool handBackReq;           // asked from outside (updater, reload): hand the mouse back cleanly, whichever side this computer is
    static volatile bool swL, swR, swM;         // a press was swallowed: its release must be swallowed too, so the system never sees a release without its press
    static DateTime leadStarted = DateTime.UtcNow;
    static int mismatchCount;
    // 2.64: the hooks live on a thread of their own that does nothing but pass input along. They only capture while the other computer has answered
    // within the last 2 seconds, so even if the rest of the engine is stuck they let go by themselves and the person's mouse and keyboard come back.
    static long lastContactTs = 0;
    static readonly object sendLock = new object();
    static Thread hookThread;
    static uint hookThreadId;
    static readonly ManualResetEvent hookReady = new ManualResetEvent(false);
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
    // 2.64: the "I am handing the mouse back" message is repeated until the leader confirms it (it was a single message; if it was lost the leader kept holding the mouse)
    static string pendingLeavePayload = null;
    static Pair pendingLeavePair;
    static IPEndPoint pendingLeaveTo;
    static DateTime pendingLeaveUntil = DateTime.MinValue, nextLeaveSend = DateTime.MinValue;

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
        // building and sending under one lock keeps the numbers in the order the messages leave: two threads (the engine and the hooks) send, and the other side drops a message that arrives "older" than one it already took
        lock (sendLock) { try { byte[] b = Build(type, payload, p.Keys); udp.Send(b, b.Length, ep); } catch { } }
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

    // 3.23 (2026-12-13, Ryan: the laptop's mouse locked up every time a picture crossed). Every clipboard job (reading a picture, packing it, placing a picture or text that arrived)
    // now runs on its OWN short-lived thread, never on the engine thread. The engine thread also sends the keep-alive, hands the mouse back and moves the pointer, so a clipboard
    // that was slow to answer (a program like Show Amit that renders its picture only when asked) used to hold all of that up. Only one clipboard job runs at a time; a job that
    // is still stuck after 8 seconds no longer blocks the next one.
    static int clipBusy = 0;
    static long clipStartTicks = 0;
    static void ClipAsync(string what, ThreadStart work)
    {
        long now = Stopwatch.GetTimestamp();
        if (Interlocked.CompareExchange(ref clipBusy, 1, 0) != 0)
        {
            double age = (now - Interlocked.Read(ref clipStartTicks)) / (double)Stopwatch.Frequency;
            if (age < 8.0) { Log("clipboard busy, skipped " + what); return; }
            Log("clipboard job stuck for " + Math.Round(age) + " s, going on with " + what);
        }
        Interlocked.Exchange(ref clipStartTicks, now);
        Thread t = new Thread(delegate() { try { work(); } catch { } finally { Interlocked.Exchange(ref clipBusy, 0); } });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Name = "AmitCrossClip"; t.Start();
    }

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

    // 2.73 (2026-12-02, Ryan: "something is stuck, this has to work"). The picture port used to be left open when the engine was switched off and on within a second:
    // this loop only looked at the shared stopFlag every 100 ms, and StartEngine set that flag back to false before the old loop noticed, so the OLD loop kept the port and the NEW
    // engine logged "picture port not available" and had no pictures. Now each engine has a generation number (engineGen). StopEngine raises it, closes the listener itself and waits
    // for this thread, so a port is always released, and binding is retried for a few seconds in case it is only just being released.
    static volatile int engineGen;
    static TcpListener tcpListener;
    static Thread tcpThread;
    static void TcpLoop(int gen)
    {
        TcpListener l = null; string why = "";
        for (int i = 0; i < 20 && !stopFlag && engineGen == gen; i++)
        {
            try { l = new TcpListener(IPAddress.Any, TCPPORT); l.ExclusiveAddressUse = true; l.Start(); NoInherit(l.Server); break; }
            catch (Exception ex) { why = ex.Message; l = null; Thread.Sleep(250); }
        }
        if (l == null) { if (!stopFlag && engineGen == gen) Log("picture port not available: " + why); return; }
        tcpListener = l;
        while (!stopFlag && engineGen == gen)
        {
            try
            {
                if (!l.Pending()) { Thread.Sleep(100); continue; }
                TcpClient c = l.AcceptTcpClient();
                NoInherit(c.Client);
                ThreadPool.QueueUserWorkItem(delegate(object o) { HandleTcp((TcpClient)o); }, c);
            }
            catch { Thread.Sleep(200); }
        }
        try { l.Stop(); } catch { }
        if (tcpListener == l) tcpListener = null;
    }

    static void HandleTcp(TcpClient c)
    {
        try
        {
            using (c)
            {
                c.ReceiveTimeout = 20000; c.NoDelay = true;
                NetworkStream ns = c.GetStream();
                Pair conn = null;                                  // 2.68: the pair this connection proved to belong to (screen pictures arrive one after another on one connection)
                for (;;)
                {
                    byte[] lb;
                    try { lb = ReadN(ns, 4); } catch (IOException) { return; }          // the other side closed, or nothing came for a while: end quietly
                    int len = BitConverter.ToInt32(lb, 0);
                    if (len <= 0 || len > 40 * 1024 * 1024) return;
                    byte[] data = ReadN(ns, len);
                    if (data.Length > 3 && data[0] == (byte)'M' && data[1] == (byte)'C' && data[2] == (byte)'3')
                    {
                        string bt = ""; long bs = 0; string[] bf = null; byte[] bj = null; bool good = false;
                        if (conn != null) good = OpenBin(data, conn.Keys, out bt, out bs, out bf, out bj);
                        else
                        {
                            Pair[] snap; lock (sync) { snap = pairs.ToArray(); }
                            foreach (Pair x in snap) { if (OpenBin(data, x.Keys, out bt, out bs, out bf, out bj)) { conn = x; good = true; break; } }
                        }
                        if (!good || bt != "SCR") return;                                // nothing is looked at until the signature and the decryption check out
                        HandleScr(conn, bf, bj, bs);
                        continue;
                    }
                    // a clipboard picture (text packet): one picture, then the connection ends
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
                    return;
                }
            }
        }
        catch (Exception ex) { Log("picture not received: " + ex.Message); }
    }

    // ---------------------------------------------------------------- 2.67 VIEW SCREEN (Ryan, 2026-12-01)
    // The computer that may LEAD asks to see the other computer's screens. The other computer (only if its pairing allows being controlled, so a guest
    // pairing works one way) sends one picture per monitor over the same secured connection (TCP 48732, type SCR), a few times a second, for as long as the
    // request is repeated (every 2 seconds). Each monitor of the other computer opens here as its own window; double-click a window for full screen (put it on a
    // second monitor for a dual-monitor feel). The mouse crossing then controls that computer. The watched computer shows a red bar the whole time.
    // Not captured by Windows: the lock screen, password screen and permission prompts. Protected video may come out black.
    const int VIEWMAXW = 1280;                      // 2.68: pictures are at most this wide (faster to capture and send; 2.67 used 1600)
    static readonly object viewLock = new object();
    static string viewingPeer = "";                 // THIS computer is watching that computer
    static Pair viewPair; static IPAddress viewIp;
    static volatile bool viewAskStop;
    static readonly Dictionary<int, ViewForm> viewForms = new Dictionary<int, ViewForm>();
    static long lastScrSeq = 0;
    static Pair beingViewedPair; static IPAddress beingViewedIp;   // THIS computer is being watched by that computer
    static string viewedBy = "";
    static long viewLastReqTicks = 0;
    static Thread viewSend;
    static bool badgeUp = false;

    public static string ViewStart(string peer)
    {
        Load();
        if (!enabled) return "{\"ok\":false,\"reason\":\"switch My Computers on first\"}";
        Pair p = null;
        lock (sync) { foreach (Pair x in pairs) if (x.Peer == peer && x.Role != "receive" && x.Confirmed) p = x; }
        if (p == null) return "{\"ok\":false,\"reason\":\"this computer cannot look at that one (it is not paired, or the pairing only lets that computer look at this one)\"}";
        if (p.Ip == null) return "{\"ok\":false,\"reason\":\"that computer has not answered yet; wait a few seconds and try again\"}";
        ViewEnd(true);
        viewPair = p; viewIp = p.Ip; viewingPeer = p.Peer; viewAskStop = false; viewWholeAll = true; viewNextArea = AREAID0; lock (viewAreaWant) { viewAreaWant.Clear(); }
        Thread t = new Thread(ViewAskLoop); t.IsBackground = true; t.Start();
        Log("view screen: asking " + p.Peer + " for its screens");
        return Status();
    }
    public static string ViewStop() { ViewEnd(true); return Status(); }

    static void ViewEnd(bool tell)
    {
        viewAskStop = true;
        Pair p = viewPair; IPAddress ip = viewIp;
        viewingPeer = ""; viewPair = null;
        if (tell && p != null && ip != null) SendTo(p, new IPEndPoint(ip, PORT), "VIEW", "stop");
        List<ViewForm> fs;
        lock (viewForms) { fs = new List<ViewForm>(viewForms.Values); viewForms.Clear(); }
        foreach (ViewForm f in fs) { if (f != null) f.CloseFromEngine(); }
        lock (viewAreaWant) { viewAreaWant.Clear(); }
    }

    // 2.69 AREA WINDOWS (Ryan, 2026-12-01): stream numbers 0..15 are whole screens; 100 and up are AREAS the viewer dragged on a whole-screen window.
    // The viewer repeats what it wants every 2 seconds ("start|whole screens|areas"), so a lost message never matters. An area is a box given as fractions of one screen.
    const int AREAID0 = 100;
    static bool viewWholeAll = true;                                                        // viewer: want every whole screen (false once one of those windows was closed: then only the open ones)
    static int viewNextArea = AREAID0;
    static readonly Dictionary<int, double[]> viewAreaWant = new Dictionary<int, double[]>();    // viewer: area number -> screen, x, y, width, height (fractions)
    static readonly object viewWantLock = new object();                                     // the watched computer's copy of what the viewer wants
    static bool wantAll = true; static HashSet<int> wantWhole = new HashSet<int>();
    static Dictionary<int, double[]> wantAreas = new Dictionary<int, double[]>();

    static string F4(double v) { return v.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture); }

    static string ViewRequestText()
    {
        string whole;
        if (viewWholeAll) whole = "*";
        else
        {
            List<string> ids = new List<string>();
            lock (viewForms) { foreach (int k in viewForms.Keys) if (k < AREAID0) ids.Add(k.ToString()); }
            whole = ids.Count > 0 ? string.Join(",", ids.ToArray()) : "-";
        }
        StringBuilder sb = new StringBuilder();
        lock (viewAreaWant)
        {
            foreach (KeyValuePair<int, double[]> kv in viewAreaWant)
            {
                if (sb.Length > 0) sb.Append(";");
                double[] a = kv.Value;
                sb.Append(kv.Key + ":" + (int)a[0] + ":" + F4(a[1]) + ":" + F4(a[2]) + ":" + F4(a[3]) + ":" + F4(a[4]));
            }
        }
        return "start|" + whole + "|" + sb.ToString();
    }

    // send what the viewer wants right now (an area was added or a window closed) instead of waiting for the next 2 second repeat
    static void ViewNudge()
    {
        ThreadPool.QueueUserWorkItem(delegate(object o)
        {
            try { Pair p = viewPair; IPAddress ip = viewIp; if (p != null && ip != null && !viewAskStop) SendTo(p, new IPEndPoint(ip, PORT), "VIEW", ViewRequestText()); } catch { }
        });
    }

    // the viewer dragged a box on whole-screen window number `screen`: fractions of that screen
    static void ViewAddArea(int screen, double fx, double fy, double fw, double fh)
    {
        lock (viewAreaWant)
        {
            if (viewAreaWant.Count >= 12) return;
            viewAreaWant[viewNextArea++] = new double[] { screen, fx, fy, fw, fh };
        }
        ViewNudge();
    }

    static void ViewAskLoop()
    {
        while (!viewAskStop && !stopFlag)
        {
            Pair p = viewPair; IPAddress ip = viewIp;
            if (p == null || ip == null) break;
            SendTo(p, new IPEndPoint(ip, PORT), "VIEW", ViewRequestText());
            for (int i = 0; i < 20 && !viewAskStop; i++) Thread.Sleep(100);
        }
    }

    // the watched computer: a request arrived (already authenticated, and this pairing allows being controlled)
    static void HandleViewRequest(Pair hit, IPEndPoint from, string payload)
    {
        if (payload == "stop") { if (beingViewedPair == hit) beingViewedPair = null; return; }
        if (payload != "start" && !payload.StartsWith("start|")) return;
        string[] pp = payload.Split('|');
        bool all = pp.Length < 2 || pp[1] == "*";
        HashSet<int> wh = new HashSet<int>();
        if (!all && pp[1] != "-") { foreach (string s in pp[1].Split(',')) { int v; if (int.TryParse(s, out v) && v >= 0 && v < AREAID0) wh.Add(v); } }
        Dictionary<int, double[]> ar = new Dictionary<int, double[]>();
        if (pp.Length >= 3 && pp[2].Length > 0)
        {
            foreach (string s in pp[2].Split(';'))
            {
                string[] q = s.Split(':');
                if (q.Length != 6 || ar.Count >= 12) continue;
                int id, sc; double fx, fy, fw, fh;
                System.Globalization.NumberStyles ns = System.Globalization.NumberStyles.Float; System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
                if (!int.TryParse(q[0], out id) || id < AREAID0 || id > AREAID0 + 999 || !int.TryParse(q[1], out sc) || sc < 0 || sc > 15) continue;
                if (!double.TryParse(q[2], ns, ci, out fx) || !double.TryParse(q[3], ns, ci, out fy) || !double.TryParse(q[4], ns, ci, out fw) || !double.TryParse(q[5], ns, ci, out fh)) continue;
                fx = Math.Max(0, Math.Min(1, fx)); fy = Math.Max(0, Math.Min(1, fy)); fw = Math.Min(fw, 1 - fx); fh = Math.Min(fh, 1 - fy);
                if (fw < 0.02 || fh < 0.02) continue;
                ar[id] = new double[] { sc, fx, fy, fw, fh };
            }
        }
        lock (viewWantLock) { wantAll = all; wantWhole = wh; wantAreas = ar; }
        Interlocked.Exchange(ref viewLastReqTicks, DateTime.UtcNow.Ticks);
        lock (viewLock)
        {
            beingViewedPair = hit; beingViewedIp = from.Address; viewedBy = hit.Peer;
            if (viewSend != null && viewSend.IsAlive) return;
            viewSend = new Thread(ViewSendLoop); viewSend.IsBackground = true; viewSend.Start();
        }
        Log("view screen: " + hit.Peer + " is looking at this computer's screens");
    }

    // 2.68 SMOOTHER VIEW SCREEN. Measured on a 3072x1728 screen: capturing 35-45 ms, scaling with HighQualityBilinear 42-52 ms, JPEG only 3 ms. 2.67 also sent the screens one
    // after the other with a 250 ms pause and a new connection per picture (about 2 pictures a second). Now: capture and shrink in ONE step (StretchBlt), one thread per screen,
    // no pause, ONE connection kept open for the whole session, pictures sent as raw encrypted bytes (no text encoding), and a picture is skipped when nothing changed.
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int sw, int sh, int rop);
    [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr dc, int mode);
    [DllImport("msvcrt.dll")] static extern int memcmp(byte[] a, byte[] b, UIntPtr n);
    const int VIEWFRAMEMS = 66;                       // about 15 pictures a second per screen at most
    static int viewGen = 0;
    static long viewFails = 0, viewPicsSent = 0, viewBytesSent = 0, viewCapTicks = 0;
    static TcpClient viewConn; static readonly object viewConnLock = new object();
    static ImageCodecInfo jpegCodec;

    static bool ViewAlive()
    {
        if (stopFlag || beingViewedPair == null) return false;
        if ((DateTime.UtcNow.Ticks - Interlocked.Read(ref viewLastReqTicks)) >= 6 * TimeSpan.TicksPerSecond) return false;
        Pair p = beingViewedPair; bool still; lock (sync) { still = pairs.Contains(p); }
        return still;                                  // the pairing ended (a guest code ran out): the looking ends with it
    }

    // 2.70: bring a window to the front even when another program (a full-screen browser) has it, and say what was in front
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool attach);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    static bool TakeFront(IntPtr h)
    {
        try
        {
            IntPtr fg = GetForegroundWindow(); uint pid; uint fgT = GetWindowThreadProcessId(fg, out pid); uint me = GetCurrentThreadId();
            bool at = fgT != 0 && fgT != me && AttachThreadInput(me, fgT, true);
            SetForegroundWindow(h);
            if (at) AttachThreadInput(me, fgT, false);
            Thread.Sleep(100);
            return GetForegroundWindow() == h;
        }
        catch { return false; }
    }
    // TEMP-TEST: cross-key-trace (2026-12-09, Ryan: letters typed while the mouse is on the other computer do not arrive). Counts keys sent and received and says what window
    // was in front on the receiving computer. It never records WHICH keys or any text. Remove it (and its lines in KbProc, the KEY handler and the loop) once the cause is fixed.
    static int keysSent = 0, keysRecv = 0, keysLastSent = 0, keysLastRecv = 0;
    static string keysFront = "";
    static DateTime keysFrontAt = DateTime.MinValue, keysNextLog = DateTime.MinValue;
    static string FrontForKeys()
    {
        try
        {
            IntPtr h = GetForegroundWindow(); if (h == IntPtr.Zero) return "no window in front";
            StringBuilder cls = new StringBuilder(128); GetClassName(h, cls, 128);
            uint pid; GetWindowThreadProcessId(h, out pid);
            string name = "?", lvl = "reachable";
            try { Process pr = Process.GetProcessById((int)pid); name = pr.ProcessName; try { string f = pr.MainModule.FileName; } catch { lvl = "HIGHER PRIVILEGE (injected keys are dropped)"; } } catch { lvl = "unknown"; }
            return "class '" + cls + "', program '" + name + "', " + lvl;
        }
        catch { return "unknown"; }
    }
    static void KeyTraceTick()
    {
        if (DateTime.UtcNow < keysNextLog) return;
        keysNextLog = DateTime.UtcNow.AddSeconds(5);
        int s = keysSent, r = keysRecv;
        if (s != keysLastSent) { Log("key trace: this computer sent " + (s - keysLastSent) + " key events to the other computer in the last 5 s"); keysLastSent = s; }
        if (r != keysLastRecv) { Log("key trace: this computer received " + (r - keysLastRecv) + " key events and pressed them; window in front: " + keysFront); keysLastRecv = r; }
    }
    static string DescribeFront()
    {
        try
        {
            IntPtr h = GetForegroundWindow(); if (h == IntPtr.Zero) return "no window";
            StringBuilder cls = new StringBuilder(128); GetClassName(h, cls, 128);
            StringBuilder ttl = new StringBuilder(160); GetWindowText(h, ttl, 160);
            string t = ttl.ToString(); if (t.Length > 50) t = t.Substring(0, 50);
            return "class '" + cls + "', title '" + t + "'";
        }
        catch { return "unknown window"; }
    }

    // the streams the viewer wants right now: whole screens and dragged areas
    static List<int> WantedStreams()
    {
        List<int> ids = new List<int>();
        int n = Screen.AllScreens.Length;
        lock (viewWantLock)
        {
            if (wantAll) { for (int i = 0; i < n; i++) ids.Add(i); }
            else { foreach (int i in wantWhole) if (i < n) ids.Add(i); }
            foreach (int k in wantAreas.Keys) ids.Add(k);
        }
        return ids;
    }

    // where on this computer's screens is stream `id`? whole screen: its bounds; area: the box inside its screen. false = not wanted any more (or the screen is gone)
    static bool ResolveTile(int id, out Rectangle src, out bool whole, out bool primary, out int screenCount)
    {
        src = Rectangle.Empty; primary = false; whole = id < AREAID0;
        Screen[] all = Screen.AllScreens; screenCount = all.Length;
        if (whole)
        {
            if (id >= all.Length) return false;
            lock (viewWantLock) { if (!wantAll && !wantWhole.Contains(id)) return false; }
            src = all[id].Bounds; primary = all[id].Primary;
            return src.Width >= 1 && src.Height >= 1;
        }
        double[] a;
        lock (viewWantLock) { if (!wantAreas.TryGetValue(id, out a)) return false; }
        int sc = (int)a[0]; if (sc >= all.Length) return false;
        Rectangle b = all[sc].Bounds;
        Rectangle r = Rectangle.Intersect(new Rectangle(b.X + (int)(a[1] * b.Width), b.Y + (int)(a[2] * b.Height), Math.Max(8, (int)(a[3] * b.Width)), Math.Max(8, (int)(a[4] * b.Height))), b);
        if (r.Width < 8 || r.Height < 8) return false;
        src = r; return true;
    }

    static void ViewSendLoop()
    {
        ShowViewBadge();
        int gen = Interlocked.Increment(ref viewGen);
        Interlocked.Exchange(ref viewFails, 0);
        Dictionary<int, Thread> workers = new Dictionary<int, Thread>();
        DateTime statAt = DateTime.UtcNow; long lastPics = 0, lastBytes = 0, lastCap = 0;
        try
        {
            while (ViewAlive())
            {
                foreach (int id in WantedStreams())
                {
                    Thread ex;
                    if (workers.TryGetValue(id, out ex) && ex.IsAlive) continue;
                    int sid = id;
                    Thread w = new Thread(delegate() { ViewScreenWorker(sid, gen); }); w.IsBackground = true; w.Start(); workers[id] = w;
                }
                if (Interlocked.Read(ref viewFails) >= 20) { Log("view screen: stopped, the pictures are not arriving at the other computer"); break; }
                double secs = (DateTime.UtcNow - statAt).TotalSeconds;
                if (secs >= 5)
                {
                    long pics = Interlocked.Read(ref viewPicsSent), bytes = Interlocked.Read(ref viewBytesSent), cap = Interlocked.Read(ref viewCapTicks);
                    long dp = pics - lastPics;
                    if (dp > 0) Log("view screen: sending " + (dp / secs).ToString("N1") + " pictures a second in all (" + workers.Count + " windows), " + ((bytes - lastBytes) / secs / 1048576.0).ToString("N2") + " MB a second, capture and shrink " + ((cap - lastCap) * 1000.0 / Stopwatch.Frequency / dp).ToString("N0") + " ms each");
                    lastPics = pics; lastBytes = bytes; lastCap = cap; statAt = DateTime.UtcNow;
                }
                Thread.Sleep(300);
            }
        }
        catch (Exception ex) { Log("view screen error: " + ex.Message); }
        finally
        {
            beingViewedPair = null;
            Interlocked.Increment(ref viewGen);             // every worker sees a new number and ends
            foreach (Thread w in workers.Values) { try { w.Join(1500); } catch { } }
            lock (viewConnLock) { try { if (viewConn != null) viewConn.Close(); } catch { } viewConn = null; }
            Log("view screen: no longer being looked at");
        }
    }

    // one thread per window (a whole screen or a dragged area): capture and shrink, skip if unchanged, compress, send. It ends by itself when the viewer no longer wants it.
    static void ViewScreenWorker(int id, int gen)
    {
        Bitmap small = null; byte[] prev = null, cur = null; int sw = 0, sh = 0; DateTime lastSend = DateTime.MinValue;
        try
        {
            while (gen == Volatile.Read(ref viewGen) && ViewAlive())
            {
                long t0 = Stopwatch.GetTimestamp();
                Rectangle b; bool whole, primary; int count;
                if (!ResolveTile(id, out b, out whole, out primary, out count)) return;
                int w = Math.Min(VIEWMAXW, b.Width); int h = Math.Max(1, (int)((long)b.Height * w / b.Width));
                if (small == null || sw != w || sh != h) { if (small != null) small.Dispose(); small = new Bitmap(w, h, PixelFormat.Format24bppRgb); sw = w; sh = h; prev = null; }
                if (!CaptureSmall(b, small, w, h)) { Thread.Sleep(200); continue; }
                Interlocked.Add(ref viewCapTicks, Stopwatch.GetTimestamp() - t0);
                cur = BitsOf(small, cur);
                bool same = prev != null && prev.Length == cur.Length && memcmp(prev, cur, (UIntPtr)cur.Length) == 0;
                if (!same || (DateTime.UtcNow - lastSend).TotalSeconds >= 3)
                {
                    byte[] jpg = JpegOf(small);
                    Pair p = beingViewedPair; IPAddress ip = beingViewedIp;
                    if (jpg != null && p != null && ip != null)
                    {
                        string head = id + "|" + (whole ? count : 0) + "|" + b.Width + "|" + b.Height + "|" + (primary ? "1" : "0");
                        if (SendViewFrame(p, ip, head, jpg)) { lastSend = DateTime.UtcNow; byte[] tmp = prev; prev = cur; cur = tmp; Interlocked.Exchange(ref viewFails, 0); Interlocked.Increment(ref viewPicsSent); Interlocked.Add(ref viewBytesSent, jpg.Length); }
                        else Interlocked.Increment(ref viewFails);
                    }
                }
                long ms = (Stopwatch.GetTimestamp() - t0) * 1000 / Stopwatch.Frequency;
                if (ms < VIEWFRAMEMS) Thread.Sleep((int)(VIEWFRAMEMS - ms));
            }
        }
        catch (Exception ex) { Log("view screen worker " + id + " error: " + ex.Message); }
        finally { if (small != null) small.Dispose(); }
    }

    // capture the screen and shrink it in one step. Mode 3 (COLORONCOLOR) is about twice as fast as mode 4 (HALFTONE, smoother text); text stays readable. Chosen for speed because the picture is steered with a mouse.
    static bool CaptureSmall(Rectangle b, Bitmap small, int w, int h)
    {
        IntPtr sdc = GetDC(IntPtr.Zero);
        if (sdc == IntPtr.Zero) return false;
        try
        {
            using (Graphics g = Graphics.FromImage(small))
            {
                IntPtr ddc = g.GetHdc();
                try { SetStretchBltMode(ddc, 3); StretchBlt(ddc, 0, 0, w, h, sdc, b.X, b.Y, b.Width, b.Height, 0x00CC0020); }
                finally { g.ReleaseHdc(ddc); }
                try   // a screen capture has no pointer: draw it in
                {
                    Point pt = Cursor.Position;
                    if (b.Contains(pt)) Cursors.Arrow.Draw(g, new Rectangle((int)((long)(pt.X - b.X) * w / b.Width), (int)((long)(pt.Y - b.Y) * h / b.Height), 16, 16));
                }
                catch { }
            }
            return true;
        }
        catch { return false; }
        finally { ReleaseDC(IntPtr.Zero, sdc); }
    }

    static byte[] BitsOf(Bitmap bmp, byte[] buf)
    {
        BitmapData d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            int n = Math.Abs(d.Stride) * bmp.Height;
            if (buf == null || buf.Length != n) buf = new byte[n];
            Marshal.Copy(d.Scan0, buf, 0, n);
        }
        finally { bmp.UnlockBits(d); }
        return buf;
    }

    static byte[] JpegOf(Bitmap bmp)
    {
        try
        {
            if (jpegCodec == null) { foreach (ImageCodecInfo ci in ImageCodecInfo.GetImageEncoders()) if (ci.MimeType == "image/jpeg") jpegCodec = ci; }
            if (jpegCodec == null) return null;
            using (EncoderParameters ep = new EncoderParameters(1))
            {
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 55L);
                using (MemoryStream ms = new MemoryStream()) { bmp.Save(ms, jpegCodec, ep); return ms.ToArray(); }
            }
        }
        catch { return null; }
    }

    // one connection for the whole session: [4 bytes length][packet]; a broken connection is dropped and made again by the next picture
    static bool SendViewFrame(Pair p, IPAddress ip, string head, byte[] jpg)
    {
        try
        {
            lock (viewConnLock)
            {
                byte[] pkt = BuildBin("SCR", head, jpg, p.Keys);       // numbered inside the lock, so the numbers leave in order (the other side drops an "older" number)
                if (viewConn == null || !viewConn.Connected)
                {
                    TcpClient c = new TcpClient(); c.NoDelay = true; c.SendTimeout = 3000;
                    IAsyncResult ar = c.BeginConnect(ip, TCPPORT, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(3000)) { try { c.Close(); } catch { } return false; }
                    c.EndConnect(ar);
                    viewConn = c;
                }
                try
                {
                    NetworkStream ns = viewConn.GetStream();
                    byte[] len = BitConverter.GetBytes(pkt.Length);
                    ns.Write(len, 0, 4); ns.Write(pkt, 0, pkt.Length); ns.Flush();
                }
                catch { try { viewConn.Close(); } catch { } viewConn = null; return false; }
            }
            return true;
        }
        catch { return false; }
    }

    // binary packet for pictures: "MC3" + IV(16) + AES-256-CBC(type|seq|idx|count|w|h|primary| + JPEG bytes) + HMAC-SHA256(32) over IV + ciphertext (encrypt, then sign)
    static byte[] BuildBin(string type, string head, byte[] data, CrossKeys k)
    {
        byte[] hd = Encoding.UTF8.GetBytes(type + "|" + NextSeq() + "|" + head + "|");
        byte[] pt = new byte[hd.Length + data.Length];
        Buffer.BlockCopy(hd, 0, pt, 0, hd.Length); Buffer.BlockCopy(data, 0, pt, hd.Length, data.Length);
        using (Aes aes = Aes.Create())
        {
            aes.Key = k.Enc; aes.GenerateIV();
            byte[] ct; using (ICryptoTransform t = aes.CreateEncryptor()) { ct = t.TransformFinalBlock(pt, 0, pt.Length); }
            byte[] body = new byte[16 + ct.Length];
            Buffer.BlockCopy(aes.IV, 0, body, 0, 16); Buffer.BlockCopy(ct, 0, body, 16, ct.Length);
            byte[] mac; using (HMACSHA256 h = new HMACSHA256(k.Mac)) { mac = h.ComputeHash(body); }
            byte[] outp = new byte[3 + body.Length + 32];
            outp[0] = (byte)'M'; outp[1] = (byte)'C'; outp[2] = (byte)'3';
            Buffer.BlockCopy(body, 0, outp, 3, body.Length); Buffer.BlockCopy(mac, 0, outp, 3 + body.Length, 32);
            return outp;
        }
    }

    static bool OpenBin(byte[] d, CrossKeys k, out string type, out long seq, out string[] f, out byte[] jpg)
    {
        type = ""; seq = 0; f = null; jpg = null;
        try
        {
            if (d.Length < 3 + 16 + 16 + 32 || d[0] != (byte)'M' || d[1] != (byte)'C' || d[2] != (byte)'3') return false;
            int bodyLen = d.Length - 3 - 32;
            byte[] body = new byte[bodyLen]; Buffer.BlockCopy(d, 3, body, 0, bodyLen);
            byte[] mac; using (HMACSHA256 h = new HMACSHA256(k.Mac)) { mac = h.ComputeHash(body); }
            int diff = 0; for (int i = 0; i < 32; i++) diff |= mac[i] ^ d[3 + bodyLen + i];
            if (diff != 0) return false;
            byte[] iv = new byte[16]; Buffer.BlockCopy(body, 0, iv, 0, 16);
            byte[] ct = new byte[bodyLen - 16]; Buffer.BlockCopy(body, 16, ct, 0, ct.Length);
            byte[] pt;
            using (Aes aes = Aes.Create()) { aes.Key = k.Enc; aes.IV = iv; using (ICryptoTransform t = aes.CreateDecryptor()) { pt = t.TransformFinalBlock(ct, 0, ct.Length); } }
            int bars = 0, pos = -1;
            for (int i = 0; i < pt.Length && i < 200; i++) { if (pt[i] == (byte)'|') { bars++; if (bars == 7) { pos = i; break; } } }
            if (pos < 0) return false;
            string[] head = Encoding.UTF8.GetString(pt, 0, pos).Split('|');       // type, seq, idx, count, w, h, primary
            if (head.Length != 7 || !long.TryParse(head[1], out seq)) return false;
            type = head[0]; f = new string[] { head[2], head[3], head[4], head[5], head[6] };
            jpg = new byte[pt.Length - pos - 1]; Buffer.BlockCopy(pt, pos + 1, jpg, 0, jpg.Length);
            return true;
        }
        catch { return false; }
    }

    // the watching computer: a picture arrived (already verified by HandleTcp, from the pair it is watching)
    static long recvPics = 0, recvBytes = 0, recvStatTicks = 0;
    static void HandleScr(Pair from, string[] f, byte[] jpg, long seq)
    {
        if (viewPair == null || from != viewPair) return;
        if (seq <= lastScrSeq) return;
        lastScrSeq = seq;
        int idx, count, w, h;
        if (!int.TryParse(f[0], out idx) || !int.TryParse(f[1], out count) || !int.TryParse(f[2], out w) || !int.TryParse(f[3], out h)) return;
        if (idx < 0 || idx > AREAID0 + 999 || count < 0 || count > 16 || w < 1 || h < 1) return;
        Bitmap bmp;
        try { bmp = new Bitmap(new MemoryStream(jpg)); } catch { return; }      // the stream stays open on purpose: the bitmap reads from it, and both are collected together
        recvPics++; recvBytes += jpg.Length;
        long nowT = Stopwatch.GetTimestamp();
        if (recvStatTicks == 0) recvStatTicks = nowT;
        else if (nowT - recvStatTicks > 5 * Stopwatch.Frequency)
        {
            double secs = (nowT - recvStatTicks) / (double)Stopwatch.Frequency;
            Log("view screen: receiving " + (recvPics / secs).ToString("N1") + " pictures a second in all, " + (recvBytes / secs / 1048576.0).ToString("N2") + " MB a second");
            recvPics = 0; recvBytes = 0; recvStatTicks = nowT;
        }
        // pictures that were already on their way for a window the person just closed must not open it again
        if (idx >= AREAID0) { bool want; lock (viewAreaWant) { want = viewAreaWant.ContainsKey(idx); } if (!want) { bmp.Dispose(); return; } }
        else if (!viewWholeAll) { bool open; lock (viewForms) { open = viewForms.ContainsKey(idx); } if (!open) { bmp.Dispose(); return; } }
        ViewForm vf = null; bool make = false;
        lock (viewForms)
        {
            if (viewAskStop) { bmp.Dispose(); return; }
            if (!viewForms.TryGetValue(idx, out vf)) { viewForms[idx] = null; make = true; }
        }
        if (make)
        {
            string peer = viewingPeer; bool primary = f[4] == "1";
            Bitmap first = bmp;
            Thread t = new Thread(delegate()
            {
                ViewForm nf = new ViewForm(idx, count, peer, w, h, primary);
                lock (viewForms) { if (viewAskStop) { first.Dispose(); nf.Dispose(); return; } viewForms[idx] = nf; }     // the looking ended while this window was being made
                nf.SetFrame(first);
                Application.Run(nf);
            });
            t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
            return;
        }
        if (vf == null) { bmp.Dispose(); return; }                   // its window is still opening: this picture is dropped, the next one follows
        vf.SetFrame(bmp);
    }

    static void ShowViewBadge()
    {
        lock (viewLock) { if (badgeUp) return; badgeUp = true; }
        Thread t = new Thread(delegate() { try { Application.Run(new ViewBadgeForm("This screen is being viewed from " + viewedBy)); } catch { lock (viewLock) { badgeUp = false; } } });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }

    // a red bar at the top of the watched computer: nobody is ever looked at in secret. It closes itself when the looking ends.
    class ViewBadgeForm : Form
    {
        readonly System.Windows.Forms.Timer tick;
        public ViewBadgeForm(string text)
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(176, 32, 32); Size = new Size(440, 30);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea; Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y);
            Label l = new Label(); l.Text = text; l.ForeColor = Color.White; l.Font = new Font("Segoe UI", 10f, FontStyle.Bold); l.Dock = DockStyle.Fill; l.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(l);
            tick = new System.Windows.Forms.Timer(); tick.Interval = 1000;
            tick.Tick += delegate { if (beingViewedPair == null) { tick.Stop(); Close(); } };
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void OnShown(EventArgs e) { base.OnShown(e); tick.Start(); }
        protected override void OnFormClosed(FormClosedEventArgs e) { try { tick.Stop(); tick.Dispose(); } catch { } lock (viewLock) { badgeUp = false; } base.OnFormClosed(e); }
    }

    // one window per monitor of the other computer, and one per area the viewer dragged
    class ViewForm : Form
    {
        readonly int idx;
        readonly object frameLock = new object();
        Bitmap frame;
        bool full; Rectangle savedBounds; FormBorderStyle savedStyle;
        readonly Panel bar; readonly Button pickBtn;
        bool picking, dragging; Point p0, p1;
        int fitX, fitY, fitW, fitH;                    // where the picture sits inside the window (set at paint time, used by the mouse)
        bool byEngine;
        public ViewForm(int index, int total, string peer, int w, int h, bool primary)
        {
            idx = index;
            bool area = index >= AREAID0;
            Text = area ? "Area " + (index - AREAID0 + 1) + " on " + peer : "Screen " + (index + 1) + " of " + total + " on " + peer + (primary ? " (main screen)" : "");
            DoubleBuffered = true; BackColor = Color.Black; StartPosition = FormStartPosition.CenterScreen; KeyPreview = true;
            int cw = Math.Min(area ? 640 : 960, w); int ch = Math.Max(120, (int)((long)h * cw / w));
            if (!area)
            {
                bar = new Panel(); bar.Height = 30; bar.Dock = DockStyle.Top; bar.BackColor = Color.FromArgb(24, 26, 32);
                pickBtn = new Button(); pickBtn.Text = "New window from an area"; pickBtn.Location = new Point(4, 3); pickBtn.Size = new Size(190, 24);
                pickBtn.FlatStyle = FlatStyle.Flat; pickBtn.BackColor = Color.FromArgb(212, 175, 55); pickBtn.ForeColor = Color.FromArgb(18, 20, 26); pickBtn.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                pickBtn.TabStop = false;
                pickBtn.Click += delegate { StartPick(); };
                bar.Controls.Add(pickBtn); Controls.Add(bar);
                ch += 30;
            }
            ClientSize = new Size(cw, ch);
            savedStyle = FormBorderStyle;
            // 2.70: windows stepped across the main monitor, so one never hides another (2.69 opened them all at the same spot: the second screen was under the first)
            int step = area ? (index - AREAID0) % 8 : index % 8;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(Math.Max(wa.X, wa.X + (wa.Width - Width) / 2 + (area ? 120 : 0) + step * 48 - 48), Math.Max(wa.Y, wa.Y + (wa.Height - Height) / 2 + step * 48 - 48));
        }
        // 2.70: a window made by the Helper in the background can open BEHIND a full-screen browser (Ryan, 2026-12-01: "I don't see it on my computer", the Hub was full screen in Edge).
        // It is lifted to the very top and given the keyboard, kept on top for about a second, and the Helper record says what was in front and whether it worked.
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                string before = DescribeFront();
                TopMost = true; Activate();
                bool got = TakeFront(Handle);
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 1500;
                t.Tick += delegate { t.Stop(); t.Dispose(); try { if (!IsDisposed) TopMost = false; } catch { } };
                t.Start();
                Log("view window '" + Text + "' opened at " + Bounds.X + "," + Bounds.Y + " " + Bounds.Width + "x" + Bounds.Height + "; in front before: " + before + "; took the front: " + got);
            }
            catch { }
        }
        int TopPad() { return (bar != null && bar.Visible) ? bar.Height : 0; }
        public void SetFrame(Bitmap b)
        {
            lock (frameLock) { Bitmap old = frame; frame = b; if (old != null) old.Dispose(); }
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new MethodInvoker(delegate { Invalidate(); })); } catch { }
        }
        public void CloseFromEngine()
        {
            byEngine = true;
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new MethodInvoker(delegate { Close(); })); } catch { }
        }
        void StartPick() { picking = true; dragging = false; Cursor = Cursors.Cross; Invalidate(); Focus(); }
        void EndPick() { picking = false; dragging = false; Cursor = Cursors.Default; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            lock (frameLock)
            {
                if (frame == null) return;
                int top = TopPad(); int aw = ClientSize.Width, ah = ClientSize.Height - top;
                if (aw < 1 || ah < 1) return;
                float sc = Math.Min((float)aw / frame.Width, (float)ah / frame.Height);
                int dw = (int)(frame.Width * sc), dh = (int)(frame.Height * sc);
                fitX = (aw - dw) / 2; fitY = top + (ah - dh) / 2; fitW = dw; fitH = dh;
                e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                e.Graphics.DrawImage(frame, fitX, fitY, dw, dh);
            }
            if (picking)
            {
                using (SolidBrush dim = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) e.Graphics.FillRectangle(dim, fitX, fitY, fitW, fitH);
                if (dragging)
                {
                    Rectangle r = new Rectangle(Math.Min(p0.X, p1.X), Math.Min(p0.Y, p1.Y), Math.Abs(p0.X - p1.X), Math.Abs(p0.Y - p1.Y));
                    r.Intersect(new Rectangle(fitX, fitY, fitW, fitH));
                    using (SolidBrush lite = new SolidBrush(Color.FromArgb(50, 255, 255, 255))) e.Graphics.FillRectangle(lite, r);
                    using (Pen pen = new Pen(Color.FromArgb(212, 175, 55), 2f)) e.Graphics.DrawRectangle(pen, r);
                }
                using (Font f = new Font("Segoe UI", 11f, FontStyle.Bold)) { e.Graphics.DrawString("Drag a box around the part you want in its own window.  Esc cancels.", f, Brushes.White, fitX + 10, fitY + 8); }
            }
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (picking && e.Button == MouseButtons.Left && fitW > 0 && new Rectangle(fitX, fitY, fitW, fitH).Contains(e.Location)) { dragging = true; p0 = e.Location; p1 = e.Location; Invalidate(); }
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) { p1 = e.Location; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!dragging) return;
            double x0 = (Math.Min(p0.X, p1.X) - fitX) / (double)fitW, y0 = (Math.Min(p0.Y, p1.Y) - fitY) / (double)fitH;
            double x1 = (Math.Max(p0.X, p1.X) - fitX) / (double)fitW, y1 = (Math.Max(p0.Y, p1.Y) - fitY) / (double)fitH;
            x0 = Math.Max(0, Math.Min(1, x0)); y0 = Math.Max(0, Math.Min(1, y0)); x1 = Math.Max(0, Math.Min(1, x1)); y1 = Math.Max(0, Math.Min(1, y1));
            EndPick();
            if (x1 - x0 >= 0.02 && y1 - y0 >= 0.02) ViewAddArea(idx, x0, y0, x1 - x0, y1 - y0);      // a stray click or a tiny box makes nothing
        }
        protected override void OnDoubleClick(EventArgs e) { base.OnDoubleClick(e); if (!picking) ToggleFull(); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { if (picking) EndPick(); else if (full) ToggleFull(); }
        }
        void ToggleFull()
        {
            if (!full) { savedBounds = Bounds; savedStyle = FormBorderStyle; WindowState = FormWindowState.Normal; FormBorderStyle = FormBorderStyle.None; if (bar != null) bar.Visible = false; Bounds = Screen.FromControl(this).Bounds; full = true; }
            else { FormBorderStyle = savedStyle; if (bar != null) bar.Visible = true; Bounds = savedBounds; full = false; }
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            bool none; lock (viewForms) { ViewForm me; if (viewForms.TryGetValue(idx, out me) && me == this) viewForms.Remove(idx); none = viewForms.Count == 0; }
            lock (frameLock) { if (frame != null) { frame.Dispose(); frame = null; } }
            if (!byEngine && !viewAskStop)
            {
                if (idx >= AREAID0) { lock (viewAreaWant) { viewAreaWant.Remove(idx); } }       // the area is no longer wanted
                else viewWholeAll = false;                                                       // a whole-screen window was closed: only the open ones from now on
                if (none) ThreadPool.QueueUserWorkItem(delegate(object o) { ViewEnd(true); });   // the last window was closed: stop looking
                else ViewNudge();
            }
            base.OnFormClosed(e);
        }
    }

    // ---- the keyboard and mouse hooks (2.64: on their own thread; capture only while the other computer has answered in the last 2 seconds)
    static bool Live() { return leading && (Stopwatch.GetTimestamp() - Interlocked.Read(ref lastContactTs)) < 2 * Stopwatch.Frequency; }

    static IntPtr KbProc(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0)
        {
            int vk = Marshal.ReadInt32(l, 0), scan = Marshal.ReadInt32(l, 4), fl = Marshal.ReadInt32(l, 8);
            if ((fl & 0x10) == 0)
            {
                int msg = w.ToInt32();
                bool up = (msg == 0x101 || msg == 0x105);
                if (vk == 0xA2 || vk == 0xA3 || vk == 0x11) ctrlDown = !up;
                if (vk == 0xA4 || vk == 0xA5 || vk == 0x12) altDown = !up;
                if (vk == 0xA0 || vk == 0xA1 || vk == 0x10) shiftDown = !up;
                if (Live())
                {
                    // two keys that ALWAYS work, never sent across: Ctrl+Alt+Q ends the crossing and switches the engine off; Ctrl+Alt+Shift+M hands the mouse and keyboard back at once
                    if (!up && vk == 0x51 && ctrlDown && altDown) { escapeQuit = true; return (IntPtr)1; }
                    if (!up && vk == 0x4D && ctrlDown && altDown && shiftDown) { handBackNow = true; return (IntPtr)1; }
                    SendLead("KEY", vk + "," + scan + "," + ((fl & 1) != 0 ? 1 : 0) + "," + (up ? 1 : 0));
                    Interlocked.Increment(ref keysSent);      // TEMP-TEST: cross-key-trace
                    return (IntPtr)1;
                }
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, w, l);
    }
    static volatile int ancX = 0, ancY = 0;                          // 2.81: where this computer's pointer is frozen while the mouse is on the other computer (the spot it left from)
    static readonly object mvLock = new object();
    static int hookDx = 0, hookDy = 0, hookCnt = 0;                  // movement collected by the mouse hook since the loop last took it
    static IntPtr MsProc(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0)
        {
            int msg = w.ToInt32();
            bool live = Live();
            // 2.81: while the mouse is on the other computer, movement is swallowed here, so this computer's pointer stays frozen where it left (no more jumping to the middle).
            // The pointer never moves, so the position Windows reports is the anchor plus this one movement: that difference is the movement to send across.
            if (live && msg == 0x200)
            {
                int ddx = Marshal.ReadInt32(l, 0) - ancX, ddy = Marshal.ReadInt32(l, 4) - ancY;
                if (ddx != 0 || ddy != 0) lock (mvLock) { hookDx += ddx; hookDy += ddy; hookCnt++; }
                return (IntPtr)1;
            }
            if (live && (msg == 0x20A || msg == 0x20E))
            {
                int delta = (short)((Marshal.ReadInt32(l, 8) >> 16) & 0xFFFF);
                SendLead(msg == 0x20A ? "WHEEL" : "HWHEEL", delta.ToString());
                return (IntPtr)1;
            }
            string bt = null; bool bdown = false;
            if (msg == 0x201) { bt = "L"; bdown = true; } else if (msg == 0x202) { bt = "L"; }
            else if (msg == 0x204) { bt = "R"; bdown = true; } else if (msg == 0x205) { bt = "R"; }
            else if (msg == 0x207) { bt = "M"; bdown = true; } else if (msg == 0x208) { bt = "M"; }
            if (bt != null)
            {
                if (live)
                {
                    if (bt == "L") swL = bdown; else if (bt == "R") swR = bdown; else swM = bdown;
                    SendLead(bdown ? "DOWN" : "UP", bt);
                    return (IntPtr)1;     // swallowed here, so the Helper's own Aurora/bar/menu on THIS computer never see them
                }
                // not capturing any more (handing back, or the other side went quiet): a press that was swallowed still has its RELEASE swallowed,
                // so Windows and the Helper never see a release without its press (that confused the Helper's mouse handling after a hand-back)
                if (!bdown)
                {
                    if (bt == "L" && swL) { swL = false; return (IntPtr)1; }
                    if (bt == "R" && swR) { swR = false; return (IntPtr)1; }
                    if (bt == "M" && swM) { swM = false; return (IntPtr)1; }
                }
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, w, l);
    }

    static void HookMain()
    {
        hookThreadId = GetCurrentThreadId();
        IntPtr kh = SetWindowsHookEx(13, kbDel, GetModuleHandle(null), 0);
        IntPtr mh = SetWindowsHookEx(14, msDel, GetModuleHandle(null), 0);
        kbHook = kh; msHook = mh;
        hookReady.Set();
        if (kh == IntPtr.Zero || mh == IntPtr.Zero)
        {
            if (kh != IntPtr.Zero) UnhookWindowsHookEx(kh);
            if (mh != IntPtr.Zero) UnhookWindowsHookEx(mh);
            return;
        }
        XMSG m;
        while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { TranslateMessage(ref m); DispatchMessage(ref m); }
        UnhookWindowsHookEx(kh); UnhookWindowsHookEx(mh);
    }
    static void StartHooks()
    {
        hookReady.Reset(); kbHook = IntPtr.Zero; msHook = IntPtr.Zero;
        hookThread = new Thread(HookMain); hookThread.IsBackground = true; hookThread.Name = "AmitCrossHooks";
        hookThread.Start();
        hookReady.WaitOne(1500);
    }
    static void StopHooks()
    {
        uint id = hookThreadId; Thread t = hookThread;
        if (id != 0) PostThreadMessage(id, 0x0012, IntPtr.Zero, IntPtr.Zero);
        if (t != null) { try { t.Join(1500); } catch { } }
        kbHook = IntPtr.Zero; msHook = IntPtr.Zero; hookThread = null; hookThreadId = 0;
    }

    static void StopLeading(Rectangle scr, double frac, bool sendRelease)
    {
        if (!leading) return;
        leading = false; returnFrac = -1;
        if (sendRelease) SendLead("RELEASE", "");
        // a button that was swallowed on its way down: give its release a moment to arrive (and be swallowed) before the hooks go
        for (int i = 0; i < 40 && (swL || swR || swM); i++) Thread.Sleep(20);
        StopHooks();
        swL = false; swR = false; swM = false;
        if (frac >= 0) PlaceAt(leadSide, frac, scr, 3);
        stateWord = "idle"; stateNote = "";
        Thread.Sleep(250);
    }

    // hand the mouse back to the leader and keep saying so until it confirms (a single message could be lost)
    static void BeginLeave(Pair p, IPEndPoint to, double frac)
    {
        pendingLeavePair = p; pendingLeaveTo = to; pendingLeavePayload = Inv(frac);
        pendingLeaveUntil = DateTime.UtcNow.AddSeconds(3); nextLeaveSend = DateTime.UtcNow.AddMilliseconds(300);
        SendTo(p, to, "LEAVE", pendingLeavePayload);
    }

    // the receiving computer moves the pointer with an ABSOLUTE mouse event, not SetCursorPos: it is a real mouse move that programs (and the Helper's Aurora ring,
    // which lights the wedge under the pointer) are told about, and it is not made faster or slower by the pointer-speed setting
    static void MovePointerTo(int x, int y, Rectangle scr)
    {
        int w = Math.Max(1, scr.Width - 1), h = Math.Max(1, scr.Height - 1);
        int ax = (int)((x - scr.Left) * 65535.0 / w), ay = (int)((y - scr.Top) * 65535.0 / h);
        mouse_event(0x8001u, ax, ay, 0, UIntPtr.Zero);     // MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE
    }

    static void Loop()
    {
        Log("engine started");
        // 2.74: the port is opened EXCLUSIVELY (no ReuseAddress) and never handed to a program this helper starts. Before, a leftover copy of the socket kept inside a recorder
        // or the AmitCoder engine from the previous helper sat beside the new one and swallowed the other computer's replies, with no error anywhere.
        string bindWhy = ""; bool bound = false;
        for (int bi = 0; bi < 20 && !stopFlag && !bound; bi++)
        {
            try { udp = new UdpClient(); udp.Client.Bind(new IPEndPoint(IPAddress.Any, PORT)); NoInherit(udp.Client); udp.EnableBroadcast = true; try { udp.Client.IOControl(-1744830452, new byte[] { 0 }, null); } catch { } bound = true; }
            catch (Exception ex) { bindWhy = ex.Message; try { udp.Close(); } catch { } udp = null; Thread.Sleep(250); }
        }
        if (!bound) { stateWord = "off"; stateNote = "could not open the network port (an old copy of Amit may still be holding it): " + bindWhy; Log(stateNote); return; }
        int myGen = engineGen;
        tcpThread = new Thread(delegate() { TcpLoop(myGen); }); tcpThread.IsBackground = true; tcpThread.Name = "AmitCrossPictures"; tcpThread.Start();
        stateWord = "idle"; stateNote = "";
        DateTime nextHello = DateTime.MinValue, nextHouse = DateTime.MinValue;
        XPOINT p;

        while (!stopFlag)
        {
            try
            {
                Rectangle scr = Screen.PrimaryScreen.Bounds;
                Application.DoEvents();
                KeyTraceTick();      // TEMP-TEST: cross-key-trace

                // asked from outside (the updater before it restarts the Helper, the reload): hand the mouse back cleanly, whichever side this computer is
                if (handBackReq)
                {
                    handBackReq = false;
                    if (receiving) { BeginLeave(recvPair, recvFrom, 0.5); receiving = false; ReleaseAll(); stateWord = "idle"; stateNote = ""; Log("handed the mouse back on request"); }
                    else if (leading) handBackNow = true;
                }
                // keep telling the leader we handed the mouse back until it confirms
                if (pendingLeavePayload != null)
                {
                    if (DateTime.UtcNow > pendingLeaveUntil) pendingLeavePayload = null;
                    else if (DateTime.UtcNow >= nextLeaveSend) { SendTo(pendingLeavePair, pendingLeaveTo, "LEAVE", pendingLeavePayload); nextLeaveSend = DateTime.UtcNow.AddMilliseconds(300); }
                }

                // a picture that arrived from the other computer goes onto this computer's clipboard (it must be done on this STA thread)
                Bitmap pi = null;
                lock (imgLock) { pi = pendingImg; pendingImg = null; }
                if (pi != null) { Bitmap pic = pi; ClipAsync("placing a picture", delegate() { try { Clipboard.SetDataObject(pic, true); Log("picture placed on the clipboard"); } catch (Exception ex) { Log("could not place the picture: " + ex.Message); } }); }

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
                        {
                            // 2.73: a code entered before the other computer was found had no address and was never pinged, so it waited its 90 seconds and was dropped; look it up again each second
                            if (x.Kind == "guest" && x.Role == "lead" && !x.Confirmed && x.Ip == null) { IPAddress found; if (nearby.TryGetValue(x.Peer, out found)) x.Ip = found; }
                            if (x.Kind == "guest" && x.Role == "lead" && !x.Confirmed && x.Ip != null) SendTo(x, new IPEndPoint(x.Ip, PORT), "PING", myName);
                        }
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
                                // 2.64: the clipboard goes FIRST, before anything is captured, so a slow clipboard can never hold the person's mouse and keyboard
                                try { Pair lp = leadPair; IPEndPoint lep = new IPEndPoint(leadPair.Ip, PORT); ClipAsync("sending the clipboard", delegate() { SendClip(lp, lep); }); } catch { }
                                StartHooks();
                                if (kbHook == IntPtr.Zero || msHook == IntPtr.Zero) { StopHooks(); SendLead("RELEASE", ""); Log("could not capture the keyboard and mouse"); cooldown = DateTime.UtcNow.AddSeconds(5); }
                                else
                                {
                                    returnFrac = -1; escapeQuit = false; handBackNow = false; ctrlDown = false; altDown = false; shiftDown = false; swL = false; swR = false; swM = false;
                                    lastPong = DateTime.UtcNow; lastPingOut = DateTime.UtcNow; leadStarted = DateTime.UtcNow; mismatchCount = 0;
                                    Interlocked.Exchange(ref lastContactTs, Stopwatch.GetTimestamp());
                                    // 2.81: freeze the pointer where it left (kept 120 pixels inside the edges so a fast move is never cut short by the screen edge)
                                    ancX = Math.Max(scr.Left + 120, Math.Min(scr.Right - 121, p.X)); ancY = Math.Max(scr.Top + 120, Math.Min(scr.Bottom - 121, p.Y));
                                    lock (mvLock) { hookDx = 0; hookDy = 0; hookCnt = 0; }
                                    leading = true;
                                    SetCursorPos(ancX, ancY);
                                    stateWord = "leading"; stateNote = "mouse and keyboard are on " + target.Peer;
                                    Log("capturing: the mouse and keyboard are on " + target.Peer);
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
                if (escapeQuit) { StopLeading(scr, 0.5, true); escapeQuit = false; Log("Ctrl+Alt+Q: crossing ended and the engine switched off"); lock (sync) { enabled = false; } Save(); stopFlag = true; continue; }
                if (handBackNow) { handBackNow = false; StopLeading(scr, 0.5, true); Log("mouse and keyboard handed back (emergency keys or a restart is coming)"); continue; }
                if (returnFrac >= 0) { StopLeading(scr, returnFrac, false); continue; }
                if ((DateTime.UtcNow - lastPong).TotalMilliseconds > 3000) { StopLeading(scr, 0.5, false); Log("lost contact, mouse is back here"); continue; }
                int hdx, hdy, hcnt;
                lock (mvLock) { hdx = hookDx; hdy = hookDy; hcnt = hookCnt; hookDx = 0; hookDy = 0; hookCnt = 0; }
                if (hcnt > 0) { if (hdx != 0 || hdy != 0) SendLead("MOVE", hdx + "," + hdy); }
                else
                {
                    // fallback (the hook delivered nothing, for example while capture is paused): the old way, measure how far the pointer moved from the anchor and put it back
                    GetCursorPos(out p);
                    int dx = p.X - ancX, dy = p.Y - ancY;
                    if (dx != 0 || dy != 0) { SetCursorPos(ancX, ancY); SendLead("MOVE", dx + "," + dy); }
                }
                if ((DateTime.UtcNow - lastPingOut).TotalMilliseconds > 500) { SendLead("PING", myName); lastPingOut = DateTime.UtcNow; }      // twice a second: one lost message can never drop the capture (the window is 2 seconds)
                Thread.Sleep(2);
            }
            catch (Exception ex) { Log("loop error: " + ex.Message); Thread.Sleep(200); }
        }
        try { if (leading) StopLeading(Screen.PrimaryScreen.Bounds, 0.5, true); } catch { }
        try { if (receiving) { SendTo(recvPair, recvFrom, "LEAVE", "0.5"); receiving = false; ReleaseAll(); } } catch { }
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
        if (leading && hit == leadPair) Interlocked.Exchange(ref lastContactTs, Stopwatch.GetTimestamp());     // the other computer is alive: the hooks may keep capturing for 2 more seconds

        // 2.64: every answer also says whether THIS computer believes it is being controlled by that peer (4th field)
        // 2.65: a PING from the computer that is controlling this one is proof it is alive (a still mouse sends no MOVE, and used to look like a dead leader after 4 s)
        if (type == "PING" && receiving && recvPair == hit && hit.Role != "lead") lastLeaderPacket = DateTime.UtcNow;
        if (type == "PING") { SendTo(hit, from, "PONG", "ok|" + hit.Expires + "|" + (hit.Session ? "1" : "0") + "|" + (receiving && recvPair == hit ? "1" : "0")); return; }
        if (type == "PONG")
        {
            lastPong = DateTime.UtcNow;
            string[] pp = payload.Split('|');
            if (!hit.Confirmed && pp.Length >= 3 && pp[0] == "ok") { long.TryParse(pp[1], out hit.Expires); hit.Session = pp[2] == "1"; hit.Confirmed = true; Save(); Log("guest pairing confirmed by " + hit.Peer); }
            // a mismatch: this computer is holding the mouse and keyboard but the other one says it is NOT being controlled (its hand-back message was lost, or it ended on its own).
            // Two such answers in a row and the mouse and keyboard come back at once instead of waiting for the other side to go quiet.
            if (leading && leadPair == hit && pp.Length >= 4 && (DateTime.UtcNow - leadStarted).TotalSeconds > 2)
            {
                if (pp[3] == "1") mismatchCount = 0;
                else if (++mismatchCount >= 2) { returnFrac = 0.5; Log("the other computer says it is not being controlled: taking the mouse and keyboard back"); }
            }
            return;
        }
        if (type == "ACK") { gotAck = true; lastPong = DateTime.UtcNow; return; }
        if (type == "LEAVE")
        {
            SendTo(hit, from, "LEAVEACK", "");                 // always confirm, even if this side already let go
            if (leading && leadPair == hit) returnFrac = ParseD(payload);
            return;
        }
        if (type == "LEAVEACK") { pendingLeavePayload = null; return; }
        if (type == "CLIP") { string clipText = payload; ClipAsync("placing text", delegate() { SetClip(clipText); }); return; }

        // everything below means "the peer is controlling THIS computer"
        if (hit.Role == "lead") return;                       // a pairing where this computer only leads never accepts input (nor lets its screen be looked at)
        if (type == "VIEW") { HandleViewRequest(hit, from, payload); return; }
        if (type == "ENTER")
        {
            if (leading) return;
            string[] ep = payload.Split(',');
            string exitSide = ep.Length > 0 ? ep[0] : "right";
            entrySide = Opposite(exitSide);
            PlaceAt(entrySide, ep.Length > 1 ? ParseD(ep[1]) : 0.5, scr, 1);
            receiving = true; recvPair = hit; recvFrom = from; overshoot = 0; lastLeaderPacket = DateTime.UtcNow;
            stateWord = "receiving"; stateNote = "controlled from " + hit.Peer;
            Log("receiving: the mouse and keyboard are controlled from " + hit.Peer);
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
                BeginLeave(hit, recvFrom, EdgeFrac(entrySide, p, scr));      // repeated until the leader confirms it
                stateWord = "idle"; stateNote = "";
                { Pair hp = hit; IPEndPoint rfp = recvFrom; ClipAsync("sending the clipboard", delegate() { SendClip(hp, rfp); }); }      // after the hand-back message, on its own thread (3.23), so a slow clipboard never delays anything
            }
            else MovePointerTo(Clamp(p.X + dx, scr.Left, scr.Right - 1), Clamp(p.Y + dy, scr.Top, scr.Bottom - 1), scr);
        }
        else if (type == "DOWN") ClickButton(payload, true);
        else if (type == "UP") ClickButton(payload, false);
        else if (type == "KEY")
        {
            string[] d = payload.Split(',');
            int vk = int.Parse(d[0]), scan = int.Parse(d[1]); bool ext = d[2] == "1", up = d[3] == "1";
            keybd_event((byte)vk, (byte)scan, (ext ? 1u : 0u) | (up ? 2u : 0u), UIntPtr.Zero);
            keysRecv++;      // TEMP-TEST: cross-key-trace
            if ((DateTime.UtcNow - keysFrontAt).TotalSeconds > 1) { keysFront = FrontForKeys(); keysFrontAt = DateTime.UtcNow; }
            int id = vk | (ext ? 0x100 : 0);
            if (up) pressed.Remove(id); else pressed.Add(id);
        }
        else if (type == "WHEEL") mouse_event(0x800, 0, 0, unchecked((uint)int.Parse(payload)), UIntPtr.Zero);
        else if (type == "HWHEEL") mouse_event(0x1000, 0, 0, unchecked((uint)int.Parse(payload)), UIntPtr.Zero);
        else if (type == "RELEASE") { receiving = false; ReleaseAll(); stateWord = "idle"; stateNote = ""; }
    }
}
