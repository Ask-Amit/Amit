// Amit Installer - a real double-clickable installer. No right-click, no
// "Run with PowerShell" - just double-click and it runs.
//
// REWORK (2026-07-13): the previous version downloaded Install_AmitTracker.ps1
// and all of its sibling files live from GitHub at install time. That put
// every single install at the mercy of whatever networking quirk the user's
// machine happened to have that day - antivirus interception, corporate
// proxies, .NET certificate-revocation-check hangs, whatever. Different for
// every browser/AV/network combination, impossible to chase down one at a
// time for every user forever.
//
// Fix: every file the installer needs is now embedded directly inside this
// .exe at compile time and extracted straight to disk. Nothing needs to be
// fetched over the network for the install itself to succeed - ever, on any
// machine. The only network call left is a short, best-effort, non-blocking
// check for a newer version, which can fail silently without affecting the
// install at all.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

class AmitInstaller
{
    // Bump this alongside VERSION at repo root whenever this exe is rebuilt.
    // Kept in lockstep with the Computer Health dashboard's own version
    // number (Ryan's direct request 2026-07-16) - the installer literally
    // embeds the dashboard as a resource, so one shared number means you
    // can look at either version and immediately know if the other is
    // stale, instead of cross-referencing two independent counters.
    const string CURRENT_VERSION = "6.46";   // 6.46: Helper 3.41 - Show Amit tips: one per button, large, clear of the pointer. 6.45: Helper 3.40 - Show Amit: pick several items, save them to a new window, take off or rename the original. 6.44: Helper 3.39 - Show Amit tips no longer sit under the pointer. 6.43: Helper 3.38 - Change my Aurora is not on the ring. 6.42: Helper 3.37 - ring profiles; Change my Aurora opens the Hub. 6.41: Helper 3.36 - My Words fixes apply to dictated words. 6.40: Helper 3.35 - Ask Amit button on the Dictate window. 6.39: Helper 3.34 - a default Aurora choice: the ring opens with the pointer on it. 6.37: Helper 3.32 - dictation safety; carries amit_watchman_setup.ps1. 6.36: Helper 3.31 - Voice keeps its question on screen, and waits for the rest of a longer button name. 6.35: Helper 3.30 - dictation code review fixes. 6.34: Helper 3.29 - dictation recovery no longer cycles. 6.33: Helper 3.28 - Amit Coder code-review fixes (faster events, no false dead engine). 6.32: Helper 3.27 - parallel Amit Coder benches (one engine per bench). 6.31: Helper 3.26 - Amit Coder asks questions inside its own split, Enter sends at once. 6.30: Helper 3.25 - Read reads a selection that already exists when the speaker is pressed. 6.29: Helper 3.24 - carries the Computer Health dashboard v5.15 (setup check on the Overview). 6.28: Helper 3.23 - My Computers: a picture or text crossing can no longer hold up the mouse (clipboard jobs run on their own thread with a time limit). 6.27: Helper 3.22 - Show Amit One bill (front and back), a large page is no longer cut apart, old dates flagged, scanner says why it did not scan. 6.26: Helper 3.21 - a temporary key trace in My Computers (counts keys, never records them). 6.25: Helper 3.20 - the mouse stays frozen where it left while it is on the other computer (no jumping to the middle). 6.24: Helper 3.19 - Show Amit stays open after a capture; Copy & Close and right-click. 6.15: Helper 3.10 - Workshop buttons Previous sessions and Resume last. 6.14: Helper 3.09 - Amit Workshop buttons on the bar. 6.13: Helper 3.08 - Show Amit: zoom in the receipt pop-ups. 6.12: Helper 3.07 - Show Amit: processed and duplicate receipts marked, closes after the last. 6.11: Helper 3.06 - Show Amit: receipt pop-ups, Verified sends each to AmitBooks. 6.10: Helper 3.05 - AmitBooks Scan bill and Photo bill read receipts in Show Amit with one press. 6.09: Helper 3.04 - Show Amit: Return to form sends receipts to AmitBooks. 6.08: Helper 3.03 - Show Amit Receipts: invoice or transaction number, picture updated on rescan. 6.07: Helper 3.02 - Show Amit Receipts: reads PO and contract codes, checks them, one Job / customer line. 6.06: Helper 3.01 - Show Amit Receipts: turns and straightens receipts, vendor address and phone, handwriting, Verified button with a dollar tally. 6.05: Helper 3.00 - Show Amit Receipts: unverified receipts in red, double-click a receipt for its details. 6.04: Helper 2.99 - Show Amit Receipts: card last four digits, each receipt numbered by date and filed. 6.03: Helper 2.98 - Show Amit Receipts button, fit to window, full-screen button. 6.02: Helper 2.95 (photos in Ask Amit chats on the person's own Claude). 6.01: Helper 2.94 - Show Amit editor Clear, Rotate, Flip, Select. 6.00: Helper 2.93 - Show Amit editor buttons Open file, Screenshot, Mobile, Scanner. 5.98: Helper 2.91 - Send to form brings back the browser window that opened it. 5.97: Helper 2.90 - the Aurora works on a monitor scaled differently from the main one. 5.96: Helper 2.89 - Send to form puts the person back on the page. 5.95: Helper 2.88 - a Show Amit capture for a form stays open; fill log. 5.94: Helper 2.87 - Show Amit has a Send to form button. 5.93: Helper 2.86 - Show Amit window title shows the Helper version. 5.92: Helper 2.85 - Show Amit hands a quick capture back to the page that opened it. 5.91: Helper 2.84 - the bar Books button opens AmitBooks/AmitBooks.html. 5.90: Helper 2.83 - AmitFill (read a Show Amit picture and fill a form on the person's own Claude). 5.89: Helper 2.82 - dictation uses a text box near the pointer (clicks into it) and takes the focus back from the Amit window before typing. 5.88: Helper 2.81 - the question window is only for build approvals now; a real question is answered in plain chat text in Amit Coder instead. 5.77: Helper 2.70 - View screen windows cannot hide: they step across the main monitor and come to the front. 5.76: 5.76: Helper 2.69 - View screen area windows: drag a box on the other computer's screen to get its own window. 5.75: 5.75: Helper 2.68 - a smoother View screen (one open connection, one thread per screen, faster capture). 5.74: 5.74: Helper 2.67 - View screen: look at the other computer's screens, one window per monitor. 5.73: 5.73: Helper 2.66 - Show Amit's picker forces itself above a full-screen window and the Helper record says what was in front. 5.72: 5.72: Helper 2.65 - a still mouse is not a dead leader (the controlled computer no longer hands the mouse back because the other mouse paused). 5.71: 5.66: Helper 2.59 - the Default Aurora cannot be changed. 5.65: Helper 2.58 - the wheel steps through saved Auroras; the Aurora editor comes to the front. 5.64: Helper 2.57 - Change my Aurora is always on the Aurora profile. 5.63: Helper 2.56 - the question window takes the keyboard once listening has started, and listening cannot be stopped while it starts. 5.62: Helper 2.55 - a temporary input recorder in the question window. 5.61: Helper 2.54 - a window with one question is headed just Question. 5.60: Helper 2.53 - the Coder microphone is switched off before a question window opens and comes back after the last question. 5.59: Helper 2.52 - speech recognition is left running when a question window opens and it is already listening; the log records what each question window hears and does. 5.58: Helper 2.51 - the question window makes no sound, carries the Amit icon and stays on top without taking the cursor. 5.57: Helper 2.50 - in the question window a repeated number counts, a question acts without waiting for the finished words, and the window is tall enough. 5.56: Helper 2.49 - the question window no longer cycles, nothing pops up over it, words show as spoken, and you are put back where you were. 5.55: Helper 2.48 - every Amit Coder question and approval opens in the Amit Question window; closing it keeps the Coder microphone on. 5.54: Helper 2.47 - the Amit Question popup (menu id amit-question): a window with numbered rows (0-9) plus an Other box, answered by click, keyboard number, or a spoken number; AmitQuestionPopup.html is delivered, bridge routes /api/question/open and /api/question/result. Local only, not released. 5.53: Helper 2.46 - Amit Coder permission sets: up to 10 named sets, chosen and changed per session, with the engine asking by the chosen set. 5.52: Helper 2.45 - Amit Coder: the agreed permission rules for Ask me very little with undo copies; a command with no explanation is sent back to be explained; only a second program on the same chat is closed. 5.51: Helper 2.43 - the Amit Coder approval card reads as a confident ask, not self-doubt, and no longer calls an ordinary well-described command "unclear". 5.50: Helper 2.42 - the Amit Coder "newer version" banner no longer loops; a new "how should Amit explain things to you" setting. 5.49: Helper 2.41 - Amit Coder attachments and Show Amit capture. 5.48: Helper 2.40 - waits for a running Coder job. 5.47: Helper 2.39 - Coding microphone stays on. 5.46: Helper 2.38 - microphone and speaker; the bar comes back after setup. 5.45: Helper 2.37 - permission levels. 5.44: Helper 2.36 - the coding screen buttons and light setup. 5.43: Helper 2.35 - the install again sets up Claude Code (Anthropic's one-line install, no VS Code) and Node.js 22 or later, and offers to connect the person's own Claude account. 5.41: Helper 2.33 - phone questions with no screen name are answered. 5.40: Helper 2.32 - phone photos are seen; custom buttons are built on the person's own Claude. 5.39: Helper 2.31 - the self-update can no longer be stranded. 5.38: Helper 2.30 - the five Aurora buttons on every computer. 5.37: Helper 2.29 - finds Claude Code inside VS Code. 5.36: Helper 2.28 - Ask Amit on the person's own Claude. 5.35: Helper 2.27 - Connect my Claude on the shortcut window. 5.34: Helper 2.26 - linked Claude emails in the premium check. 5.33: Helper 2.25 - J and F shortcut buttons on the person's own Claude (amit_claude_run.ps1, amit_claude_hook.ps1 and AmitClaudePopup.html are delivered). 5.31: Helper 2.23 - custom script buttons (the toolkit files amit_script_routes.ps1, amit_script_check.ps1, amit_script_host.ps1, amit_run_script.ps1, AmitToolkit.psm1, never_list.json and AmitScriptPopup.html are delivered; the bar step run_script). 5.30: Helper 2.22 - the Aurora ring can follow a whole bar profile automatically (a set line profile<TAB>Name; the Aurora editor lists Whole profile choices). 5.29: Helper 2.21 - the Aurora ring uses each button's own icon (emoji or an imported picture), icons only with 7 or more wedges with the name on hover; a button icon can be an imported picture (Hub v9.05, bridge v1.20). 5.28: Helper 2.20 - the Aurora ring can be edited (a window to pick items, order, letters/pictures, several sets) and its five original choices are bar buttons (menu ids ring-dictate, ring-showamit, ring-voice, ring-talk, ring-mobile). 5.27: Helper 2.17 - Voice runs at once on an exact match. 5.26: 5.26: Helper 2.16 - Voice faster and quieter. 5.25: 5.25: Helper 2.15 - while the Amit Keyboard page is on its Learn or Keyboard sets tab, the function keys F1-F24 are kept from the browser in front AND recorded by the Helper itself, so a key can be assigned without its normal action (help, full screen, reading view) happening; off during the 30 second Test; page v1.07. 5.24: Helper 2.14 - the function keys F1-F24 are kept from the program in front only while a browser window is in front (the Keyboard page lives inside the Hub page, so the page no longer needs focus to ask); page v1.05. 5.23: Helper 2.13 - while the Amit Keyboard page is learning keys (and is the window in front) the function keys F1-F24 are kept from the program in front, so F2/F5 no longer rename or refresh while you teach the keyboard; bridge route /api/keyboard/status takes swallow=1. 5.22: Helper 2.12 - dictation starts on a fresh listening page every time, checks the internet first, and warns within 2 seconds when no words come back. 5.21: Helper 2.11 - the picture button only opens Show Amit (empty, with Capture and Open), and the picture goes back to the chat it came from (?origin= tag; the Amit Live window leaves tagged pictures alone); bridge v1.19. 5.20: Helper 2.10 - four causes fixed: the stuck right button after Voice from the keyboard, Amit Mouse taking the Aurora button, the Amit Mouse on/off state not being saved (and the Hub page overwriting it), and the Amit keys firing during keyboard setup. 5.19: Helper 2.09 - a button can open Show Amit. 5.18: Helper 2.08 - each phone is tracked by its own name and id (a personal phone and a push-button phone are two phones), the Amit Phone tab lists them, and the old QR pairing is removed. 5.17: Helper 2.07 - the home hop (a phone at home opens the Pad from Amit Mobile). 5.16: Helper 2.06 - the Pad keeps its connection open (smooth mouse by name). 5.15: Helper 2.05 - the Pad pairing QR and link use the computer name, the number is the backup. 5.14: Helper 2.04 - ready for the new home address: the Helper, the bridge (v1.18) and the updater trust askamit.org as well as ask-amit.github.io; carries 2.03 (print works with more than one screen). 5.13: Helper 2.02 - Print in Show Amit: a Print button with a printer picture on the tools row next to Undo (also File > Print and Ctrl+P) opens the existing Amit print preview; the header shows the real Amit icon. 5.12: Helper 2.01 - Show Amit pulls in old pictures: an Add picture button and File > Add a picture from a file (opens in the Show Amit folder), File > Open a saved shot or picture opens any picture or .amitshot in a new window, pictures dragged from File Explorer onto the editor are added as items, the zoom buttons float at the bottom left. 5.11: Helper 2.00 - the new Show Amit look: a slim header with tabs for the other open shots, an Add to your picture row of small tools, an On this picture list where every mark is its own item, a Send to an app panel, and an Ask Amit bar under the picture; the save, open and send-to-Amit paths are unchanged. 5.10: Helper 1.99 - the Amit Pad master menu (Mouse, Navigation, Photo, Ask Amit), a phone belongs to the signed-in person, home-screen icon, the Pad switch, the Amit Phone tab of the Hub, and the Windows actions for buttons. 5.09: Helper 1.97 - app crash capture (amit_appcrash.ps1 added to the delivered files). 5.08: Helper 1.93 - dictation no longer locks up: the listening page has ONE restart path (old recognizer closed first, other restart requests ignored while one runs), plus the words-only rename Amit Live -> Amit Helper. 5.07: Helper 1.92 - WATCH MODE: a switch for when the computer crashes (no idle stop, a permanent daily trace, amit_crash_check.ps1 packages the trace and Windows events after a hard shutdown, and notes every Windows crash so the Hub can say so at sign-in). 5.06: installer only, no Helper change - the install no longer installs Node.js or asks about a Claude account (Install_AmitTracker.ps1 -WithClaude turns those steps back on for a later release); it just installs. 5.05: Helper 1.90 - the welcome sequence at every sign-in: real checks (health, Helper bar open for 30 seconds, Amit Live opens for a second), an X and a way to troubleshoot when one fails, the word INITIALIZED when all is up. 5.04: Helper 1.89 - the Amit welcome card: "Amit is waking up" at sign-in, and the hardware-sensor permission is asked ONCE with a plain explanation (a Windows task then starts the reader with no prompt at later sign-ins). 5.03: Helper 1.88 - AMIT KEYBOARD: Windows raw input tells keyboards apart; numbered sets per keyboard; a key, a pair of keys or a key with Ctrl/Shift/Alt/Windows sends keys, runs a bar button, switches set or does nothing (press, double press, hold); hold Space then 1-9 switches set; Ctrl+Alt+Shift+M also switches every keyboard set off and back to Set 1; the Amit menu Keyboard tab. 5.02: Helper 1.87 - the Mouse tab shows a real ON/OFF switch and an Open button. 5.01: Helper 1.86 - the Mouse tab of the Amit menu lists the sets of the mouse that opened it. 5.00: Helper 1.85 - the wheel opens the menu while Voice is listening. 4.99: Helper 1.84 - the middle button and the Amit menu work while dictation is running. 4.98: 4.98: Helper 1.83 - the middle button runs the standard locked button Settings > Amit menu (no special code), added by the bar program on every computer; the Helper starts the bar if it is not running. 4.97: Helper 1.82 - Amit Mouse pauses the sets (and the middle button menu) while the person edits on its Hub tab; they resume by themselves; a Test button. 4.96: Helper 1.81 - the button step Open a menu (the bar asks the Helper to open a menu by id; the Hub editor lists the menus from the Helper). 4.95: Helper 1.80 - the list of menus and pop-ups with the way each one opens (/api/menus, /api/menu/open); the middle button opens its default menu from that list. 4.94: Helper 1.79 - a mouse can never be left with no way to left-click (Amit Mouse safety). 4.93: Helper 1.78 - Amit Mouse follows the mouse in use (checked only on a new focus). 4.92: Helper 1.77 - dictation follows the focus; the Dictate window opens by itself when you leave every text box and moves its words into the next text box you click into. 4.91: helper v1.75 - the Helper bar icons are centered in their buttons; carries 1.74. 4.90: helper v1.74 - a single middle click opens the Amit menu with Voice off (Voice first, Dictate second); carries 1.73 (every Show Amit capture saved at once). 4.89: helper v1.72 - Amit Mouse for every non-primary mouse (all buttons changeable), held-back clicks still drag, Ctrl+Alt+Shift+M switch. 4.88: helper v1.71 - Amit Mouse: Windows raw input tells mice apart, the Hub setup (side buttons, wheel, tilt) runs on this computer (/api/mouse/sync, /api/mouse/status). 4.85: helper v1.68 (the Amit menu with Voice, Mouse and Keyboard tabs, Esc, Voice turns off with the menu, the left button can never be held by the menu) and the Amit Preview page with its Helper routes (/api/preview/*), delivered by the updater and carried here. 4.84: helper v1.63 - the Voice menu: while Voice is listening, the wheel opens a menu of every command Voice understands. 4.83: helper v1.62 - Voice acts when the middle button is let go (a click starts Voice, a hold is reserved for the mouse set picker). 4.82: helper v1.60 - a phone photo note is not lost, Amit answers it. 4.81: 4.79: helper v1.56 - the Dictate window (amit_dictate.html) and a blinking microphone when dictating into a text box; the updater never replaces a newer helper with an older published one. 4.75: helper files + the Amit bar - Update and reload (amit_reload.ps1) and the bar program built on the computer from AmitBar.cs, new bar steps (Open a file, Open a program, Audio setting), new helper routes (/api/programs, /api/files/*, /api/audio/*, /api/bar/sync). 4.74: helper v1.51 - a preview goes beside WHICHEVER window the person was in (the Hub, VS Code, anything), and that window is put back afterwards. 4.73: helper v1.50 - PREVIEW SPLIT: any window titled "... Preview" splits the screen (VS Code left, preview right, focus back to VS Code) wherever the preview was opened from. 4.72: helper v1.49 - the voice command "preview" opens the Amit Preview window (paste HTML, see it drawn). 4.71: helper v1.48 - the Whisper/Read taskbar icons are sharp: the icon files carry the exact Windows taskbar sizes (24/30/36 px and more), and the helper sets them on the Edge windows itself and keeps them there while in use. 4.70: helper v1.43 + bridge v1.13 - each part of Amit has its own icon (Whisper = microphone, Read = speaker, Show Amit = camera; Ask Amit keeps the aleph); the Read windows are named "Amit Read". 4.69: helper v1.42 + bridge v1.12 - READ, the fourth choice in the Amit Live ring (a see-through speaker that reads aloud what the person points at, in their own saved voice; voice window with live changes on a double click; new page amit_talk.html). 4.68: helper v1.32 + bridge v1.11 - a Show Amit button in the Show Amit editor sends the shot to Amit in the person's Ask Amit chat for today. 4.67: helper v1.31 - one Amit Live window only (choosing Ask Amit again focuses the open one); the window closes itself after 60 seconds without focus. 4.66: helper v1.30 + bridge v1.10 - the Amit icon in the ring opens the Amit Live window (in front, quarter x half screen, no-internet page, health snapshot). 4.65: helper v1.24.1 - Amit Live ring chooses on release; Save View/Save also fill the clipboard. 4.64: helper v1.24 - a single press of the middle mouse button starts Voice. 4.63: carries the automatic updater (amit_update.ps1), Voice and the My Words sync (helper v1.23)

    // Every file Install_AmitTracker.ps1 expects to find sitting next to it.
    // Logical resource names (via plain /resource:path, no explicit name)
    // are just the bare file name, so this list doubles as both the
    // manifest resource names and the files written to disk.
    static readonly string[] EmbeddedFiles = new[]
    {
        "Install_AmitTracker.ps1",
        "amit_bridge_server.ps1",
        "amit_mobile_watcher.ps1",
        "activity_watcher2.ps1",
        "resource_watcher.ps1",
        "diagnostics_watcher.ps1",
        "app_behavior_watcher.ps1",
        "install_snapshot_watcher.ps1",
        "Run_AmitTracker.ps1",
        "AmitTracker.exe",
        "amit_icon.ico",
        "amit_icon_whisper.ico",
        "amit_icon_read.ico",
        "amit_icon_showamit.ico",
        "amit_whisper.cs",
        "amit_whisper.html",
        "amit_dictate.html",
        "amit_talk.html",
        "AmitPreview.html",
        "AmitQuestionPopup.html",
        "amit_update.ps1",
        "amit_reload.ps1",
        "amit_crash_check.ps1",
        "amit_appcrash.ps1",
        "amit_pad.html",
        "amit_pad_pair.html",
        "amit_cross.cs",
        "AmitBar.cs",
        "AmitToolkit.psm1",
        "never_list.json",
        "amit_watchman_setup.ps1",
        "amit_script_check.ps1",
        "amit_script_host.ps1",
        "amit_run_script.ps1",
        "amit_script_routes.ps1",
        "amit_coder_routes.ps1",
        "amit_coder_engine.js",
        "amit_coder_sessions.js",
        "AmitScriptPopup.html",
        "amit_claude_run.ps1",
        "amit_claude_hook.ps1",
        "AmitClaudePopup.html",
        "ComputerHealth_Dashboard.html"
    };

    [STAThread]
    static void Main()
    {
        // Guards against the install-and-launch chain running twice at once -
        // e.g. a slow double-click registering as two separate launches, or
        // someone impatiently re-running the exe while the ~10-20 second
        // install is still working and its console window looks like nothing
        // is happening. A second concurrent launch exits immediately instead
        // of running the whole chain again and opening a duplicate dashboard
        // tab (the exact bug reported 2026-07-13 - three tabs from one click).
        bool createdNew;
        using (var singleInstance = new Mutex(true, "Global\\AmitInstallerRunning", out createdNew))
        {
            if (!createdNew)
            {
                MessageBox.Show(
                    "Amit is already installing - this window can be closed. Give it 10-20 seconds to finish; " +
                    "the dashboard will open on its own when it's done.",
                    "Amit Installer",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            RunInstall();
        }
    }

    static void RunInstall()
    {
        try
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            string tempDir = Path.Combine(Path.GetTempPath(), "AmitInstallerFiles");
            Directory.CreateDirectory(tempDir);
            ExtractEmbeddedFiles(tempDir);

            string scriptPath = Path.Combine(tempDir, "Install_AmitTracker.ps1");
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + scriptPath + "\" -WithClaude -InstallerVersion " + CURRENT_VERSION,
                UseShellExecute = true
                // Deliberately NOT hidden - the walkthrough already tells
                // people "a black window will briefly appear, that's the
                // setup working" - showing it is the expected, explained
                // behavior, not something to hide.
            };
            var proc = Process.Start(psi);
            proc.WaitForExit();

            // Don't stop at "installed" - finish the job. Install_AmitTracker.ps1
            // always places Run_AmitTracker.ps1 at this exact location, so
            // start tracking immediately, rather than making someone go back
            // to the browser and click Retry themselves. Pass -NoOpenDashboard
            // (added 2026-09-05, Ryan's direct correction) - a first-time
            // person installing from the Hub via Amit Mobile's Connect Amit
            // flow should stay on the Hub, not get yanked into Computer
            // Health's dashboard just because tracking also started.
            string installedWatchersDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AmitComputerHealth", "Watchers");
            string runScript = Path.Combine(installedWatchersDir, "Run_AmitTracker.ps1");

            if (File.Exists(runScript))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + runScript + "\" -NoOpenDashboard",
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
                // Nothing visibly opens now (no dashboard pop-up) - without
                // this, a person has no way to tell the install actually
                // finished. FIXED 2026-09-05, Ryan's direct correction: the
                // original wording ("go back to your Hub tab") read as "you
                // are done" when the actual next step is putting Amit on
                // your phone - this computer being connected is only half
                // the job. Now points at the real next step explicitly.
                MessageBox.Show(
                    "This computer is now connected - it will show \"Amit Mobile: Listening\" in the Hub shortly.\n\n" +
                    "Next step: get Amit on your phone. Go back to your Hub tab and scroll down to \"Get Amit On Your Phone\" to scan the QR code (or open Amit Mobile directly from your phone's browser).",
                    "Amit Installer - Computer Connected",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(
                    "Install complete, but the tracker couldn't be started automatically - " +
                    "look for the \"Amit\" icon on your desktop and double-click it to open your Amit Hub.",
                    "Amit Installer",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Something went wrong during install:\n\n" + ex.Message,
                "Amit Installer",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    static void ExtractEmbeddedFiles(string destDir)
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (var name in EmbeddedFiles)
        {
            using (var stream = asm.GetManifestResourceStream(name))
            {
                if (stream == null)
                {
                    // Should never happen - every name in EmbeddedFiles is
                    // compiled into this exe as a resource. If the build step
                    // ever drifts out of sync with this list, fail loudly
                    // here rather than silently shipping a broken install.
                    throw new FileNotFoundException(
                        "Missing embedded resource: " + name + " - this installer build is out of date.");
                }
                string destPath = Path.Combine(destDir, name);
                using (var fileStream = new FileStream(destPath, FileMode.Create, FileAccess.Write))
                {
                    stream.CopyTo(fileStream);
                }
            }
        }
    }

    // REMOVED 2026-09-05, Ryan's direct correction: this used to compare
    // CURRENT_VERSION against the repo-wide root VERSION file, back when
    // the whole system used one shared number everywhere. That policy was
    // retired (see root CLAUDE.md's VERSIONING STANDARD - PER-FILE
    // INDEPENDENT VERSIONING) in favor of every file tracking its own
    // separate number. This check never got removed and kept comparing
    // two now-unrelated numbers, producing a confusing "update available"
    // popup (e.g. "6.17" vs "4.40") that meant nothing. Deleted rather
    // than repointed - there is no longer a single meaningful "latest
    // version" number for this installer to check itself against.
}
