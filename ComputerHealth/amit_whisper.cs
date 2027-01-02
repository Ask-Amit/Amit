// Amit Whisper mode v1.00 (2026-10-26) - hold a mouse button anywhere on the computer, speak, let go, and the words are typed
// where the cursor is. Part of the shared local Amit agent: this file is compiled and started INSIDE amit_bridge_server.ps1
// (Add-Type), so there is no extra program and no extra port. Plain ASCII on purpose (PowerShell 5.1 compiles it: C# 5 only).
//
// How it works:
//  1. A low-level mouse hook watches ONE button (default: right). A quick tap is replayed as a normal click, so menus still work.
//     Holding it for HoldMs (default 300 ms) starts dictation; the button press is swallowed so no context menu opens.
//  2. The words come from a small page (amit_whisper.html, served by the bridge at /whisper) running in its own Edge/Chrome window
//     with its own profile. It uses the browser's speech recognition, the same engine the Amit chat uses.
//  3. Words still changing show in a small box next to the cursor. Settled phrases are typed into whatever has the cursor
//     (SendInput, as text; the clipboard is never touched).
//  4. Letting go stops listening; anything left over is typed.
// Nothing about where you click or type is recorded or sent anywhere. The audio goes only to the browser's speech service,
// exactly as it already does in the Amit chat.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Windows.Automation.Text;

public static class AmitWhisper
{
    public const string Version = "3.41";   // 3.38: Change my Aurora is never a wedge on the ring. 3.37: the ring shows a ring profile (Aurora unless chosen otherwise); Change my Aurora opens the Hub; the old editor window is gone. 3.36: My Words fixes apply to dictated words, not only Voice commands. 3.35: an Ask Amit button on the Dictate window: it opens Ask Amit with the note in the message box. 3.34: a default Aurora choice (marked in the Hub): the ring opens with the pointer already on it. 3.32: dictation safety - a window that refuses or blocks typing no longer gets corrections that could backspace into the person's own text; a hung event post is cut at 8 s; skipped corrections and an unconfirmed Dictate pause are logged. 3.30: dictation code review - the listening page retries a failed post of a finished phrase, of the end of a session or of an error (in order, up to 3 times) instead of dropping it; the Helper logs when its finish step (cut) is not confirmed within 3 s; the microphone events say when the caller missed some (gap); two unused leftovers removed from the listening page. 3.29: dictation recovery no longer cycles: when the listening page hears sound but no words (music, noise) each restart now waits twice as long as the last (3.5 s, 7, 14, 28, up to 60 s) and the first words reset it, the on-screen stall messages show at most once a minute, and the fresh listening window opens at most once a minute. 3.28: from the Amit Coder code review - the Helper reads only the NEW part of a bench’s events file instead of the whole file on every request (about 20 times faster on a 4 MB file: 6 ms against 131 ms), remembers that an engine is alive for 2 seconds instead of checking on every request, and the engine can no longer look dead (and get a second copy started) while it waits for another program. 3.27: Amit Coder - benches run at the same time: each bench is its own copy of the same engine (engine 0.23) started by the Helper the first time it is used, asked with ?b=<name> (Coder routes 0.03); a background bench asks for news quickly so a few benches never use up the request threads; closing a bench ends only its engine. 3.26: Amit Coder - a question is asked inside the Coder page's own split (engine 0.22 reconnects the question tool; new answer command), Enter sends at once. 3.25: Read - pressing the speaker reads a selection that already exists (no need to click the words first, which un-selected them); with nothing selected it waits for the next click or selection as before. 3.24: the Coder engine v0.21 no longer refuses the Amit Question window (the old deny line made every question fall back to plain text); also carries the Computer Health dashboard v5.15 (a setup check at the top of the Overview: what is installed on this computer, and one button that installs what is missing). 3.23: My Computers - every clipboard job (reading, packing, placing a picture or text) runs on its own short-lived thread with a time limit, never on the engine thread, so a slow clipboard can no longer hold up the keep-alive or the mouse hand-back (the laptop mouse locked up every time a picture crossed). 3.18: the J and F button runner (amit_claude_run.ps1) reads Claude as a stream and saves the person's 5-hour and weekly readings, so those buttons update the usage ring too. 3.17: the Coder engine v0.20 also saves the session's model and permission mode, so the big (expanded) usage ring on every page shows them like the Workshop. 3.16: the Computer Health dashboard (v5.14) shows the usage ring too (it has the right-hand menu). 3.15: the usage ring (amit_usage_widget.js, bottom of every page's right rail): the bridge serves /api/usage and the Coder engine v0.19 saves the person's own 5-hour and weekly readings when Claude Code reports them (no timer). 3.14: the Coder engine v0.18: the Action Panel instruction has a worked example and a broader trigger, and a short reminder goes with every message, so Claude flags an action instead of writing steps in the reply (tested through the real engine). 3.13: the Coder engine v0.17 no longer tries to continue a session that has no saved conversation (a reload before the first message made the next message fail), and forgets such a session by itself. 3.12: the Coder engine instruction for the Action Needed panel now says it REPLACES the red ACTION NEEDED banner of CLAUDE.md, so Claude flags the action instead of writing the banner. 3.11: the Coder engine v0.16 tells Claude to end a reply with one amit-action block when the person must act in another program; the AmitCoder page shows it as the Action Needed split-screen panel. 3.10: two more Workshop bar buttons: Previous sessions and Resume last (menu ids coder-sessions, coder-resume). 3.09: Amit's Workshop buttons: Save and wrap up, Study Scripture, What apps are there? and Helper release rules are Helper bar buttons now (menu ids coder-save, coder-scripture, coder-apps, coder-release); a press goes to the Coder engine as a "press" and the Workshop page sends it the way its own button did. 3.08: Show Amit receipt pop-ups: the picture zooms, drags and rotates like Show Amit, with the figures staying on the right. 3.07: Show Amit Receipts: an already processed receipt pops up stamped, a possible duplicate asks Same receipt or Different purchase; opened from Bills, the window closes after the last pop-up. 3.06: Show Amit Receipts: a processing timer, every receipt opens as its own pop-up, Verified sends that one receipt to AmitBooks and takes it off the page; the Job / customer line is gone. 2.98: a full-screen button beside the zoom controls: maximizes Show Amit and scales the picture to fill it. 2.97: Show Amit fits the picture to the window: a new picture, and a whole-picture rotate or flip, maximize the window if the picture does not fit and then shrink the view until it does (a turned selected item changes nothing about the view). 2.96: Show Amit "Receipts" button: cuts the page into one item per receipt, reads them on this computer login's own Claude and shows a checked list. 2.95: a person's own Claude now sees the photos in an Ask Amit chat (attached or sent by Show Amit): amit_script_routes.ps1 v0.4. This file only carries the version number. 2.94: Show Amit editor: Clear (empties the window), Rotate left, Rotate right, Flip left-right, Flip upside down, and Select (drag an area, it becomes its own item); Undo shows its word; Open file, Screenshot, Mobile and Scanner moved to the top line. 2.93: Show Amit editor buttons: Open file (was Add picture), Screenshot (was Add capture, new icon), and new Mobile (newest phone photo onto this picture) and Scanner (scan a page onto this picture); icons only when the window is narrow. 2.92: AmitBooks Bill Desk reads a scanned page (one receipt or many, any direction) on the person's own Claude: routes own-bills / own-bills-state in amit_script_routes.ps1 v0.3; the same account checks as AmitFill. This file only carries the version number. 2.91: Send to form brings back the exact browser window the person pressed the icon in. 2.90: the Aurora opens under the pointer and can be picked on a monitor scaled differently from the main one (the mouse hook gives real pixels, the windows use scaled ones; now converted). 2.89: Send to form puts the person back on the page (this window steps aside). 2.88: a Show Amit capture made for a form stays open (not minimized) and says plainly when it was sent; the fill gate writes fill_log.txt. 2.87: Show Amit has a "Send to form" button (send or re-send the picture to the page that opened it). 2.86: the Show Amit window title shows the Helper version. 2.85: Show Amit hands a quick capture straight back to the page that opened it (AmitFill no longer waits for Send to Amit). This file only carries the version number. 2.84: the bar's Books button opens AmitBooks/AmitBooks.html (the NEW page took that name 2026-12-04). This file only carries the version number. 2.83: AmitFill - the Helper reads a Show Amit picture on the person's own Claude and returns values for a form's fields (routes own-fill and own-fill-state in amit_script_routes.ps1 v0.2). This file only carries the version number. 2.82: dictation uses a text box NEAR the pointer (clicks into it) and takes the focus back from the Amit window before typing (Ryan 2026-12-04); 2.81: the question window is only for build approvals now (one-click, needing the person's authority to proceed); an actual question is denied back to Claude with a note to ask it as plain chat text in Amit Coder instead (amit_coder_engine.js). This file only carries the version number. 2.80: the private sign-in window finds Edge, Chrome or Firefox through Windows' list of installed programs (the fixed paths missed Firefox on the accounting computer), opens each in its private mode, and writes which one it used to private_browser_log.txt. 2.79: the sign-in window script had two lines fused together (a PowerShell comma-precedence slip in 2.78) and failed to start; fixed and parse-tested. 2.78: Switch account opens Claude's sign-in in a PRIVATE browser window (a small program, amit_private_browser.exe, built on the computer, only opens claude.com/claude.ai/anthropic.com links) so the person always picks the account. 2.74: crossing sockets exclusive and never inherited; updater restarts a Helper older than its files. 2.75: the Claude sign-out button closes running Claude programs first so a live chat cannot sign itself back in. 2.76: one-button Switch account and Link this Claude account (the Helper tells the Hub which Claude email is signed in, only to link it). 2.77: Claude sign-out escalates by itself (closes Claude, clears its saved sign-in, re-checks), Reset Claude button, sign-in warns about a browser already signed in to another account. This file only carries the version number.   // 2.70: VIEW WINDOWS CANNOT HIDE (Ryan, 2026-12-01: "where's the monitor at? I don't see it on my computer"): the Helper's log showed View screen had started and pictures had arrived, and a test found that the windows for two screens opened at EXACTLY the same spot (one hidden under the other); they now step across the main monitor, each is lifted to the very top and given the keyboard when it opens (a window made in the background can otherwise open behind a full-screen browser), and the Helper record says what was in front and whether it worked. This file only carries the version number. 2.69: AREA WINDOWS (Ryan, 2026-12-01): every whole-screen view window has a button "New window from an area"; drag a box on the picture of the other computer's screen (same dimmed picture and cross cursor as Show Amit) and the box opens as its own live window that can be resized to any size; repeat for more boxes (up to 12); closing an area window stops that stream; the viewer repeats what it wants every 2 seconds and the watched computer streams only that; a whole-screen window can be closed without ending the others. Found and fixed in testing: pictures already on their way reopened a window the person had just closed. This file only carries the version number. 2.68: SMOOTHER VIEW SCREEN (Ryan, 2026-12-01: "worked great, but jerky"): measured first (on a 3072x1728 screen capturing took 35-45 ms and the high-quality shrink 42-52 ms, JPEG only 3 ms, and 2.67 sent the screens one after the other with a 250 ms pause and a new connection per picture, about 2 pictures a second); now the screen is captured and shrunk in one step (fast mode), each screen has its own thread with no pause, one connection stays open for the whole session, pictures travel as raw encrypted bytes (no text encoding), an unchanged screen is not sent again, pictures are at most 1280 wide, and the Helper record shows the real pictures a second and MB a second. In a test on one computer playing both sides: about 15 pictures a second in all (2 screens), 1.1 MB a second, up from about 11 before the fast mode and an estimated 2 in 2.67. This file only carries the version number. 2.67: VIEW SCREEN (Ryan, 2026-12-01): a computer that may lead can look at the other computer's screens; each monitor of the other computer opens as its own window here (double-click one for full screen, on a second monitor for a dual-monitor feel) and the mouse crossing controls it; the watched computer shows a red bar the whole time; a guest pairing works one way only; the pictures travel over the same secured connection as the clipboard pictures (TCP 48732, type SCR); the lock screen, password screen and permission prompts cannot be captured. The Hub's My Computers page has a View screen button (AmitCross.html v1.02). This file only carries the version number. 2.66: SHOW AMIT'S PICKER CANNOT HIDE BEHIND A FULL-SCREEN WINDOW (Ryan, 2026-12-01: on the accounting computer, with the Hub full screen in Edge, the picker only appeared after the Hub was minimized; the Helper record said "picker shown" at once): the picker forces itself to the very top and takes the keyboard, retries for about 2 seconds if another window keeps the front, and the Helper record says what was in front and whether it worked. This file only carries the version number. 2.65: A STILL MOUSE IS NOT A DEAD LEADER (Ryan, 2026-12-01: Show Amit was taken over on the accounting computer but never operated): the controlled computer ended control after 4 seconds without a MOVE, and its keep-alive PINGs did not count, so a pause handed the mouse back and the leader then took it back; a PING from the controlling computer now counts as proof it is alive, and the controlled computer logs when it starts being controlled. This file only carries the version number. 2.64: THE MOUSE CAN NEVER BE LOST (Ryan, 2026-12-01: the mouse and keyboard stayed on the other computer and a Helper emergency key was needed): the keyboard and mouse hooks run on a thread of their own and only capture while the other computer has answered in the last 2 seconds (so they let go by themselves even if the rest of the engine is stuck); the full-screen see-through window is gone; Ctrl+Alt+Q and Ctrl+Alt+Shift+M are never sent across and end the crossing at once; the hand-back message is repeated until it is confirmed, and every answer says whether the other side believes it is being controlled (a mismatch returns the mouse in about 2 seconds); a swallowed button press always has its release swallowed too (a lone release confused the Helper's mouse handling); the clipboard is sent BEFORE capturing starts; messages from the two threads are numbered in send order; the updater and the reload hand the mouse back before they restart the Helper; the receiving computer moves the pointer with a real mouse event (SetCursorPos made no move event, so the Aurora ring never lit the wedge under the pointer there). This file only carries the version number. 2.63: THE UPDATER CANNOT FREEZE (Ryan, 2026-12-01: "if it happens on my computer it would happen on anyone's"): every web request has a 20 second limit (it had none: a blocked address froze the update at "Looking at what is published" forever); it tries askamit.org first and ask-amit.github.io second, downloads from the address that worked and falls back per file; a frozen earlier update no longer blocks later presses (the lock names the running update; one stuck over 4 minutes is ended and replaced); and a plain message says what is wrong when neither address answers. Hub v9.25: the Update my Helper button says so after 30 seconds if the updater has not answered. This file only carries the version number. 2.62: PICTURES CROSS TOO (Ryan, 2026-12-01): a picture on the clipboard (a screenshot, a Show Amit capture) follows the mouse to the other computer as the text already did, over a second secured connection (TCP 48732, same keys, signature checked before anything is opened, 25 MB limit); a switched-on computer now ALWAYS listens and announces itself (so computers find each other before any pairing); handing the mouse back lets go only of the buttons that were really pressed (a lone release could read as a right-click); clearer words on the My Computers page. This file only carries the version number. 2.61: UPDATES NEVER WAIT FOR COMPUTER HEALTH (Ryan, 2026-12-01): the updater no longer waits while Computer Health's ordinary background recording runs; just before the swap it stops that recording cleanly through the helper (new route /api/tracking-pause, sets no "turned off" marker) and the restarted helper starts it again by itself; a Computer Health App Behavior test the person started on purpose still makes it wait. This file only carries the version number. 2.60: MOUSE AND KEYBOARD ACROSS TWO COMPUTERS (Ryan, 2026-12-01): new engine amit_cross.cs (compiled by the bridge on its own, OFF until switched on in the Hub under Communications > My Computers): the mouse, keyboard, scroll wheel and copied text follow the pointer off the edge of one screen onto the other; two computers on the same Hub login pair with no code (shared key in the table hel_crossing), a guest on another login pairs with a code the OWNER makes with a lifetime (default 8 hours; this session only, 1 hour, 24 hours or until turned off) that the owner's Helper enforces, and a guest pairing works one way only; messages are AES-256 encrypted and HMAC signed on the local network (UDP 48731); Ctrl+Alt+Q stops it; routes /api/cross/status and /api/cross/do. This file only carries the version number. 2.59: the Default Aurora cannot be changed by anyone (a changed one is kept as "My Aurora"); "Reset to default" is gone. 2.58: the mouse wheel steps through the saved Auroras while the ring is open (the name shows in the middle); the Aurora editor comes to the front. 2.57: "Change my Aurora" is on every computer and cannot be deleted, like the five Aurora buttons (AmitBar.cs). 2.56: the question window takes the keyboard once listening has started (so a number key reaches it), and listening can no longer be stopped while the window is starting. 2.55: a temporary input recorder in the question window (what clicks and keys reach it, whether it is still drawing), to find why a window ignored them. 2.54: a window with one question is headed just "Question" (it said "Question 1" every time, which looked stuck); several in one window say "1 of 3". 2.53: the Coder microphone is switched off BEFORE a question window opens (the page switches it back on after the last question), and starting to listen waits for a stop that is still finishing. 2.52: speech recognition is no longer restarted when a question window opens and it is already listening, and the log records what each question window hears and does. 2.51: the question window makes no sound, carries its own icon (the Amit ring with a question mark), saying "send" sends a typed or dictated answer, and it stays on top without taking the cursor; on an ordinary question "to to" counts as two. 2.50: in the question window a number said twice counts, an ordinary question acts on the number without waiting for the finished words, those words never carry into the next question, and the window is tall enough to need no scroll bar. 2.49: the question window no longer cycles (the microphone stays on while it listens), no dictation message or Dictate window comes up over it, its words show as they are spoken, and you are put back where you were when it closes. 2.48: every Amit Coder question and approval opens in the Amit Question window (with a sound); closing that window no longer switches off the Coder microphone; nothing read aloud is heard as an answer. 2.47: AMIT QUESTION POPUP (Ryan, 2026-11-29): a window Amit opens when it has a question or a request needing Ryan's authority; numbered rows (0-9) plus an always-present Other box (dictate the free-text answer directly into it), a mic mute toggle, a growing text box, answered by click, keyboard number, or a spoken number through the Helper's OWN already-permissioned listening (the same one Dictate uses - QuestionMicOn/Wait/Off - so the window never asks for its own microphone access). micOwner makes the popup and the Amit Coder microphone mutually exclusive (found live: both wrote into their own boxes at once from the one shared listening session) - the popup always wins while open, Coder reclaims automatically once it closes. menu id amit-question, routes /api/question/open, /api/question/mic-on, /api/question/mic-words, /api/question/mic-off, /api/question/result. Local only: not yet released. 2.46: Amit Coder permission sets: up to 10 named sets, chosen and changed per session, with the engine asking by the chosen set. 2.45: Amit Coder: the agreed permission rules for Ask me very little with undo copies; a command with no explanation is sent back to be explained; only a second program on the same chat is closed. 2.43: the Amit Coder approval card no longer calls an ordinary, well-described PowerShell/Bash call "unclear" (Coder engine 0.07). 2.42: the Amit Coder page's "newer version" banner no longer loops (its two version numbers had drifted apart); a new "how should Amit explain things to you" setting (plain words / some experience / technical) changes how much detail Amit Coder gives, separate from the permission level (Coder engine 0.06). 2.41: Amit Coder takes attachments and Show Amit captures (Coder engine 0.05). 2.40: no leftover listening box from the Coding microphone; updates wait for a running Coder job; the conversation is kept across restarts. 2.39: the Coding page microphone no longer switches off and on (the Dictate window check now leaves it alone). 2.38: the Coding page's microphone and speaker; the installer closes and restarts the bar. 2.37: Amit Coder permission levels and plain-language approval cards (amit_coder_engine.js 0.03). 2.36: the Amit Coder coding screen's buttons, light setup and Resume last (amit_coder_engine.js 0.02). 2.35: Claude Code installed the one-line way is found everywhere; the newer of the two copies is used. 2.33: a phone question saved with no screen name is no longer skipped by the person's own Claude. 2.32: a person's own Claude can SEE the photo sent from the phone, and BUILDS their custom buttons on this computer (premium, account checked each time). 2.31: THE HELPER ALWAYS KEEPS ITSELF CURRENT (the updater accepts new program files, restores missing parts, never writes personal files; the bridge runs it 90 s after it starts and every 6 hours). 2.30: THE FIVE AURORA BUTTONS are on every computer (the bar adds the Aurora profile with Dictate, Show Amit, Voice, Read and Mobile each time it loads; AmitBar.cs). 2.29: the premium check also finds the copy of Claude Code that comes INSIDE the VS Code extension (a person may have only that one). 2.28: ASK AMIT ON THE PERSON'S OWN CLAUDE (their Helper answers their chat, phone and Pad questions with their Claude, no tools, their login only); the Pad says plainly when the free questions are used up. 2.27: CONNECT MY CLAUDE on the shortcut window (opens the Hub at the connect step). 2.26: LINKED CLAUDE EMAILS - the premium check also accepts the Claude emails the person proved are theirs (About Me, Security). 2.25: J AND F SHORTCUT BUTTONS run on the person's OWN paid Claude (their Claude Code): the account is checked when chosen and before every turn, the Claude email must match the Hub login, every tool asks Allow, and a computer with no paid account gets a copy-and-paste version. 2.24: SAFE "OPEN WEBSITE" TOOL FOR SCRIPT BUTTONS (Open-AmitWebsite: https only, at most 10 a press, only the sites on the button's card or typed by the person; a script that uses it is held to an approved short list of commands and cannot read files, the clipboard or computer details). 2.23: CUSTOM SCRIPT BUTTONS (a bar button can run a PowerShell script that Amit wrote for the person, with no Claude open: a pop-up asks its questions, a practice run shows what it WILL do, then Run, with Stop and a plain result card; scripts run through the Amit toolkit with a never-list scan, a folder jail and an approval fingerprint; new bar step run_script and bridge routes /api/script/*). 2.22: THE RING CAN FOLLOW A WHOLE BAR PROFILE (a set line "profile<TAB>Name": the ring shows that profile's buttons, up to 10, and changes with it; the Aurora editor lists "Whole profile" choices). 2.21: THE RING USES EACH BUTTON'S OWN ICON (emoji or an imported picture), ICONS ONLY WITH 7 OR MORE WEDGES, NAME ON HOVER; imported icons are saved by the bridge (/api/icons/save) and drawn by the bar and the ring. 2.20: THE FIVE ORIGINAL AURORA CHOICES CAN BE RUN BY BAR BUTTONS (Ryan, 2026-11-22): menu ids ring-dictate, ring-showamit, ring-voice, ring-talk, ring-mobile. 2.19: AURORA EDITOR (Ryan, 2026-11-22): a window (menu id aurora-editor) where the person picks what sits on the ring, the order, a letter or drawing for each wedge, several sets and which one is on the ring; the Default set is now a normal editable set in ring_sets.txt with Reset to default; changes save at once. 2.18: AURORA SETS (Ryan, 2026-11-22), stage 1: the ring reads the person's active set from ring_sets.txt (built-ins, bar buttons, listed menus, up to 10, own letter or picture on each wedge); no file = the five built-ins as before. 2.17: VOICE RUNS AT ONCE ON AN EXACT MATCH (Ryan, 2026-11-21): words that already match one command exactly run after 0.15 s instead of the 0.5 s pause. 2.16: 2.16: VOICE IS FASTER AND QUIETER (Ryan, 2026-11-21): while Voice listens only the small blinking microphone shows (no help text), a 0.5 s pause after words runs the command, and "Activating <name>" shows for 0.5 s. 2.15: 2.12: DICTATION STARTS ON A FRESH LISTENING PAGE EVERY TIME (Ryan, 2026-11-20), CHECKS THE INTERNET FIRST ("Internet error" on screen if there is none), AND SAYS SO ON SCREEN WITHIN 2 SECONDS WHEN SOUND IS HEARD BUT NO WORDS COME BACK (a second stall in a row reconnects on another fresh page). 2.11: THE PICTURE BUTTON ONLY OPENS SHOW AMIT, AND THE PICTURE GOES BACK TO THE CHAT IT CAME FROM (Ryan, 2026-11-18): /api/menu/open?id=show-amit&origin=<tag> opens the Show Amit editor EMPTY (no screen drag): Capture takes the screen, Open... chooses a file; the tag follows the shot through Capture, Open and Recapture, and Show Amit's send offers the picture at /api/showamit/pending with that "origin", does NOT open the Amit Live window, and only the page that sent the tag takes it (a shot with no tag works as before). 2.10: FOUR CAUSES FIXED (Ryan, 2026-11-18: the mouse moved but would not click, the Aurora would not open, and Amit Mouse kept turning itself on while he set up the keyboard): (1) the release of the Voice/ring button was swallowed when Voice was started from the keyboard, although its press had gone through, so Windows was left holding the right button down; (2) Amit Mouse could take the Aurora's own button (the right button) on any mouse that was not marked primary, which held it back and stopped the hold that opens the Aurora; it can no longer take that button on any mouse; (3) when the mouse or keyboard sets were switched on or off from the keyboard the Helper did not save it, so a restart brought back an old value, now it saves it at once; (4) the Amit keys (Pause for Voice and the others) did nothing wrong but fired while the Amit Keyboard setup page was open and started Voice over the setup, now they are ignored while it is being edited. The log of the run before is also kept (whisper.prev.log). 2.09: SHOW AMIT CAN BE OPENED BY A BUTTON (Ryan, 2026-11-18): the Helper's menu list has a "show-amit" entry (opens the same Show Amit capture as the ring choice, through /api/menu/open?id=show-amit), so the picture button in the Ask Amit chat box opens Show Amit; nothing else changed. 2.08: EACH PHONE IS TRACKED BY ITS OWN NAME AND ID, AND THE OLD QR PAIRING IS GONE (Ryan, 2026-11-18): Amit Mobile sends the phone's own id and name with the home hop, so two phones (a personal one and a push-button one) never overwrite each other; the device list keeps the phone id and when it was last seen; the /pair page is now only the list of phones (name, added, last seen, revoke) and the pad switch; /pair/add, the QR pairing page code, AddDev, PairPage and LanIp are removed. 2.07: THE HOME HOP (Ryan, 2026-11-17): a phone signed in to the same Amit account, at home, opens the Amit Pad from Amit Mobile with a one-time ticket (/hop), no QR code; the bridge status also tells the Hub this computer's name so the Hub can report the home network. 2.06: THE AMIT PAD KEEPS ITS CONNECTION OPEN between a phone's messages (HTTP keep-alive, no Nagle delay, 20 s idle, at most 40 connections), because by its .local name the mouse was jerky when every message opened a new connection (Ryan, 2026-11-17). 2.05: THE PAD'S PAIRING QR AND HOME-SCREEN LINK USE THE COMPUTER'S NAME (Ryan, 2026-11-17: the router's number changes every day, the name does not); the number stays as the backup link. 2.04: THE NEW HOME ADDRESS (Ryan, 2026-11-17): the Helper, the bridge and the updater trust askamit.org (and www.askamit.org) as well as ask-amit.github.io, so the site can move to its own domain without stranding any computer; nothing is fetched from the new address yet. 2.03: PRINT WORKS WITH MORE THAN ONE SCREEN (Ryan, 2026-11-17): the print preview (AmitBar.exe --print) found that a switched-off second display was still active in Windows and its "Select area" cover, one window over both screens of different scaling, came up magnified and shifted. Now the choice window lists this window, select an area (on any screen), each screen (numbered, with its size and where it sits) and all screens together; Select area uses one cover per screen; the print process is per-monitor DPI aware; the preview opens on the main screen and fits it; the Helper bar Print button starts the same process. One screen looks and works as before. Only the bar program changed (this file carries the version number). 2.02: PRINT IN SHOW AMIT (Ryan, 2026-11-17): a Print button in the editor header (also File > Print and Ctrl+P) starts the Amit print preview that already exists in the Helper bar program (AmitBar.exe --print: this window, select an area or the whole screen); nothing prints until Print is pressed in the preview; the bar program is unchanged. The Print button (with a printer picture) sits on the tools row next to Undo and is also in the File menu. The header shows the real Amit icon (amit_icon.ico) instead of a drawn letter. 2.01: SHOW AMIT KEEPS PULLING IN OLD PICTURES (Ryan, 2026-11-16): an "Add picture" button (and File > Add a picture from a file) adds any picture file as a new item, opening in the Show Amit folder; File > Open a saved shot or picture opens a .amitshot or ANY picture file in a new window (a picture Show Amit saved opens with its layers); pictures dragged from File Explorer onto the editor are added as items (a .amitshot opens in its own window); the zoom buttons moved to the bottom left of the picture. 2.00: SHOW AMIT NEW LOOK (Ryan, 2026-11-16): the editor has a slim header (this shot's name, the other open shots as tabs, Retake, a File menu), an "Add to your picture" row of small tools, colors, line width, undo and Add capture, an "On this picture" list where every mark is its own item (eye to hide it, bring forward, send back, rename, remove), a "Send to an app" panel (apps not built yet show as coming soon) and an Ask Amit bar under the picture; soft rounded buttons everywhere. The drawing engine, the save and open code, the .amitshot format and the send-to-Amit path are unchanged. 1.99: THE PAD HAS ITS OWN SWITCH (Ryan, 2026-11-16): the Amit Pad no longer follows the mouse sets master (Ctrl+Alt+Shift+M); it is ON unless switched off on its pairing page (http://localhost:8722/pair, remembered in pad_enabled.txt), and a phone told "off" is told where to switch it on. New route /pair/switch; amit_pad.html and amit_pad_pair.html changed. 1.98: THE MENUS GROUP FOR MOUSE ACTIONS (Ryan, 2026-11-15): a mouse set action "Run a Helper button" on the built-in group "Menus" opens any menu in the Helper own list by name (Amit Helper bar, Amit menu, Dictate window, Amit Preview window), no bar button needed; only MsRunHelper changes. 1.97: APP CRASH CAPTURE (Ryan, 2026-11-15): Computer Health now notes when ANY program crashes or hangs and keeps an evidence package (amit_appcrash.ps1, run every 5 minutes by a small Windows task the bridge sets up, v1.16; this file only carries the version number). 1.96: THE PAD ASKS AMIT (Ryan, 2026-11-15): a question typed or dictated on the pad goes to Amit the way the Amit Mobile chat does (a row in amit_mobile_captures under this computer's owner; the Mobile watcher answers) and the pad page shows and speaks the reply; new pad routes /ask and /askreply. 1.95: THE PAD OPENS THE BAR AND THE AMIT MENU (Ryan, 2026-11-15): two pad buttons call the Helper's own menu list (amit-bar, amit-menu); nothing else can be opened from the pad. 1.94: AMIT PAD (Ryan and Robin, 2026-11-15): a paired phone on the home network is a pad for this computer: a small listener on port 8722 (home addresses only, every request needs the device key made at /pair on this computer) serves amit_pad.html and takes touchpad, Direct, left and right click, scroll, zoom and photo messages; photos open in Show Amit; Ctrl+Alt+Shift+M switches the pad off too. New files amit_pad.html and amit_pad_pair.html. 1.93: DICTATION NEVER FIGHTS ITSELF (Ryan, 2026-11-15): the listening page (amit_whisper.html) had two separate things that each restarted the speech recognizer (its "ended" handler and the 4.5 s no-words watchdog); when one hiccup tripped both in the same moment, two recognizers existed, aborted each other and restarted each other about once a second, so nothing was typed until the idle stop closed the page. Now there is ONE restart function (the recognizer is always closed first, other restart requests are ignored while one is happening and for 1 s after, waits grow 0.5/1/2/4 s only if restarts keep failing at once); also the network-retry counter resets when words arrive. Also carries the words-only rename "Amit Live" -> "Amit Helper" in the Helper's own messages, the bridge and the Computer Health dashboard. This file only carries the version number and the words. 1.92: CRASH NOTICE (Ryan, 2026-11-14): the helper notes every Windows crash (amit_crash_check.ps1 v1.01, Watch mode or not) and the Hub asks for it at sign-in through the new bridge route /api/crash-notice (bridge v1.15); this file only carries the version number. 1.91: WATCH MODE (Ryan, 2026-11-14): a switch for when the computer is having crashes; while on there is no idle stop, the recorder keeps a permanent daily trace, and after an unclean shutdown the trace and Windows events are packaged at sign-in for the database (bridge v1.14, resource_watcher.ps1 v1.02, new amit_crash_check.ps1; this file only carries the version number). 1.88: AMIT KEYBOARD (Ryan and Robin, 2026-11-09): the same idea as Amit Mouse, with keys. Windows raw input names the keyboard behind every key; each keyboard has numbered sets; a key, a pair of keys held together, or a key held with Ctrl/Shift/Alt/Windows can send other keys, run a bar button, switch set (or send keys then switch), or do nothing, on a press, a double press or a hold; hold Space then press 1 to 9 switches to that set. Safety: Ctrl, Alt, Shift, Windows and Esc alone never change; Ctrl+Alt+Shift+M switches every mouse AND keyboard set off and puts every keyboard back on Set 1; the main keyboard keeps its typing keys in Set 1; sets pause while the Amit Keyboard page is open. What is typed is never logged; which key on which keyboard is only reported to the page while it is learning. New routes /api/keyboard/sync and /api/keyboard/status; the Amit menu Keyboard tab lists the sets of the keyboard last used. 1.87: THE MOUSE TAB HAS REAL CONTROLS (Ryan, 2026-11-08, design A in the preview): "Mouse sets" is a visible ON/OFF switch (choosing it flips it and the menu stays open so the change shows) and the Hub row is a visible "Open >" button; before they were plain text. 1.86: THE MOUSE TAB OF THE AMIT MENU (Ryan, 2026-11-08): the Mouse tab recognizes WHICH MOUSE opened the menu (Windows raw input names it with every press; a press older than 2.5 s is not trusted and the tab asks "which mouse?") and lists that mouse's sets with the one in use marked; the wheel scrolls, a click or the middle button chooses and that mouse switches to the set; also Sets ON/OFF and Open Amit Mouse in the Hub; a mouse the Helper does not know shows one clear line. 1.85: THE WHEEL OPENS THE MENU WHILE VOICE IS LISTENING (Ryan, 2026-11-08): turn the wheel with Voice on and the menu opens so a command can be chosen as well as spoken; if the wheel is never turned Voice works as before; with nothing listening the middle click opens the menu (1.74). 1.84: THE MOUSE IS INDEPENDENT OF DICTATION (Ryan, 2026-11-08): the middle button opens the Amit menu, and the menu opens, while dictation (not Voice) is listening, finishing or stopping; dictation keeps listening underneath. Double right-click still waits for nothing to be dictating (right press stops latched dictation, by design). 1.83: 1.77: AN OPEN DICTATE WINDOW MOVES ITS WORDS INTO THE NEXT TEXT BOX (opened by itself because the person left the text box while speaking, or opened from the ring): when the focus has been in a text box of another program for about a second, the window stops listening, everything in its message is typed into that box, the window closes and typing dictation starts there; Place (pick the exact spot) still works and switches the automatic move off for that window. 1.76: DICTATION FOLLOWS THE FOCUS (Ryan 2026-11-08): while words are typed into a text box the helper watches where the keyboard focus is; focus moves to another text box (any program) = typing carries on there; focus clearly NOT in a text box = the words are held, and if they keep coming for a second the typing dictation ends and the Dictate window opens with those words already in it; "cannot tell" never counts as no text box. FIX: after Enter or a change of box the phrase typed so far is never rewritten (the self-correcting typing used to retype half of an earlier phrase into the emptied box). 1.75: BAR ICONS ARE CENTERED - the icon in each bar button is drawn once to a scratch picture, where the visible pixels really are is measured, and THAT is centered (before, the glyph box was centered and the font padding pushed icons off-center). 1.74: MIDDLE CLICK OPENS THE MENU, VOICE STAYS OFF - a single middle click opens the Amit menu at the pointer and nothing listens; the Voice tab lists Voice first (choosing it turns listening on), Dictate second, then everything else; Esc or a click away closes it; the wheel only moves inside an open menu and no longer opens it. 1.73: SHOW AMIT SAVES EVERY CAPTURE AT ONCE - a fresh capture is saved to Pictures\Show Amit the moment it is taken (as well as going on the clipboard), so "look" always finds it without pressing Save. 1.68: VOICE LIVES INSIDE THE MENU - once the wheel has opened the menu, closing the menu in any way (a click away, Esc, choosing something) turns Voice off too; nothing runs and no box shows. A single click with no wheel works as before. 1.67: LEFT BUTTON CAN NEVER BE LOCKED BY THE MENU - a left click is only taken when the pointer is really over the menu's own window; anywhere else the menu closes and the click goes through, whatever state the Helper is in. 1.66: THE MENU HAS THREE TABS - Voice (everything Voice understands, as before), Mouse and Keyboard. The mouse picks the tab by a click; the wheel scrolls inside the tab; speaking still works on every tab. Mouse shows a note until the Mouse screen creates sets; Keyboard is greyed until the keyboard app. 1.65: PREVIEWS CAN BE TRIED WITH THE REAL MOUSE - over an Amit preview window (title starts "Amit " and ends " Preview") the Voice button is left alone, so the middle button reaches the preview page instead of starting Voice. 1.64: VOICE MENU SAFETY - Esc closes the Voice menu (Voice keeps listening); the menu can never keep eating clicks after Voice has ended (it is cleared on the next click, and never appears if Voice ended while it was being built); the release of a click the menu took is only swallowed if it comes straight after (1.5 s), never left waiting. Fixes the left mouse button going dead after using the menu. 1.63: THE VOICE MENU - while Voice is listening (started by the middle click, Aurora, a key or by saying it), turning the wheel opens a menu of everything Voice understands: the built-in commands, your Helper bar buttons and your own commands. The wheel moves, a middle click or a left click chooses, a click elsewhere closes it, and speaking still works at the same time. If the wheel is never turned, Voice works as before. 1.62: VOICE ON RELEASE - the Voice button (middle by default) now acts when it is let go, and only if it was a click (shorter than 500 ms); a longer hold does nothing yet and is reserved for the mouse set picker. Before, Voice started the instant the button went down, so a hold could not be told from a click. 1.61: THE PHONE CAPTION COMES ALONG - a note typed on the phone with the photo is put in the note box when the photo opens (new "note" in the /api/mobile/pull answer). 1.60: PHONE NOTE NOT LOST - Ask Amit on a phone photo first lets the last dictated words in, then sends the note; Amit answers a question note right away. 1.59: HARDWARE SENSORS ON REQUEST - the 72 MB sensor reader is no longer in the installer; the Hardware tab adds it (/api/sensors/install, size and SHA-256 checked); dashboard 5.11. 1.58: ASK AMIT ABOUT A PHONE PHOTO - the editor button starts a new numbered Mobile chat in the Amit Live window with the photo and the note, and Amit greets out loud. 1.57: MOBILE RING SLICE - a phone photo (Amit Mobile > Send to computer) is fetched by the helper, saved in PicturesShow Amit, opened in the Show Amit editor on the clipboard with a note box and dictation on; the note goes back to the photo row. 1.56: DICTATE WINDOW (page amit_dictate.html, served at /dictate): choosing Dictate on the ring (or saying it, or a bar button) while NOT in a text box opens one window in the top right of the screen (in a text box it still types there as before, one plain press of the trigger button stops it), always in front, that hears the person (its own speech recognition, in its own Edge profile dictate_profile), shows the words in a Subject and a Message that can be split into numbered sections, remembers each dictation on this computer (Recent, Settings, Help), and nothing is typed anywhere until the person presses Place and left-clicks a text box (new routes /api/dictate/place and /api/dictate/cancel; the click is checked with the same text-box test as before and the message is typed there, a new line being Shift+Enter so a chat box does not send). The window hears through the original listening page (its words are handed to the window instead of typed); hold-to-talk is unchanged. 1.55: VOICE RUNS ANY BAR BUTTON BY ITS TITLE: no shortcut per button; the title list comes from the bar (bar_buttons.txt) when someone speaks. 1.54: SHOW AMIT QUICK SNAP: a fresh capture from the ring goes straight onto the clipboard and the editor waits minimized in the taskbar without taking focus; opened from the taskbar it is the normal editor; left alone for 60 seconds it closes itself (nothing saved, clipboard untouched). 1.53: DOUBLE-RIGHT-CLICK brings up the Amit Helper bar: two short right taps close together at the same spot (while nothing else is going on with the button) show the bar (an event it listens on) or start AmitBar.exe from this folder; the first tap is replayed as a normal click as always, a menu it opened is closed with Esc, and the second press and its release are swallowed. The ring (hold) and dictation are untouched. 1.52: a preview opened as a plain browser TAB (file double-clicked, a link) also splits the screen: the whole browser window goes on the right, the window the person was in on the left, both put back when they leave that tab; only a tab titled "Amit ... Preview" counts. 1.51: the window that goes on the LEFT of a preview is the WINDOW THE PERSON WAS IN (the Hub in a browser, VS Code, anything), taken from a short history of the windows they used; VS Code is only the fallback; the same window is put back when the preview closes. 1.50: PREVIEW SPLIT: whenever a window whose title ends with " Preview" appears (however it was opened: the opener script, the "preview" voice command, a button in a page), the person's VS Code goes on the LEFT half of its screen and the preview on the RIGHT half, and the focus goes back to VS Code; when the last preview has been closed for 4 seconds VS Code is put back the way it was (unless the person moved it). 1.49: the voice command "preview" opens the Amit Preview window. 1.48: an image layer is a WINDOW onto its image: the corner handles change the window to any shape (the image inside keeps its size and place, only what shows changes); the wheel over the window zooms the image inside, like the main picture (the size % box does the same); Ctrl + drag moves the image inside the window; dragging the body moves the window. Saved in the same .amitshot format. 1.47: a placed image layer has four corner handles (drag one to make it larger or smaller, the opposite corner stays), shows move/resize cursors, drags to move, and the mouse wheel over it resizes it (the wheel anywhere else zooms the whole picture). 1.46: Capture now places the new image layer at once (no click needed) and logs the placing. 1.45: a Capture button (camera) in the Show Amit editor: the editor steps aside, a bar waits while the person shows the screen they want ("Capture now"), they drag an area, click where it goes, and it becomes a new image layer (Capture 1, 2...) that can be switched on/off, resized with the size % box and dragged to move. 1.44: the Show Amit editor has a Clear & Recapture button: it drops the picture (asking first if there are unsaved changes) and lets the person choose a new area of the screen. 1.43: each part of Amit has its own icon: the same dark circle and gold ring, only the gold symbol changes (Whisper = microphone, Read = speaker, Show Amit = camera; Ask Amit keeps the aleph). The dictation "Amit is listening" box, the Whisper window, the Read window and the Show Amit editor each show their own, in the taskbar and the title bar. The Read windows are now named "Amit Read". The dictation box says "Amit is listening" until words come through, then "Amit is dictating", and the words always show beside the icon. The icons are bigger and bolder, with real 48/32/24/16 px images (256 first) so the taskbar is not blurry. Icons live in Templates; a missing icon falls back to the Amit one. 1.42: while Read is paused for dictation, the gold highlight over the screen is hidden (it cluttered the screen the person is dictating into) and comes back, in the same place, when the reading resumes. 1.41: FIX (dictation after Read paused it): (1) the speaking/voice windows of Read are now recognised as the helper's own windows, so dictation never "types" into the hidden Edge page and gives the focus back to the window the person was using (first failure: words heard, typed nowhere); (2) the "Read is speaking" mute can no longer be left on by a late message: it is set only when Read STARTS speaking while dictation is already listening, and cleared when Read pauses, ends or stops or the listening ends (second failure: a late heartbeat after "paused" made dictation throw the words away). 1.40: (1) a live voice change carries on from the word being spoken instead of starting the sentence over (amit_talk.html v1.04); (2) when dictation or Voice starts while Read is speaking, Read pauses by itself (the speaker shows the pause bars) and carries on where it was when the listening ends; a press of the speaker by the person cancels the automatic resume. 1.39: FIX: dictation could stay blocked after Read (the "Read is speaking" signal depended on a "finished" message that can get lost after live voice changes). Now the speaking page sends a heartbeat every 1.5 s while sound really plays, dictation is only quieted for 4 seconds after the last one, and a watchdog returns the speaker to waiting if the sound stops without a "finished"; the page also waits a moment between cancelling a sentence and saying it again with new settings (Edge sometimes dropped it). 1.38: while Read is speaking, dictation and Voice ignore what the microphone hears (it is Amit's own voice, which used to be typed into the person's text box) and dictation's "Amit is listening" box is taken off the screen; they work normally again when Read is not speaking, including while it is paused. 1.37: the voice window is INTERACTIVE (moving a slider or choosing another voice while Amit is reading changes the sound within about a third of a second; the current sentence is said again with the new settings; amit_talk.html v1.02); the hidden Edge speaking window is slimmed (extra switches) and now closes 30 seconds after the last reading instead of 3 minutes, never while the voice window is open. 1.36: a DOUBLE CLICK on the reading speaker opens a small voice window beside it (voice, speed, pause between sentences, pitch, volume, Test, Save); Save keeps the new voice on this computer at once and hands it to the person's login (their saved voice, their default) the next time an Amit page loads, without the old copy from the database overwriting it (new bridge routes /api/talk/voice-save and /api/talk/voice-ack). A single click is acted on after a very short wait (the double-click time, at most 400 ms) so a double click is no longer two presses. The note "Your saved voice is not on this computer" no longer pops up on the screen (it is only logged). 1.35: the ring choice is now called READ (it reads aloud what the person points at) and works ONE SHOT: press the speaker, and the very next click or selection is what is read, then it goes back to waiting so the person can use the computer freely; to read somewhere else, press it again. A click reads from the clicked word to the end of its paragraph; a highlight reads exactly the highlight (one word if one word, the whole page after Select All). Pressing while reading pauses it and the next click or selection is read instead (pressing again with none resumes). A soft gold highlight shows the words being read (where Windows accessibility gives their place). When the words cannot be read, Amit says so out loud in the person's voice ("Sorry, I'm not able to read this") and on screen, never silently; a plain click on a button or menu only shows a note. 1.33: TALK, a fourth choice in the Amit Live ring: a small see-through speaker stays on top of everything; the person selects words (or clicks where to start) in any program and presses it, and Amit reads aloud from there in the person's own saved Amit voice (copied here from their login; with none, Talk asks them to open Amit and sign in). Press again to pause or resume; Esc or a right click on the speaker removes it. The speaking is done by a hidden Edge window (page /talk, new bridge routes /api/talk/*) because the natural voices exist only in Edge. 1.32: a SHOW AMIT button in the Show Amit editor: saves the shot, hands it to the Amit Live window, which posts it into the person's own Ask Amit chat for today (under their own sign-in; the helper holds no login) and asks Amit to look at it (new bridge routes /api/showamit/pending and /api/showamit/pending.png, offered for 5 minutes, only to the Amit site). 1.31: the Amit Live window closes itself after 60 seconds without the focus (never while music plays; the no-internet page too). ONE Amit Live window only: choosing Ask Amit when its window is already open brings that window to the front instead of opening another (and a second press while the first is still opening starts nothing). 1.30: the Amit Live window opens a quarter of the screen wide and half as tall (never under 480 x 520); its title is "Ask Amit" and it shows the Amit icon in the taskbar; the offline page has the same header. 1.29: no internet: the Amit Live window opens a page served by the helper (it says plainly that Amit could not connect, offers Windows network settings and Try again, rechecks every 15 s, and keeps My Computer and Computer Health working). 1.28: hold the trigger button until the ring opens and let go WITHOUT moving (the pointer is over the Amit icon in the middle) = Ask Amit opens at once, like letting go over any wedge; the ring no longer stays open after a release in the middle. 1.27: the Amit Live window is brought IN FRONT when it opens (it came up behind VS Code): waits for the window, makes it topmost for a moment, gives it the focus. 1.26: the Amit icon in the middle of the Amit Live ring IS the Ask Amit button (no extra wedge): a click on it opens the Amit Live window (tabs Ask Amit, My Computer, My Words, Computer Health) in a small window of its own, under the person's own browser login; a gold halo shows when the pointer is on it. 1.25 (superseded: a fourth wedge was tried and removed). 1.24.2: Amit Live ring: pressing ANY mouse button off the ring closes it (the press is not passed on), and the small grey "Click a choice / Esc closes" line under the ring is gone. 1.24.1: Amit Live ring: hold, slide to a choice, let go to choose (left click still works). 1.24: one plain press of the MIDDLE mouse button (or any button the person picks for the mouse row "voice") starts Voice, like Pause/Break; the press is not passed on while Amit Live is on, so the middle button no longer opens links in a new tab. 1.23: VOICE - a new choice in Amit Live (and the Pause/Break key, or any key the person sets): say what to do instead of typing. Exact match runs it; unclear = a numbered list and the spoken number; commands that ask first wait for yes/no. MY WORDS sync: the person's list (mishearing fixes, shortcuts, voice/key/mouse commands) is kept in the database and mirrored here in my_words.txt, sent down by the Hub (/api/words/sync) and collected back (/api/words/ack). 1.22.1: Save View also saves the whole shot with its layers (picture + .amitshot). 1.22: the format bar shows only while a mark is selected (floats over the picture); with any drawing tool on, a click selects a mark and a drag draws. 1.21: a format bar under the top bar: the selected words get font, size, bold, italic, underline and color; drawings get color and line width; images get a size. 1.20: with the Text tool on, a click on existing words selects them instead of opening a new box. 1.19: marks can be selected after the fact (click), deleted (Delete, Ctrl+Z brings it back) and edited or added to (double-click). 1.18: LAYERS in the Show Amit editor (text, drawing and image layers, each with a name, an on/off tick, who made it and when), saved with the shot in a .amitshot file; Open... brings a shot back with its layers. 1.17: Live Shots lists only the Show Amit windows open right now (saved shots are reached with Open folder). 1.16: the Show Amit windows show Amit's icon in the taskbar instead of the PowerShell icon; the Pictures button/panel is now called Live Shots and closes after one is chosen. 1.15: Show Amit editor has a Pictures button: a panel on the right lists the Show Amit windows open right now (click to bring one to the front) and every picture saved in the Show Amit folder (thumbnails, newest first; click one to open it in the editor). 1.14: Show Amit editor has zoom buttons (-, percent, +, 100%) in its top bar, the same zoom as the wheel. 1.13: Show Amit editor has a Save View button: saves exactly what is on screen now (zoomed part) as its own picture. 1.12: Show Amit editor enlarges the picture smoothly (bicubic) instead of blocky pixels, until 8x. 1.11: in the Show Amit editor the mouse wheel zooms around the pointer and holding the left button and dragging moves the picture (Ctrl+0 resets). 1.10: the Show Amit editor opens in front of the program the person was in (it opened behind VS Code). 1.09: Show Amit picks the area with one window per screen (one window over two different screens did not take the mouse everywhere), and logs what the picker does. 1.08: closing the Show Amit window saves the picture (if not already saved) and puts it on the clipboard. 1.07: the Snapshot choice is renamed Show Amit and built: drag a screen area, an editor opens (title, text, Save, Save As, Open folder).1.06: Amit Live look made flat (no gradients or glow), the choice under the pointer fills solid gold. 1.05: AMIT LIVE - holding the button opens a ring of choices around the pointer; Dictate is one of them. 1.04: while latched, ONE plain press of the button stops dictation (no hold needed)

    // v1.03 (2026-10-29, Ryan): LATCH MODE. Hold the button to start; let go and dictation keeps going, so long dictations do not need the
    // button held. Hold the button again (same hold time) to stop; a quick tap during dictation is still a normal click. Dictation also
    // stops by itself after SilenceStopSeconds with no speech, and after LatchCapSeconds in all. Every finished phrase is also kept in
    // whisper_last_dictation.txt. If nothing could be typed (no text box), the words are held, the person is told to click where they
    // should go (Esc cancels), and the next left click on a text box types them there.
    static volatile bool latchMode = true;
    static volatile bool latched = false;
    const int ST_STOPPEND = 5;
    const int SilenceStopSeconds = 120;
    const int LatchCapSeconds = 900;
    const int PlaceWaitSeconds = 180;
    static DateTime lastSpeech = DateTime.UtcNow;
    static System.Threading.Timer silenceTimer, placeTimer;
    static readonly object holdLock = new object();
    static StringBuilder holdBuf = new StringBuilder();
    static volatile bool placing = false;
    static string placeText = "";
    static DateTime placeStart = DateTime.UtcNow;
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);

    // v1.05 (2026-10-29, Ryan): AMIT LIVE. Holding the trigger button (the one chosen in the settings) no longer starts dictation straight away.
    // It opens Amit Live: a ring of choices around the pointer. Let go of the button and the ring stays open. Click a choice and the ring
    // goes away and that choice runs ("Dictate" starts exactly the dictation that was here before, already latched: one plain press of the
    // trigger button stops it). Esc closes the ring without choosing, and so does pressing any mouse button while the pointer is off the ring (v1.24.2). Moving off and back without pressing changes nothing. Plus a 90 second safety.
    // While it is open every click is held back from the program underneath, and the Esc key is held back from it too, so closing the ring
    // never interrupts whatever you were working in. "live=0" in whisper_settings.txt turns this off and gives the old hold-to-dictate back.
    const int ST_MENU = 6;
    static volatile bool liveMenu = true;
    static volatile int liveHover = -1;      // which choice the pointer is over (-1 = none)
    static int menuCx, menuCy;               // where the middle of the ring is (moved in from a screen edge if need be)
    static int menuOpenX, menuOpenY;         // where the pointer was when it opened (the text box under it is where words go)
    static volatile bool liveOpen = false, menuReady = false;
    static volatile bool escSwallowUp = false;
    static IntPtr kbdHandle = IntPtr.Zero;
    static System.Threading.Timer menuEscTimer, menuFailTimer, kbdOffTimer;

    // ---------- settings (saved in %LOCALAPPDATA%\AmitComputerHealth\whisper_settings.txt) ----------
    static volatile bool enabled = true;
    static bool voicePend = false;           // v1.62: the Voice button is down and waiting to be let go (click) or held (reserved)
    static int voiceDownTick = 0;
    static int voiceHoldMs = 500;            // v1.62: held at least this long = a hold, not a click
    static string voiceButton = "middle";    // the button whose single press starts Voice: right | middle | x1 | x2 | "" (none); never the same as the ring button
    static string button = "right";          // right | middle | x1 (back) | x2 (forward)
    static int holdMs = 300;
    static volatile bool micOk = false;      // the page has been allowed to use the microphone at least once
    static volatile bool setupShown = false; // the one-time "press Allow" window has been shown
    static string keepReady = "10";            // how long the listening window stays ready: "press" (only start it when the button is pressed), "5", "10", "30" minutes unused, or "never"
    static volatile bool textOnly = true;    // only type when the thing that has the keyboard focus is a text box (recommended); stops words and Enter going to a web page, a button, a menu
    static volatile bool targetChecked = false;
    static string abortMsg = "";             // why nothing was typed (shown when the person lets go, instead of "nothing heard")
    static volatile bool sendEnter = false;  // press Enter when the button is let go (only if something was typed); off unless the person turns it on
    static string settingsPath, logPath, profileDir, iconPath, iconWhisperPath, iconReadPath, iconShowPath;
    static int bridgePort = 8710;

    // ---------- state ----------
    const int ST_IDLE = 0, ST_PENDING = 1, ST_LISTEN = 2, ST_PASS = 3, ST_FINISH = 4;
    static readonly object sync = new object();
    static int state = ST_IDLE;
    static int downX, downY;
    static long token = 0;                    // identifies one press (hold timer + dictation)
    // Every timer is kept in a field: .NET may throw away a Timer nobody refers to before it ever fires.
    static System.Threading.Timer holdTimer, capTimer, idleTimer, setupTimer, testTimer, readyTimer;
    static volatile bool startSent = false;
    static volatile bool typedAny = false;
    static volatile bool audioStarted = false;   // the page reported that it is really listening (only then is speaking useful)
    // Live typing: words of the phrase being spoken are typed as they settle. The last HoldBackWords words of a still-changing
    // phrase are held back because those are the ones the engine revises; segTyped counts the words of the current phrase already typed.
    static int segTyped = 0;
    const int HoldBackWords = 1;
    static readonly object typeLock = new object();
    // Self-correcting mode (ordinary text boxes only): every word is typed at once, and when the engine revises the end of the phrase the
    // difference is backspaced and retyped; when a phrase finishes, the engine's finished version (capitals, punctuation) replaces it.
    // Not used in a web address bar (it completes text by itself as you type, which makes counting backspaces unreliable) or when the field is unknown.
    static volatile bool correctionOk = false;
    static readonly ManualResetEvent modeReady = new ManualResetEvent(false);   // set once the field under the pointer has been looked at
    static string curTyped = "";             // what has been typed for the phrase in progress (self-correcting mode)
    static bool phraseStarted = false;
    const int MaxLiveBackspace = 14;         // while a phrase is still going, never rewrite more than this many characters
    const int MaxFinalRewrite = 260;         // when a phrase finishes, rewrite at most this many
    static IntPtr lastUserWnd = IntPtr.Zero;   // the last window the person was using that is not the Amit window: where words go if the Amit window has the focus
    static System.Threading.Timer fgTrack;
    static IntPtr fgAtStart = IntPtr.Zero;   // the window that had focus when listening began; if it changes, typing stops
    static volatile bool typingAborted = false;
    static string lastTargetName = "";
    static string lastInterim = "";
    static readonly ManualResetEvent endedEvt = new ManualResetEvent(false);
    static volatile bool learning = false;
    static int swallowUpMsg = 0;
    static volatile bool hookOk = false;
    static int lastHookTick = 0;                 // Environment.TickCount the last time Windows called our hook
    static DateTime lastHookRestart = DateTime.MinValue;
    static System.Threading.Timer hookWatch;
    static int prevTick = 0, prevX = 0, prevY = 0;
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);

    // Mixed-scaling screens (Ryan, 2026-12-04: a 4K monitor at 125% above a 100% main monitor): this program is not DPI-aware, so Windows shows its windows and
    // Screen.* in SCALED pixels but gives the mouse hook REAL pixels. The Aurora then opened away from the pointer (it was pushed back "inside" a screen the hook
    // point was outside of) and its wedges could not be picked, because the click and the ring were in two different coordinate systems. DpiRefresh learns each
    // monitor's real and scaled rectangle; HookToScaled turns a hook point into the same scaled pixels everything else here uses. On a PC where nothing is scaled
    // differently it does nothing at all.
    delegate bool DpiMonEnum(IntPtr m, IntPtr dc, ref RECT r, IntPtr d);
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, DpiMonEnum cb, IntPtr d);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    static int[][] dpiMons = new int[0][];   // per monitor: real l,t,r,b then scaled l,t,r,b
    static volatile bool dpiNeeded = false;
    static void DpiRefresh()
    {
        try
        {
            List<IntPtr> hs = new List<IntPtr>(); List<int[]> real = new List<int[]>();
            IntPtr old = IntPtr.Zero;
            try { old = SetThreadDpiAwarenessContext(new IntPtr(-3)); } catch { }
            if (old == IntPtr.Zero) { dpiMons = new int[0][]; dpiNeeded = false; return; }   // an older Windows cannot be asked: leave the points alone
            try { EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr m, IntPtr dc, ref RECT r, IntPtr d) { hs.Add(m); real.Add(new int[] { r.left, r.top, r.right, r.bottom }); return true; }, IntPtr.Zero); }
            finally { SetThreadDpiAwarenessContext(old); }
            List<int[]> all = new List<int[]>(); bool diff = false;
            for (int i = 0; i < hs.Count; i++)
            {
                MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (!GetMonitorInfo(hs[i], ref mi)) continue;
                int[] p = real[i];
                int[] a = new int[] { p[0], p[1], p[2], p[3], mi.rcMonitor.left, mi.rcMonitor.top, mi.rcMonitor.right, mi.rcMonitor.bottom };
                if (a[0] != a[4] || a[1] != a[5] || a[2] != a[6] || a[3] != a[7]) diff = true;
                all.Add(a);
            }
            dpiMons = all.ToArray(); dpiNeeded = diff;
        }
        catch { }
    }
    static void HookToScaled(ref int x, ref int y)
    {
        if (!dpiNeeded) return;
        int[][] m = dpiMons;
        for (int i = 0; i < m.Length; i++)
        {
            int[] a = m[i];
            if (x >= a[0] && x < a[2] && y >= a[1] && y < a[3])
            {
                x = a[4] + (int)((long)(x - a[0]) * (a[6] - a[4]) / (a[2] - a[0]));
                y = a[5] + (int)((long)(y - a[1]) * (a[7] - a[5]) / (a[3] - a[1]));
                return;
            }
        }
    }
    static DateTime lastUse = DateTime.UtcNow;
    const int MaxListenSeconds = 120;

    // ---------- page link ----------
    static readonly object cmdLock = new object();
    static long cmdSeq = 0;
    static string cmdName = "none";
    static int pageWaiting = 0;          // requests from the CURRENT listening window that are waiting for a command
    static int hostGen = 0;              // changes every time the listening window closes or dies, so requests left over from a dead window are not counted
    static DateTime pageSeen = DateTime.MinValue;
    static Process host;
    static bool hostLaunchedVisible = false;
    static string browserUsed = "";

    // A secret made fresh every time the helper starts. Only the listening page (loaded straight into its own window, never fetched by
    // another site) is given it, and every call that can type or change settings must carry it. The bridge answers requests from any web
    // page, so without this a web page open while you dictate could post fake words that would be typed into your window.
    static string pageToken = "";
    public static string Token() { return pageToken; }
    public static bool CheckToken(string t) { return !String.IsNullOrEmpty(t) && !String.IsNullOrEmpty(pageToken) && t == pageToken; }

    static readonly IntPtr MARK = new IntPtr(0x41574D31);   // "AWM1": events we inject ourselves carry this and are never re-handled

    // ---------- native ----------
    delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public POINT pt; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Explicit)] struct INPUTUNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public INPUTUNION u; }

    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, LowLevelProc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr hwnd, uint min, uint max);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint thread, uint msg, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SetCurrentProcessExplicitAppUserModelID(string appId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadImage(IntPtr hinst, string name, uint type, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    static IntPtr iconSetWhisperWnd = IntPtr.Zero, iconSetTalkWnd = IntPtr.Zero;
    static IntPtr iconBigWhisper = IntPtr.Zero, iconSmallWhisper = IntPtr.Zero, iconBigTalk = IntPtr.Zero, iconSmallTalk = IntPtr.Zero;

    // Edge builds a window's taskbar icon from the page favicon at low resolution, which blurs a thin symbol. So the helper gives those windows
    // their icon directly (WM_SETICON) from the real .ico, loading the exact sizes Windows asks for: crisp at every screen scale.
    static void SetWindowIconFromFile(IntPtr h, string path, ref IntPtr big, ref IntPtr small)
    {
        try
        {
            if (h == IntPtr.Zero || path == null || !File.Exists(path)) return;
            if (big == IntPtr.Zero)
            {
                // the taskbar draws its icon 24 px at 100% screen scale (30 at 125%, 36 at 150%): load exactly that size from the .ico so Windows
                // never has to stretch a different one; the title bar uses 16 px at 100%. The window's own screen scale decides.
                int dpi = 96;
                try { int d = (int)GetDpiForWindow(h); if (d >= 96) dpi = d; } catch { }
                int cb = (int)Math.Round(24.0 * dpi / 96.0), cs = (int)Math.Round(16.0 * dpi / 96.0);
                big = LoadImage(IntPtr.Zero, path, 1, cb, cb, 0x10);
                small = LoadImage(IntPtr.Zero, path, 1, cs, cs, 0x10);
            }
            if (big != IntPtr.Zero) SendMessage(h, 0x80, (IntPtr)1, big);       // WM_SETICON, ICON_BIG (taskbar)
            if (small != IntPtr.Zero) SendMessage(h, 0x80, (IntPtr)0, small);   // ICON_SMALL (title bar)
        }
        catch { }
    }
    // Edge puts its own (blurry) favicon icon back whenever its page changes while in use, so the helper re-checks its two windows about every second
    // and sets the icon again only if it is no longer ours.
    static System.Threading.Timer iconKeeperTimer;
    static void IconKeeper(object state)
    {
        try
        {
            if (host == null && talkHost == null) return;   // no Whisper or Read window exists: nothing to look at, no work at all
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                StringBuilder sb = new StringBuilder(256);
                GetWindowText(h, sb, 256);
                string t = sb.ToString();
                if (t.StartsWith("Amit Live (", StringComparison.OrdinalIgnoreCase)) KeepIcon(h, iconWhisperPath, ref iconBigWhisper, ref iconSmallWhisper);   // v1.90: the listening window was "Amit Whisper mode (", now "Amit Live ("
                else if (t.StartsWith("Amit Read (", StringComparison.OrdinalIgnoreCase)) KeepIcon(h, iconReadPath, ref iconBigTalk, ref iconSmallTalk);
                return true;
            }, IntPtr.Zero);
        }
        catch { }
    }
    static void KeepIcon(IntPtr h, string path, ref IntPtr big, ref IntPtr small)
    {
        try
        {
            if (big != IntPtr.Zero && SendMessage(h, 0x7F, (IntPtr)1, IntPtr.Zero) == big) return;   // WM_GETICON: still ours
            SetWindowIconFromFile(h, path, ref big, ref small);
        }
        catch { }
    }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential)] struct WINDOWPLACEMENT { public int length, flags, showCmd; public POINT ptMin, ptMax; public RECT rcNormal; }
    [DllImport("user32.dll")] static extern bool SetWindowPlacement(IntPtr h, ref WINDOWPLACEMENT p);

    // =====================================================================================================
    //  PREVIEW SPLIT (v1.50). Whenever a window whose title ends with " Preview" appears (an Amit working preview, opened by anyone or
    //  anything: the opener script, the "preview" voice command, a button in a page), the screen is split: the person's VS Code goes on the
    //  LEFT half of its screen, the preview on the RIGHT half, and the focus goes back to VS Code so they can keep talking. When the last
    //  preview has been closed for a few seconds, VS Code is put back the way it was (only if the person has not moved it meanwhile).
    //  The original VS Code size is kept in the same temp file the opener script uses (Templates\open_preview.ps1), so either can restore it.
    // =====================================================================================================
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);

    static System.Threading.Timer previewSplitTimer;
    static readonly System.Collections.Generic.List<IntPtr> previewHandled = new System.Collections.Generic.List<IntPtr>();
    static bool previewBusy = false, previewHadAny = false;
    static int previewNoneSince = 0;
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    // v1.51: the window that goes on the LEFT is the one the person was in (the Hub in a browser, VS Code, anything), not only VS Code.
    // The last few windows they used are remembered (newest first); the preview window itself is skipped, and so is anything gone, hidden or minimized.
    static readonly IntPtr[] userHist = new IntPtr[8];
    static IntPtr previewLeftWnd = IntPtr.Zero;
    static void PushHist(IntPtr h)
    {
        if (h == IntPtr.Zero || userHist[0] == h) return;
        int at = userHist.Length - 1;
        for (int i = 0; i < userHist.Length; i++) if (userHist[i] == h) { at = i; break; }
        for (int i = at; i > 0; i--) userHist[i] = userHist[i - 1];
        userHist[0] = h;
    }
    static IntPtr PickLeftWindow(IntPtr previewHandle)
    {
        for (int i = 0; i < userHist.Length; i++)
        {
            IntPtr h = userHist[i];
            if (h == IntPtr.Zero || h == previewHandle) continue;
            if (!IsWindow(h) || !IsWindowVisible(h) || IsIconic(h)) continue;
            string t = WinTitle(h);
            if (t.Length == 0 || IsPreviewTitle(t) || t == "Program Manager") continue;
            return h;
        }
        return IntPtr.Zero;
    }
    static string PreviewStatePath() { return Path.Combine(Path.GetTempPath(), "amit_preview_layout.json"); }
    static string WinTitle(IntPtr h) { StringBuilder sb = new StringBuilder(300); GetWindowText(h, sb, 300); return sb.ToString(); }
    static bool IsPreviewTitle(string t) { return t.EndsWith(" Preview", StringComparison.Ordinal) && t.IndexOf(" - ", StringComparison.Ordinal) < 0; }
    // v1.52: a preview opened as a plain TAB (a file double-clicked, a link) lives in a normal browser window whose title is like
    // "Amit Helper Preview and 6 more pages - Personal - Microsoft Edge". Only a tab whose title STARTS with "Amit " and ends with " Preview"
    // counts (so a page like "Print Preview" never splits anything). Edge puts an invisible character in its own name; it is stripped first.
    static readonly System.Text.RegularExpressions.Regex browserPreviewRx = new System.Text.RegularExpressions.Regex("^Amit(?: .+)? Preview(?: and \\d+ more pages?)? - .*(?:Edge|Chrome|Firefox)\\s*$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    static bool IsBrowserPreviewTitle(string t) { return browserPreviewRx.IsMatch(t.Replace("\u200B", "").Replace("\u200E", "").Replace("\uFEFF", "")); }
    static IntPtr previewBrowserWnd = IntPtr.Zero;   // a normal browser window that was moved to the right half, and how it was before
    static bool previewBrowserMax = false;
    static int[] previewBrowserRect = new int[4];

    static void PlaceWindow(IntPtr h, int x, int y, int w, int ht)
    {
        ShowWindow(h, 9);
        RECT win; RECT frame;
        GetWindowRect(h, out win);
        int il = 0, it = 0, ir = 0, ib = 0;
        if (DwmGetWindowAttribute(h, 9, out frame, Marshal.SizeOf(typeof(RECT))) == 0)
        { il = frame.left - win.left; it = frame.top - win.top; ir = win.right - frame.right; ib = win.bottom - frame.bottom; }
        SetWindowPos(h, IntPtr.Zero, x - il, y - it, w + il + ir, ht + it + ib, 0x0054);   // no z-order change, no activate, show
    }
    static bool AlmostAt(IntPtr h, int l, int t, int r, int b)
    {
        RECT win; RECT frame;
        GetWindowRect(h, out win);
        RECT use = win;
        if (DwmGetWindowAttribute(h, 9, out frame, Marshal.SizeOf(typeof(RECT))) == 0) use = frame;
        return Math.Abs(use.left - l) <= 12 && Math.Abs(use.top - t) <= 12 && Math.Abs(use.right - r) <= 12 && Math.Abs(use.bottom - b) <= 12;
    }
    static void WorkAreaOf(IntPtr h, out int L, out int T, out int R, out int B)
    {
        MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
        GetMonitorInfo(MonitorFromWindow(h, 2), ref mi);
        L = mi.rcWork.left; T = mi.rcWork.top; R = mi.rcWork.right; B = mi.rcWork.bottom;
    }

    static void PreviewSplitTick(object state)
    {
        if (previewBusy) return;
        previewBusy = true;
        try
        {
            System.Collections.Generic.List<IntPtr> previews = new System.Collections.Generic.List<IntPtr>();
            IntPtr vs = IntPtr.Zero;
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                string t = WinTitle(h);
                if (IsPreviewTitle(t) || IsBrowserPreviewTitle(t)) previews.Add(h);
                else if (vs == IntPtr.Zero && t.IndexOf("Visual Studio Code", StringComparison.Ordinal) >= 0) vs = h;   // the top-most one = the one the person was using
                return true;
            }, IntPtr.Zero);

            for (int i = previewHandled.Count - 1; i >= 0; i--) if (!previews.Contains(previewHandled[i])) previewHandled.RemoveAt(i);

            if (previews.Count == 0)
            {
                if (previewHadAny)
                {
                    if (previewNoneSince == 0) previewNoneSince = Environment.TickCount | 1;
                    if (unchecked(Environment.TickCount - previewNoneSince) >= 4000) { previewHadAny = false; previewNoneSince = 0; PreviewRestore(vs); }
                }
                return;
            }
            previewHadAny = true; previewNoneSince = 0;
            IntPtr fresh = IntPtr.Zero;
            foreach (IntPtr p in previews) if (!previewHandled.Contains(p)) { if (fresh == IntPtr.Zero) fresh = p; previewHandled.Add(p); }
            if (fresh == IntPtr.Zero) return;
            IntPtr left = PickLeftWindow(fresh);
            if (left == IntPtr.Zero) left = vs;   // nothing else seen yet: fall back to VS Code
            if (left == IntPtr.Zero) { Log("Preview window appeared but no other window was found to put beside it: nothing moved"); return; }
            PreviewSplit(left, fresh, IsBrowserPreviewTitle(WinTitle(fresh)));
        }
        catch (Exception e) { Log("Preview watcher: " + e.Message); }
        finally { previewBusy = false; }
    }

    static void PreviewSplit(IntPtr vs, IntPtr pv, bool fromBrowser)
    {
        try
        {
            string sp = PreviewStatePath();
            if (File.Exists(sp))
            {   // the opener script may already have chosen and moved a window: keep using that one
                System.Text.RegularExpressions.Match hm = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(sp), "\"hwnd\"\\s*:\\s*(\\d+)");
                long hv;
                if (hm.Success && long.TryParse(hm.Groups[1].Value, out hv)) { IntPtr hh = new IntPtr(hv); if (IsWindow(hh) && IsWindowVisible(hh)) vs = hh; }
            }
            RECT cur; GetWindowRect(vs, out cur);
            bool zoomed = IsZoomed(vs);
            int L, T, R, B; WorkAreaOf(vs, out L, out T, out R, out B);
            int mid = L + (R - L) / 2;
            if (!File.Exists(sp))
                File.WriteAllText(sp, "{\"maximized\":" + (zoomed ? "true" : "false") + ",\"l\":" + cur.left + ",\"t\":" + cur.top + ",\"r\":" + cur.right + ",\"b\":" + cur.bottom + ",\"hwnd\":" + vs.ToInt64() + "}");
            previewLeftWnd = vs;
            if (AlmostAt(vs, L, T, mid, B) && AlmostAt(pv, mid, T, R, B)) return;   // the opener script has already done it
            if (fromBrowser && previewBrowserWnd != pv)
            {   // a normal browser window is about to move: remember how it was so it can be put back
                previewBrowserWnd = pv; previewBrowserMax = IsZoomed(pv);
                RECT br; GetWindowRect(pv, out br);
                previewBrowserRect = new int[] { br.left, br.top, br.right, br.bottom };
            }
            PlaceWindow(vs, L, T, mid - L, B - T);
            PlaceWindow(pv, mid, T, R - mid, B - T);
            Thread.Sleep(250);
            FocusWindow(vs);
            Log("Preview split: \"" + WinTitle(vs) + "\" on the left half, the preview on the right half, focus back on that window");
        }
        catch (Exception e) { Log("Preview split failed: " + e.Message); }
    }

    static void PreviewRestore(IntPtr vs)
    {
        try
        {
            if (previewBrowserWnd != IntPtr.Zero)
            {   // put a normal browser window back too (only if the person has not moved it since)
                IntPtr bw = previewBrowserWnd; previewBrowserWnd = IntPtr.Zero;
                if (IsWindow(bw))
                {
                    int bl, bt, brr, bb; WorkAreaOf(bw, out bl, out bt, out brr, out bb);
                    int bmid = bl + (brr - bl) / 2;
                    if (AlmostAt(bw, bmid, bt, brr, bb))
                    {
                        if (previewBrowserMax) ShowWindow(bw, 3);
                        else PlaceWindow(bw, previewBrowserRect[0], previewBrowserRect[1], previewBrowserRect[2] - previewBrowserRect[0], previewBrowserRect[3] - previewBrowserRect[1]);
                        Log("Preview closed: the browser window was put back the way it was");
                    }
                }
            }
            string sp = PreviewStatePath();
            if (!File.Exists(sp)) return;
            string js = File.ReadAllText(sp);
            File.Delete(sp);
            if (previewLeftWnd != IntPtr.Zero && IsWindow(previewLeftWnd)) vs = previewLeftWnd;   // the window that was moved, whatever it is
            previewLeftWnd = IntPtr.Zero;
            if (vs == IntPtr.Zero) return;
            int L, T, R, B; WorkAreaOf(vs, out L, out T, out R, out B);
            int mid = L + (R - L) / 2;
            if (!AlmostAt(vs, L, T, mid, B)) { Log("Preview closed: the window was moved by the person, so it is left as it is"); return; }
            bool wasMax = System.Text.RegularExpressions.Regex.IsMatch(js, "\"maximized\"\\s*:\\s*true", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (wasMax) { ShowWindow(vs, 3); }
            else
            {
                int[] v = new int[4]; string[] k = new string[] { "l", "t", "r", "b" };
                for (int i = 0; i < 4; i++)
                {
                    System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(js, "\"" + k[i] + "\"\\s*:\\s*(-?\\d+)");
                    if (!m.Success) return;
                    v[i] = int.Parse(m.Groups[1].Value);
                }
                PlaceWindow(vs, v[0], v[1], v[2] - v[0], v[3] - v[1]);
            }
            Log("Preview closed: the window was put back the way it was");
        }
        catch (Exception e) { Log("Preview restore failed: " + e.Message); }
    }

    static LowLevelProc hookProc;
    static IntPtr hookHandle = IntPtr.Zero;
    static uint hookThreadId = 0;
    static Thread hookThread;

    // =====================================================================================================
    //  Start / stop
    // =====================================================================================================
    public static void Start(string watcherDir, int port)
    {
        bridgePort = port;
        barDir = watcherDir ?? "";   // where AmitBar.exe lives (the Amit Helper bar), for the double-right-click
        iconPath = Path.Combine(watcherDir ?? "", "amit_icon.ico");
        iconWhisperPath = Path.Combine(watcherDir ?? "", "amit_icon_whisper.ico");
        iconReadPath = Path.Combine(watcherDir ?? "", "amit_icon_read.ico");
        iconShowPath = Path.Combine(watcherDir ?? "", "amit_icon_showamit.ico");
        // Windows groups a program's windows under that program's own icon, and this helper is a PowerShell process, so the Show Amit windows showed the
        // PowerShell icon in the taskbar. Giving the process its own identity makes the taskbar use the window's icon (Amit's) instead.
        try { SetCurrentProcessExplicitAppUserModelID("Amit.ShowAmit"); } catch { }
        try { iconKeeperTimer = new System.Threading.Timer(IconKeeper, null, 2000, 1000); } catch { }
        try { previewSplitTimer = new System.Threading.Timer(PreviewSplitTick, null, 4000, 700); } catch { }   // v1.50: splits the screen when a " Preview" window appears
        byte[] tb = new byte[16];
        using (System.Security.Cryptography.RNGCryptoServiceProvider rng = new System.Security.Cryptography.RNGCryptoServiceProvider()) { rng.GetBytes(tb); }
        pageToken = BitConverter.ToString(tb).Replace("-", "").ToLowerInvariant();
        string home = Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? Path.GetTempPath(), "AmitComputerHealth");
        try { Directory.CreateDirectory(home); } catch { }
        settingsPath = Path.Combine(home, "whisper_settings.txt");
        logPath = Path.Combine(home, "whisper.log");
        try { if (File.Exists(logPath) && new FileInfo(logPath).Length > 0) File.Copy(logPath, Path.Combine(home, "whisper.prev.log"), true); } catch { }   // 2.10: the log of the run before this one is kept, so a problem is still there to read after a restart
        profileDir = Path.Combine(home, "whisper_profile");
        talkVoicePath = Path.Combine(home, "talk_voice.json");
        talkProfileDir = Path.Combine(home, "talk_profile");
        TalkVoiceLoad();
        LoadSettings();
        Log("Whisper mode " + Version + " starting (button=" + button + ", hold=" + holdMs + " ms, enabled=" + enabled + ")");
        WordsLoad();
        ApplyBindings();
        if (enabled) StartHotkeys();
        hookThread = new Thread(HookThread);
        hookThread.IsBackground = true;
        hookThread.SetApartmentState(ApartmentState.STA);
        hookThread.Start();
        try { MouseSetsStart(home); } catch (Exception ex) { Log("Amit Mouse could not start: " + ex.Message); }
        try { KeyboardSetsStart(home); } catch (Exception ex) { Log("Amit Keyboard could not start: " + ex.Message); }
        try { Pad.Start(home, watcherDir); } catch (Exception ex) { Log("Amit Pad could not start: " + ex.Message); }
        idleTimer = new System.Threading.Timer(delegate { IdleCheck(); }, null, 10000, 10000);
        lastHookTick = Environment.TickCount; prevTick = lastHookTick;
        { POINT p0; if (GetCursorPos(out p0)) { prevX = p0.x; prevY = p0.y; } }   // start the hook watchdog from where the pointer really is
        fgTrack = new System.Threading.Timer(delegate { TrackForeground(); }, null, 1000, 400);
        DpiRefresh();
        hookWatch = new System.Threading.Timer(delegate { HookWatchdog(); }, null, 6000, 3000);
        // First run on this computer: show the listening window once so the person can press Allow for the microphone,
        // instead of meeting that question in the middle of their first dictation.
        if (enabled && !micOk && !setupShown && Environment.GetEnvironmentVariable("AMIT_WHISPER_NOSETUP") != "1")
            setupTimer = new System.Threading.Timer(delegate { setupShown = true; SaveSettings(); EnsureHost(); }, null, 5000, Timeout.Infinite);
        // Once the microphone has been allowed, have the listening window ready (off-screen, minimized) so the first press is quick.
        if (enabled && micOk && keepReady != "press" && Environment.GetEnvironmentVariable("AMIT_WHISPER_NOSETUP") != "1")
            readyTimer = new System.Threading.Timer(delegate { EnsureHost(); }, null, 6000, Timeout.Infinite);
        // test safety net: AMIT_WHISPER_TEST_SECONDS removes the hook after that many seconds
        string ts = Environment.GetEnvironmentVariable("AMIT_WHISPER_TEST_SECONDS");
        int tsec;
        if (!String.IsNullOrEmpty(ts) && Int32.TryParse(ts, out tsec) && tsec > 0)
            testTimer = new System.Threading.Timer(delegate { Stop(); }, null, tsec * 1000, Timeout.Infinite);
    }

    public static void Stop()
    {
        try { lock (sync) { state = ST_IDLE; token++; } } catch { }
        try { if (hookThreadId != 0) PostThreadMessage(hookThreadId, 0x0012, IntPtr.Zero, IntPtr.Zero); } catch { }
        try { CloseHost(); } catch { }
        try { if (talkState != "off") TalkClose("the helper is stopping"); } catch { }
        try { HideOverlay(); } catch { }
        try { HideMenuUi(); } catch { }
        Log("Whisper mode stopped");
    }

    static void HookThread()
    {
        try
        {
            hookThreadId = GetCurrentThreadId();
            hookProc = new LowLevelProc(HookCb);
            hookHandle = SetWindowsHookEx(14, hookProc, GetModuleHandle(null), 0);
            if (hookHandle == IntPtr.Zero) { hookOk = false; Log("Could not install the mouse hook (error " + Marshal.GetLastWin32Error() + ")"); return; }
            hookOk = true;
            MSG m;
            while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
            {
                // thread messages from the rest of the helper: the Esc-key hook is only in place while Amit Live is open
                if (m.message == 0x8001) { InstallKbd(); continue; }
                if (m.message == 0x8002) { if (state != ST_MENU && !vmOpen && !dictKbd) RemoveKbd(); continue; }
                TranslateMessage(ref m); DispatchMessage(ref m);
            }
        }
        catch (Exception ex) { Log("Hook thread error: " + ex.Message); }
        finally
        {
            try { RemoveKbd(); } catch { }
            try { if (hookHandle != IntPtr.Zero) UnhookWindowsHookEx(hookHandle); } catch { }
            hookHandle = IntPtr.Zero; hookOk = false;
        }
    }

    // =====================================================================================================
    //  THE LIST OF MENUS, POP-UPS AND WINDOWS (Ryan, 2026-11-08). One place that knows every menu the Helper can open: what it does, where it appears, and the
    //  MECHANISM that opens it (the Open delegate), so a button (a mouse button, a bar button, a voice command) only says "open menu <id>" and the Helper itself
    //  calls it alive: the button never has to know where a menu lives. The list lives in the program, so it always matches what this computer can really open and
    //  it arrives with every update. RULE: every NEW menu or pop-up gets an entry here AND an "// AMIT-MENU: <id>" marker at its entry point in the code;
    //  AmitHelper\verify_helper_release.ps1 compares the two and FAILS the release if they differ. Served at /api/menus; opened with /api/menu/open?id=<id> or, from a
    //  mouse set, the action "Run a Helper button" on the built-in group "Menus".
    // =====================================================================================================
    class MenuEntry { public string Id, Name, What, Where, Mechanism, DefaultFor, AddedIn; public bool ButtonOk; public Action Open; }
    static List<MenuEntry> menuList;
    static MenuEntry MenuItemDef(string id, string name, string what, string where, string mechanism, string defaultFor, string addedIn, bool buttonOk, Action open)
    {
        MenuEntry m = new MenuEntry(); m.Id = id; m.Name = name; m.What = what; m.Where = where; m.Mechanism = mechanism; m.DefaultFor = defaultFor; m.AddedIn = addedIn; m.ButtonOk = buttonOk; m.Open = open;
        return m;
    }
    static List<MenuEntry> MenuList()
    {
        if (menuList != null) return menuList;
        List<MenuEntry> l = new List<MenuEntry>();
        l.Add(MenuItemDef("amit-menu", "Amit menu", "The menu of everything Amit can do, with the Voice, Mouse and Keyboard tabs. Opens with Voice off.", "A pop-up at the mouse pointer.", "Helper function OpenVoiceMenuStandalone, at the pointer", "the middle button of every mouse", "1.74", true,
            delegate { int x = 0, y = 0; POINT pt; if (GetCursorPos(out pt)) { x = pt.x; y = pt.y; } OpenVoiceMenuStandalone(x, y); }));
        l.Add(MenuItemDef("amit-bar", "Amit Helper bar", "The personal bar of buttons on the right edge of the screen.", "The right edge of the screen.", "Helper function SignalBar (tells the bar program to show itself)", "double right-click", "before the list", true,
            delegate { SignalBar(); }));
        l.Add(MenuItemDef("dictate-window", "Dictate window", "A window you can speak into; its words move into the next text box.", "A window near the pointer.", "Helper function OpenDictateWindow", "", "1.56", true,
            delegate { int x = 0, y = 0; POINT pt; if (GetCursorPos(out pt)) { x = pt.x; y = pt.y; } OpenDictateWindow(x, y); }));
        l.Add(MenuItemDef("sensor-welcome", "Amit welcome card", "The short card at sign-in that says Amit is waking up, and (once) asks permission to watch over the computer's health.", "A small card at the bottom right of the screen.", "Helper function OpenSensorWelcomeWindow", "opens by itself at sign-in", "1.89", true,
            delegate { OpenSensorWelcomeWindow(); }));
        l.Add(MenuItemDef("amit-question", "Amit Question popup", "A window Amit opens when it has a question needing Ryan's answer, or a request needing his authority. Numbered rows (0-9) plus an always-present Other box; answered by click, keyboard number, or a spoken number.", "A window near the pointer.", "Helper function OpenQuestionWindow, opened by the bridge route /api/question/open", "", "2.47", false, null));
        l.Add(MenuItemDef("amit-preview", "Amit Preview window", "Shows a preview of a page being built, beside the conversation.", "The right half of the screen.", "Helper function OpenPreviewWindow", "the voice command preview", "1.49", true,
            delegate { OpenPreviewWindow(); }));
        l.Add(MenuItemDef("show-amit", "Show Amit", "Opens Show Amit empty: take a capture with its Capture button, or open a picture with its Open button, mark it up and send it to Amit.", "The Show Amit editor, with nothing loaded yet.", "Helper function OpenShowAmitEmpty (opened with the tag ?origin=, so the picture goes back to the chat that opened it)", "the picture button in the Ask Amit chat box (the ring's Show Amit choice still goes straight to the screen drag)", "2.11", true,
            delegate { string og = menuOrigin; menuOrigin = ""; OpenShowAmitEmpty(og); }));
        l.Add(MenuItemDef("aurora-editor", "Change my Aurora", "Opens the Hub on the Helper tab, at the Aurora profile, where the person chooses which of their profiles is on the ring and what is in it.", "The Amit Hub in the default browser.", "Helper function OpenAuroraEditor (opens the Hub address)", "", "2.19", true,
            delegate { OpenAuroraEditor(); }));
        l.Add(MenuItemDef("ring-dictate", "Dictate (ring choice)", "Starts dictation where the pointer is: speak and the words are typed at the cursor.", "At the pointer.", "Helper function StartDictationFromMenu at the pointer", "the ring's Dictate wedge", "2.20", true, delegate { RingDictateNow(); }));
        l.Add(MenuItemDef("ring-showamit", "Show Amit (ring choice)", "Show Amit straight to the screen drag: drag over what to capture, mark it up and send it to Amit.", "The whole screen.", "Helper function StartShowAmit", "the ring's Show Amit wedge", "2.20", true, delegate { RingShowAmitNow(); }));
        l.Add(MenuItemDef("ring-voice", "Voice (ring choice)", "Voice commands: listens and runs the button or command you say.", "The small blinking microphone at the pointer.", "Helper function StartVoiceListen at the pointer", "the ring's Voice wedge", "2.20", true, delegate { RingVoiceNow(); }));
        l.Add(MenuItemDef("ring-talk", "Read (ring choice)", "Reads aloud (Talk): the natural voice speaks what is selected or copied.", "No window; sound.", "Helper function StartTalk", "the ring's Read wedge", "2.20", true, delegate { RingTalkNow(); }));
        l.Add(MenuItemDef("ring-mobile", "Mobile (ring choice)", "Brings in the photo just sent from the phone (Amit Mobile > Send to computer) and opens it in Show Amit.", "The Show Amit editor.", "Helper function StartMobile", "the ring's Mobile wedge", "2.20", true, delegate { RingMobileNow(); }));
        l.Add(MenuItemDef("aurora-ring","Amit Helper ring (Aurora)", "The ring of choices: Dictate, Show Amit, Talk, Read, Ask Amit.", "A ring around the pointer.", "Opens only from holding the right mouse button (its own hold-and-choose state); it cannot be opened by a button yet", "hold the right mouse button", "before the list", false, null));
        // AMIT-MENU-EXTERNAL: script-button
        l.Add(MenuItemDef("script-button", "Custom script button pop-up", "The pop-up of a custom script button: its questions, a practice run, the check screen, Run, Stop and the result card.", "A pop-up window from the Helper bar.", "Opened by the bar button step run_script (the bar asks the bridge at /api/script/open?button=, which opens AmitScriptPopup.html with a one-time token for that one button); it cannot be opened from here without choosing a button", "", "2.23", false, null));
        // AMIT-MENU-EXTERNAL: claude-shortcut
        l.Add(MenuItemDef("claude-shortcut", "J or F shortcut window", "The window of a J or F shortcut button: it checks the person's own Claude account, shows Claude's questions, asks Allow before anything is done, and has Stop and Finish. With no paid account it offers to copy the instructions.", "A pop-up window from the Helper bar.", "Opened by a bar button whose step is a J or F shortcut (stored as run_script cc-j-id or cc-f-id; the bar asks the bridge at /api/script/open?button=, which opens AmitClaudePopup.html with a one-time token for that one button); it cannot be opened from here without choosing a button", "", "2.25", false, null));
        // AMIT-MENU-EXTERNAL: print-menu
        l.Add(MenuItemDef("print-menu", "Print from the screen", "The print menu for what is on the screen.", "A pop-up from the Helper bar.", "Lives in the bar program (AmitBar.cs), run by the bar button step print; it cannot be opened from here yet", "", "before the list", false, null));
        l.Add(MenuItemDef("coder-save", "Workshop: Save and wrap up", "In Amit's Workshop: saves the session text and has Claude update the project notes.", "Amit's Workshop page (the Coding screen).", "Helper function CoderButtonPress; the Workshop page must be open and connected (if it is not, the page is opened and the press is not kept)", "the Workshop profile", "3.09", true, delegate { CoderButtonPress("save"); }));
        l.Add(MenuItemDef("coder-scripture", "Workshop: Study Scripture", "In Amit's Workshop: loads the Scripture research standard; anything typed in the message box goes with it.", "Amit's Workshop page (the Coding screen).", "Helper function CoderButtonPress; the Workshop page must be open and connected", "the Workshop profile", "3.09", true, delegate { CoderButtonPress("scripture"); }));
        l.Add(MenuItemDef("coder-apps", "Workshop: What apps are there?", "In Amit's Workshop: looks up the list of Amit applications and answers from it, changing nothing.", "Amit's Workshop page (the Coding screen).", "Helper function CoderButtonPress; the Workshop page must be open and connected", "the Workshop profile", "3.09", true, delegate { CoderButtonPress("apps"); }));
        l.Add(MenuItemDef("coder-release", "Workshop: Helper release rules", "In Amit's Workshop (developer): loads the Helper release rules only; builds and publishes nothing.", "Amit's Workshop page (the Coding screen).", "Helper function CoderButtonPress; the Workshop page must be open and connected", "the developer's Workshop profile", "3.09", true, delegate { CoderButtonPress("release"); }));
        l.Add(MenuItemDef("coder-sessions", "Workshop: Previous sessions", "In Amit's Workshop: opens the list of earlier sessions (projects) so one can be opened and continued.", "Amit's Workshop page (the Coding screen).", "Helper function CoderButtonPress; the Workshop page must be open and connected (if it is not, the page is opened and the press is not kept)", "the Workshop profile", "3.10", true, delegate { CoderButtonPress("sessions"); }));
        l.Add(MenuItemDef("coder-resume", "Workshop: Resume last", "In Amit's Workshop: resumes the last session.", "Amit's Workshop page (the Coding screen).", "Helper function CoderButtonPress; the Workshop page must be open and connected (if it is not, the page is opened and the press is not kept)", "the Workshop profile", "3.10", true, delegate { CoderButtonPress("resume"); }));
        menuList = l;
        return l;
    }
    public static string MenusJson()
    {
        StringBuilder b = new StringBuilder("{\"ok\":true,\"menus\":[");
        bool first = true;
        foreach (MenuEntry m in MenuList())
        {
            if (!first) b.Append(','); first = false;
            b.Append("{\"id\":" + MsQ(m.Id) + ",\"name\":" + MsQ(m.Name) + ",\"what\":" + MsQ(m.What) + ",\"where\":" + MsQ(m.Where) + ",\"mechanism\":" + MsQ(m.Mechanism) + ",\"defaultFor\":" + MsQ(m.DefaultFor) + ",\"addedIn\":" + MsQ(m.AddedIn) + ",\"buttonOk\":" + (m.ButtonOk ? "true" : "false") + "}");
        }
        return b.Append("]}").ToString();
    }
    // THE MIDDLE BUTTON (Ryan, 2026-11-08): no special code for what it opens. A mouse button with nothing else to do runs its default BUTTON; for the middle button that is the standard,
    // locked button "Settings > Amit menu" (kept by the bar program on every computer). If the bar program is not running it is started first (see OpenBarRunEvent).
    static void RunDefaultButton(string value)
    {
        string[] p = (value ?? "").Split(new char[] { '|' }, 2); if (p.Length < 2 || p[1].Length == 0) return;
        VoiceCand c = new VoiceCand(); c.Label = p[1]; c.Text = p[0] + "\t" + p[1]; c.Action = "barbutton";
        RunBarButton(c, true);
    }
    // a button says "open <id or name>"; the Helper calls it alive with the mechanism in the list
    // 2.11: a button may name where it is (?origin=): Show Amit then sends its picture back to that page's chat only
    static string menuOrigin = "";
    public static string OpenListedMenu(string key, string origin)
    {
        string o = (origin ?? "").Trim(); if (o.Length > 80) o = o.Substring(0, 80);
        menuOrigin = o;
        return OpenListedMenu(key);
    }
    public static string OpenListedMenu(string key)
    {
        string k = (key ?? "").Trim().ToLowerInvariant();
        foreach (MenuEntry m in MenuList())
            if (m.Id == k || m.Name.ToLowerInvariant() == k)
            {
                if (!m.ButtonOk || m.Open == null) return "{\"ok\":false,\"error\":" + MsQ(m.Name + " cannot be opened from a button yet: " + m.Mechanism) + "}";
                MenuEntry hit = m;
                ThreadPool.QueueUserWorkItem(delegate { try { hit.Open(); } catch (Exception ex) { Log("Menu list: " + hit.Id + ": " + ex.Message); } });
                Log("Menu list: opening " + m.Id);
                return "{\"ok\":true,\"opened\":" + MsQ(m.Id) + "}";
            }
        return "{\"ok\":false,\"error\":\"no such menu\"}";
    }

    // =====================================================================================================
    //  AMIT MOUSE (Ryan, 2026-11-07; Helper 1.71). Mice are told apart by Windows RAW INPUT (it names the device of every press but cannot block it);
    //  the low-level hook below can block a press but does not know the device. They are matched: a short list of recent raw reports per control, the
    //  oldest unused one within about 25 ms (waiting up to 3 ms for it to arrive). If two different mice pressed the same control at the same moment the
    //  press is AMBIGUOUS and passes through untouched. A press nobody can name also passes through untouched. NOTHING is ever blocked unless this
    //  computer has a set that changes that control for that mouse.
    //  This first version changes only: side buttons (back, forward), the wheel and the wheel tilt. The left, right and middle buttons are never touched,
    //  so the person can always click and always reach Voice. The setup comes from the Hub (Communications > Amit Mouse) through /api/mouse/sync and is
    //  kept in mouse_config.json, so it works with no internet. Which mouse and which control, live, is at /api/mouse/status (the page uses it to learn).
    // =====================================================================================================
    class MsAct { public string type = "keep", value = ""; public int holdMs = 500; }
    class MsSet
    {
        public string id = ""; public int num; public string label = "";
        public Dictionary<string, MsAct> click = new Dictionary<string, MsAct>();
        public Dictionary<string, MsAct> dbl = new Dictionary<string, MsAct>();
        public Dictionary<string, MsAct> hold = new Dictionary<string, MsAct>();
    }
    class MsDev { public string key = "", name = ""; public bool primary; public int dblMs = 300; public string active = ""; public List<MsSet> sets = new List<MsSet>(); }
    class MsEv { public long seq; public int tick; public string dev = "", ctl = ""; public bool down; public bool used; }
    class MsPress { public bool down, held, passed; public int sx, sy; public System.Threading.Timer ht, pend; }

    static readonly object msLock = new object();
    static List<MsDev> msDevs = new List<MsDev>();
    static bool msMaster = true, msOn = false;
    static string msConfigPath = "", msActivePath = "";
    static List<MsEv> msEvents = new List<MsEv>();
    static long msSeq = 0;
    static Dictionary<long, string> msDevNames = new Dictionary<long, string>();
    static Dictionary<string, int> msSeen = new Dictionary<string, int>();
    static Dictionary<string, MsPress> msPress = new Dictionary<string, MsPress>();
    // PAUSE WHILE EDITING (Ryan, 2026-11-08): while the person is on the Amit Mouse tab of the Hub, the page tells the Helper to pause every mouse set AND the middle
    // button's default menu, so every button works as normal and nothing can trap the person while they change a setting. The pause only lasts as long as the page keeps
    // saying so (it repeats it every 20 s): if the page closes or goes quiet, the Helper resumes the sets by itself within a minute.
    static bool msSuspendOn = false; static int msSuspendUntil;
    // Dictation (hold-to-talk or latched, not Voice) is listening or finishing: the mouse's own functions are still free. Called with or without the lock (a plain int read).
    static bool MouseFreeDuringDictation() { int s = state; return !voiceMode && (s == ST_LISTEN || s == ST_FINISH || s == ST_STOPPEND); }
    static bool MsSuspended() { return msSuspendOn && unchecked(Environment.TickCount - msSuspendUntil) < 0; }
    static string msLastDev = ""; static int msLastTick;   // the mouse that moved or was pressed last (the page follows the mouse in use)
    static HashSet<string> msBlocked = new HashSet<string>();
    static Dictionary<string, int> msUpPending = new Dictionary<string, int>();   // blocked presses whose release has been finished from the raw side (valid for 150 ms only)
    static Dictionary<string, int> msLastWheel = new Dictionary<string, int>();
    static Thread msRawThread;
    static MsRawWindow msRawWin;   // kept for the life of the helper: if nothing holds the window, Windows cleans it up after a few seconds and the listening stops
    static bool msRawOk = false;
    static string msRawError = "";

    [StructLayout(LayoutKind.Sequential)] struct RAWINPUTDEVICE { public ushort usUsagePage, usUsage; public uint dwFlags; public IntPtr hwndTarget; }
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] p, uint n, uint cb);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr hRaw, uint cmd, IntPtr data, ref uint size, uint cbHeader);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint GetRawInputDeviceInfo(IntPtr dev, uint cmd, StringBuilder data, ref uint size);
    [DllImport("user32.dll")] static extern short VkKeyScan(char ch);

    class MsRawWindow : NativeWindow
    {
        public MsRawWindow()
        {
            CreateParams cp = new CreateParams();
            cp.Parent = new IntPtr(-3);   // a message-only window: it has no screen presence
            CreateHandle(cp);
            try { RegisterHotKey(this.Handle, 7101, 0x0001 | 0x0002 | 0x0004, 0x4D); } catch { }   // Ctrl+Alt+Shift+M
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && m.WParam.ToInt32() == 7101) { try { MsToggleMaster(); } catch { } return; }
            if (m.Msg == 0x00FF) { try { MsRaw(m.LParam); } catch { } }
            base.WndProc(ref m);
        }
    }

    // ---------- a small JSON reader (no extra library needed) ----------
    class MsJ
    {
        string s; int i;
        public static object Parse(string t) { MsJ j = new MsJ(); j.s = t ?? ""; j.i = 0; return j.Val(); }
        void Ws() { while (i < s.Length && Char.IsWhiteSpace(s[i])) i++; }
        object Val()
        {
            Ws(); if (i >= s.Length) throw new Exception("json end");
            char c = s[i];
            if (c == '{')
            {
                i++; Dictionary<string, object> d = new Dictionary<string, object>(); Ws();
                if (i < s.Length && s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(); string k = Str(); Ws(); if (i >= s.Length || s[i] != ':') throw new Exception("json colon"); i++;
                    d[k] = Val(); Ws();
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == '}') { i++; return d; }
                    throw new Exception("json object");
                }
            }
            if (c == '[')
            {
                i++; List<object> l = new List<object>(); Ws();
                if (i < s.Length && s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Val()); Ws();
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == ']') { i++; return l; }
                    throw new Exception("json array");
                }
            }
            if (c == '"') return Str();
            if (String.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (String.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (String.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == st) throw new Exception("json value");
            return Double.Parse(s.Substring(st, i - st), System.Globalization.CultureInfo.InvariantCulture);
        }
        string Str()
        {
            if (i >= s.Length || s[i] != '"') throw new Exception("json string"); i++;
            StringBuilder b = new StringBuilder();
            while (i < s.Length && s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { b.Append(c); continue; }
                if (i >= s.Length) break; char e = s[i++];
                if (e == 'n') b.Append('\n'); else if (e == 't') b.Append('\t'); else if (e == 'r') b.Append('\r'); else if (e == 'b') b.Append('\b'); else if (e == 'f') b.Append('\f');
                else if (e == 'u' && i + 4 <= s.Length) { b.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; }
                else b.Append(e);
            }
            i++; return b.ToString();
        }
    }
    static string MsS(Dictionary<string, object> d, string k) { object o; if (d != null && d.TryGetValue(k, out o) && o != null) return Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture); return ""; }
    static int MsI(Dictionary<string, object> d, string k, int def) { object o; if (d != null && d.TryGetValue(k, out o) && o is double) return (int)(double)o; return def; }
    static bool MsB(Dictionary<string, object> d, string k, bool def) { object o; if (d != null && d.TryGetValue(k, out o) && o is bool) return (bool)o; return def; }
    static Dictionary<string, object> MsD(Dictionary<string, object> d, string k) { object o; if (d != null && d.TryGetValue(k, out o)) return o as Dictionary<string, object>; return null; }
    static List<object> MsL(Dictionary<string, object> d, string k) { object o; if (d != null && d.TryGetValue(k, out o)) return o as List<object>; return new List<object>(); }
    static string MsQ(string s) { StringBuilder b = new StringBuilder("\""); foreach (char c in s ?? "") { if (c == '"' || c == '\\') { b.Append('\\'); b.Append(c); } else if (c < ' ') b.Append(' '); else b.Append(c); } b.Append('"'); return b.ToString(); }

    // ---------- the setup ----------
    public static string MouseSync(string json) { return MsApply(json, false); }
    static string MsApply(string json, bool restoreActive)
    {
        try
        {
            Dictionary<string, object> root = MsJ.Parse(json) as Dictionary<string, object>;
            if (root == null) return "{\"ok\":false,\"error\":\"not a setup\"}";
            List<MsDev> nd = new List<MsDev>();
            foreach (object o in MsL(root, "devices"))
            {
                Dictionary<string, object> dv = o as Dictionary<string, object>; if (dv == null) continue;
                MsDev d = new MsDev(); d.key = MsS(dv, "device_key"); d.name = MsS(dv, "name"); d.primary = MsB(dv, "is_primary", false);
                Dictionary<string, object> st = MsD(dv, "settings"); d.dblMs = Math.Max(150, Math.Min(800, MsI(st, "dbl", 300)));
                int activeNum = MsI(st, "activeNum", 1);
                foreach (object so in MsL(dv, "sets"))
                {
                    Dictionary<string, object> sd = so as Dictionary<string, object>; if (sd == null) continue;
                    MsSet s = new MsSet(); s.id = MsS(sd, "id"); s.num = MsI(sd, "num", 1); s.label = MsS(sd, "label");
                    foreach (object ao in MsL(sd, "actions"))
                    {
                        Dictionary<string, object> ad = ao as Dictionary<string, object>; if (ad == null) continue;
                        MsAct a = new MsAct(); a.type = MsS(ad, "action_type"); a.value = MsS(ad, "action_value"); a.holdMs = Math.Max(200, Math.Min(3000, MsI(ad, "hold_ms", 500)));
                        string ctl = MsS(ad, "control_id"), slot = MsS(ad, "slot");
                        if (a.type == "key" && a.value.Trim().Length == 0) continue;   // an action with no keys chosen yet does nothing, and must not hold a click back
                        if (!MsControlOk(ctl, d.primary)) continue;   // never the left, right or middle button of the PRIMARY mouse (so Amit can always be reached); every button of any other mouse can be changed
                        if (ctl == RingControl()) { if (msRingNote != d.name) { msRingNote = d.name; Log("Amit Mouse: the " + ctl + " button of " + d.name + " opens the Aurora and the Helper bar, so it keeps that job (a set cannot take it)"); } continue; }   // 2.10: the Aurora needs this button on whichever mouse the person is using
                        if (slot == "dbl") s.dbl[ctl] = a; else if (slot == "hold") s.hold[ctl] = a; else s.click[ctl] = a;
                    }
                    d.sets.Add(s);
                    if (s.num == activeNum) d.active = s.id;
                }
                if (!d.primary)
                    foreach (MsSet lset in d.sets)
                        if (!MsLeftOk(lset))
                        {
                            lset.click.Remove("left"); lset.dbl.Remove("left"); lset.hold.Remove("left");
                            Log("Amit Mouse: " + d.name + " set " + lset.num + " would leave no way to left-click: its left button was put back to normal");
                        }
                if (d.active == "" && d.sets.Count > 0) d.active = d.sets[0].id;
                if (d.key.Length > 0 && d.sets.Count > 0) nd.Add(d);
            }
            bool master = MsB(root, "master", true);
            if (!restoreActive) { int susp = Math.Max(0, Math.Min(180, MsI(root, "suspendSeconds", 0))); msSuspendOn = susp > 0; if (susp > 0) msSuspendUntil = unchecked(Environment.TickCount + susp * 1000); }   // the setup read at startup never carries an old pause
            lock (msLock)
            {
                msDevs = nd; msMaster = master;
            }
            msOn = true;
            try { File.WriteAllText(msConfigPath, json, new UTF8Encoding(false)); } catch { }
            if (restoreActive) MsLoadActive();   // only when starting up: while running, the set the page chose is the one that counts
            Log("Amit Mouse: setup received (" + nd.Count + " mouse sets, master " + (master ? "on" : "off") + ")");
            return "{\"ok\":true,\"mice\":" + nd.Count + "}";
        }
        catch (Exception ex) { Log("Amit Mouse: setup not read: " + ex.Message); return "{\"ok\":false,\"error\":\"could not read the setup\"}"; }
    }
    static string msRingNote = "";
    // the Amit Mouse control that is the Aurora's trigger (the Whisper button: right, middle or a side button)
    static string RingControl() { return button == "x1" ? "back" : button == "x2" ? "forward" : button; }
    // 2.10: the on/off state set from the keyboard is saved at once, so a restart does not bring back an old value (the Hub setup file holds "master" once)
    static void SaveMasterTo(string path, bool on)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            string s = File.ReadAllText(path, Encoding.UTF8);
            string n = System.Text.RegularExpressions.Regex.Replace(s, "\"master\"\\s*:\\s*(true|false)", "\"master\":" + (on ? "true" : "false"));
            if (n != s) File.WriteAllText(path, n, new UTF8Encoding(false));
        }
        catch { }
    }
    static void MsToggleMaster() { MsToggleMaster(true); }
    static void MsToggleMaster(bool alsoKeyboard)
    {
        bool on; lock (msLock) { msMaster = !msMaster; on = msMaster; }
        SaveMasterTo(msConfigPath, on);
        if (alsoKeyboard) { try { KbEmergency(on); } catch { } }
        Log("Amit Mouse: mouse sets turned " + (on ? "ON" : "OFF") + " from the keyboard");
        try { ShowOverlay(on ? "Mouse sets ON" : "Mouse sets OFF\nevery mouse button works as normal\n(Ctrl+Alt+Shift+M turns them on)"); HideOverlayLater(2500); } catch { }
    }
    // SAFETY (Ryan, 2026-11-08: he set both buttons of his second mouse to right-click and could no longer click his way back): in every set of a mouse
    // that is not the primary one, SOMETHING must still left-click: the left button left as it is, or another button acting as the Left button.
    // If a set breaks that, its left-button changes are dropped (the left button works as normal) and the set still runs for everything else.
    static bool MsLeftOk(MsSet st)
    {
        MsAct l;
        if (!st.click.TryGetValue("left", out l) || l.type == "keep") return true;
        foreach (KeyValuePair<string, MsAct> kv in st.click)
            if (kv.Value.type == "mouse" && (kv.Value.value ?? "").ToLowerInvariant().StartsWith("left")) return true;
        return false;
    }
    static bool MsControlOk(string c, bool primary) { return c == "back" || c == "forward" || c == "wheelup" || c == "wheeldown" || c == "tiltl" || c == "tiltr" || (!primary && (c == "left" || c == "right" || c == "middle")); }
    static void MsSaveActive()
    {
        try
        {
            StringBuilder b = new StringBuilder();
            lock (msLock) { foreach (MsDev d in msDevs) b.AppendLine(d.key + "\t" + d.active); }
            File.WriteAllText(msActivePath, b.ToString(), new UTF8Encoding(false));
        }
        catch { }
    }
    static void MsLoadActive()
    {
        try
        {
            if (!File.Exists(msActivePath)) return;
            lock (msLock)
            {
                foreach (string line in File.ReadAllLines(msActivePath, Encoding.UTF8))
                {
                    string[] p = line.Split('\t'); if (p.Length < 2) continue;
                    foreach (MsDev d in msDevs) if (d.key == p[0]) foreach (MsSet s in d.sets) if (s.id == p[1]) d.active = s.id;
                }
            }
        }
        catch { }
    }
    static void MouseSetsStart(string home)
    {
        msConfigPath = Path.Combine(home, "mouse_config.json"); msActivePath = Path.Combine(home, "mouse_active.txt");
        try { if (File.Exists(msConfigPath)) MsApply(File.ReadAllText(msConfigPath, Encoding.UTF8), true); } catch { }
        msRawThread = new Thread(delegate ()
        {
            try
            {
                MsRawWindow w = new MsRawWindow(); msRawWin = w;
                RAWINPUTDEVICE[] rid = new RAWINPUTDEVICE[1];
                rid[0].usUsagePage = 1; rid[0].usUsage = 2; rid[0].dwFlags = 0x100; rid[0].hwndTarget = w.Handle;   // 0x100 = also while another program has the focus
                if (!RegisterRawInputDevices(rid, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)))) { msRawError = "could not register (error " + Marshal.GetLastWin32Error() + ")"; Log("Amit Mouse: raw input " + msRawError); return; }
                msRawOk = true; msOn = true;
                try { RAWINPUTDEVICE[] rk = new RAWINPUTDEVICE[1]; rk[0].usUsagePage = 1; rk[0].usUsage = 6; rk[0].dwFlags = 0x100; rk[0].hwndTarget = w.Handle; if (RegisterRawInputDevices(rk, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)))) kbRawOk = true; else { kbRawError = "could not register (error " + Marshal.GetLastWin32Error() + ")"; Log("Amit Keyboard: raw input " + kbRawError); } } catch (Exception ex) { kbRawError = ex.Message; }
                Application.Run();
            }
            catch (Exception ex) { msRawError = ex.Message; Log("Amit Mouse: raw input thread: " + ex.Message); }
        });
        msRawThread.IsBackground = true; msRawThread.SetApartmentState(ApartmentState.STA); msRawThread.Start();
    }

    // ---------- raw input: which mouse did this ----------
    static string MsDevName(IntPtr h)
    {
        long k = h.ToInt64(); string n;
        lock (msLock) { if (msDevNames.TryGetValue(k, out n)) return n; }
        n = "";
        try
        {
            uint size = 0; GetRawInputDeviceInfo(h, 0x20000007, null, ref size);
            if (size > 0 && size < 1024) { StringBuilder sb = new StringBuilder((int)size + 1); if (GetRawInputDeviceInfo(h, 0x20000007, sb, ref size) != 0xFFFFFFFF) n = sb.ToString(); }
        }
        catch { }
        if (n.Length > 200) n = n.Substring(0, 200);
        lock (msLock) { msDevNames[k] = n; }
        return n;
    }
    static void MsAdd(string dev, string ctl, bool down)
    {
        MsEv e = new MsEv(); e.tick = Environment.TickCount; e.dev = dev; e.ctl = ctl; e.down = down;
        bool finish = false;
        lock (msLock)
        {
            e.seq = ++msSeq; msEvents.Add(e); if (msEvents.Count > 80) msEvents.RemoveAt(0);
            msSeen[dev] = e.tick;
            if (!down && msBlocked.Contains(dev + "|" + ctl)) { msBlocked.Remove(dev + "|" + ctl); msUpPending[dev + "|" + ctl] = e.tick; finish = true; }
        }
        if (finish) { string d0 = dev, c0 = ctl; ThreadPool.QueueUserWorkItem(delegate { try { MsRelease(d0, c0); } catch { } }); }
    }
    static void MsRaw(IntPtr l)
    {
        uint hdr = (uint)(IntPtr.Size == 8 ? 24 : 16), size = 0;
        if (GetRawInputData(l, 0x10000003, IntPtr.Zero, ref size, hdr) != 0 || size == 0 || size > 2048) return;
        IntPtr buf = Marshal.AllocHGlobal((int)size);
        try
        {
            if (GetRawInputData(l, 0x10000003, buf, ref size, hdr) != size) return;
            if (Marshal.ReadInt32(buf, 0) == 1) { KbRawIn(buf, (int)hdr); return; }   // a keyboard report (Amit Keyboard)
            if (Marshal.ReadInt32(buf, 0) != 0) return;   // not a mouse
            string dev = MsDevName(Marshal.ReadIntPtr(buf, 8)); if (dev.Length == 0) return;
            msLastDev = dev; msLastTick = Environment.TickCount;
            int off = (int)hdr; int f = (ushort)Marshal.ReadInt16(buf, off + 4); short data = Marshal.ReadInt16(buf, off + 6);
            if ((f & 0x01) != 0) MsAdd(dev, "left", true);   if ((f & 0x02) != 0) MsAdd(dev, "left", false);
            if ((f & 0x04) != 0) MsAdd(dev, "right", true);  if ((f & 0x08) != 0) MsAdd(dev, "right", false);
            if ((f & 0x10) != 0) MsAdd(dev, "middle", true); if ((f & 0x20) != 0) MsAdd(dev, "middle", false);
            if ((f & 0x40) != 0) MsAdd(dev, "back", true);   if ((f & 0x80) != 0) MsAdd(dev, "back", false);
            if ((f & 0x100) != 0) MsAdd(dev, "forward", true); if ((f & 0x200) != 0) MsAdd(dev, "forward", false);
            if ((f & 0x400) != 0) MsAdd(dev, data > 0 ? "wheelup" : "wheeldown", true);
            if ((f & 0x800) != 0) MsAdd(dev, data > 0 ? "tiltr" : "tiltl", true);
        }
        finally { Marshal.FreeHGlobal(buf); }
    }

    // ---------- the hook asks: is this press from a mouse that has a set for it? ----------
    static MsSet MsActiveSet(MsDev d) { foreach (MsSet s in d.sets) if (s.id == d.active) return s; return d.sets.Count > 0 ? d.sets[0] : null; }
    static bool MsAnyMapped(string ctl)
    {
        lock (msLock)
        {
            if (!msMaster || MsSuspended()) return false;
            foreach (MsDev d in msDevs)
            {
                MsSet s = MsActiveSet(d); if (s == null) continue;
                MsAct a;
                if ((s.click.TryGetValue(ctl, out a) && a.type != "keep") || s.dbl.ContainsKey(ctl) || s.hold.ContainsKey(ctl)) return true;
            }
        }
        return false;
    }
    // returns the device name, "" when two mice pressed the same control together, null when nothing can be matched
    static string MsFindDev(string ctl, bool down)
    {
        for (int tries = 0; tries < 4; tries++)
        {
            int now = Environment.TickCount; string found = null; MsEv first = null; bool two = false;
            lock (msLock)
            {
                foreach (MsEv e in msEvents)
                {
                    if (e.used || e.ctl != ctl || e.down != down || now - e.tick > 25) continue;
                    if (first == null) { first = e; found = e.dev; } else if (e.dev != found) two = true;
                }
                if (two) return "";
                if (first != null) { first.used = true; return found; }
            }
            if (tries < 3) Thread.Sleep(1);
        }
        return null;
    }
    static MsDev MsDevByKey(string key) { lock (msLock) { foreach (MsDev d in msDevs) if (d.key == key) return d; } return null; }

    // called from the mouse hook for the side buttons, the wheel and the tilt; true = the press was taken and must not reach the program
    static bool MsHook(int msg, uint md)
    {
        string ctl; bool down = true, wheel = false; int delta = 0;
        if (msg == 0x20B || msg == 0x20C) { ctl = ((md >> 16) & 0xFFFF) == 1 ? "back" : "forward"; down = msg == 0x20B; }
        else if (msg == 0x201 || msg == 0x202) { ctl = "left"; down = msg == 0x201; }
        else if (msg == 0x204 || msg == 0x205) { ctl = "right"; down = msg == 0x204; }
        else if (msg == 0x207 || msg == 0x208) { ctl = "middle"; down = msg == 0x207; }
        else if (msg == 0x20A) { delta = (short)(md >> 16); ctl = delta > 0 ? "wheelup" : "wheeldown"; wheel = true; }
        else if (msg == 0x20E) { delta = (short)(md >> 16); ctl = delta > 0 ? "tiltr" : "tiltl"; wheel = true; }
        else return false;
        if (!wheel && !down)
        {
            // the end of a press we took: take it too, but ONLY when Windows' raw report says it came from the same mouse. If there is any doubt it passes through
            // (an "up" with no "down" is harmless; a button that never comes up is not).
            bool any; lock (msLock) { any = msBlocked.Count > 0 || msUpPending.Count > 0; }
            if (!any) return false;   // no press of ours is waiting to end: do not even look (the common case costs nothing)
            string devU = MsFindDev(ctl, false);
            if (String.IsNullOrEmpty(devU)) return false;
            lock (msLock)
            {
                string ku = devU + "|" + ctl; int t0;
                bool pend = msUpPending.TryGetValue(ku, out t0) && Environment.TickCount - t0 < 150;
                if (!msBlocked.Contains(ku) && !pend) return false;
                msUpPending.Remove(ku);
            }
            return true;
        }
        if (!MsAnyMapped(ctl)) return false;
        lock (msLock) { if (msUpPending.Count > 20) msUpPending.Clear(); }
        string dev = MsFindDev(ctl, down);
        if (dev == null || dev.Length == 0) { Log("Amit Mouse: " + ctl + " " + (down ? "down" : "up") + ": " + (dev == null ? "no raw report matched, left alone" : "two mice at once, left alone")); return false; }   // nobody can say which mouse: leave it alone
        MsDev d = MsDevByKey(dev); if (d == null) { Log("Amit Mouse: " + ctl + ": that mouse has no set, left alone"); return false; }
        MsSet s; lock (msLock) { s = MsActiveSet(d); } if (s == null) return false;
        MsAct ca = null; s.click.TryGetValue(ctl, out ca);
        bool hasDbl = s.dbl.ContainsKey(ctl), hasHold = s.hold.ContainsKey(ctl);
        if ((ca == null || ca.type == "keep") && !hasDbl && !hasHold) return false;
        if (wheel)
        {
            int now = Environment.TickCount, last; string wk = dev + "|" + ctl;
            lock (msLock) { if (!msLastWheel.TryGetValue(wk, out last)) last = now - 1000; msLastWheel[wk] = now; }
            if (now - last < 120) return true;   // one turn of the wheel makes several notches: act once
            MsAct wa = ca; ThreadPool.QueueUserWorkItem(delegate { MsDo(d, ctl, wa, delta); });
            return true;
        }
        string key = dev + "|" + ctl;
        lock (msLock) { msBlocked.Add(key); }
        MsPressDown(d, s, key, ctl, hasHold);
        return true;
    }
    static volatile string msWatch = null;
    static void MsMove(int x, int y)
    {
        string key = msWatch; if (key == null) return;
        MsPress p; lock (msLock) { if (!msPress.TryGetValue(key, out p)) { msWatch = null; return; } }
        if (!p.down) { msWatch = null; return; }
        int dx = x - p.sx, dy = y - p.sy;
        if (dx * dx + dy * dy < 36) return;   // less than about 6 pixels: still a hold, not a drag
        msWatch = null;
        if (p.held || p.passed) return;
        p.passed = true;
        try { if (p.ht != null) p.ht.Dispose(); } catch { }
        string ctl = key.Substring(key.LastIndexOf('|') + 1);
        lock (msLock) { msBlocked.Remove(key); }   // its release now goes through untouched
        ThreadPool.QueueUserWorkItem(delegate { try { INPUT[] a = new INPUT[] { Mouse(ctl == "left" ? 0x0002u : (ctl == "right" ? 0x0008u : 0x0020u), 0) }; SendInput(1, a, Marshal.SizeOf(typeof(INPUT))); } catch { } });
    }
    static void MsPressDown(MsDev d, MsSet s, string key, string ctl, bool hasHold)
    {
        MsPress p; lock (msLock) { if (!msPress.TryGetValue(key, out p)) { p = new MsPress(); msPress[key] = p; } }
        p.down = true; p.held = false; p.passed = false;
        if (ctl == "left" || ctl == "right" || ctl == "middle")
        {
            // a press that is held back must still allow a DRAG: if the pointer moves while it is down, the press is given to the program at once (see MsMove)
            POINT pt0; if (GetCursorPos(out pt0)) { p.sx = pt0.x; p.sy = pt0.y; msWatch = key; }
        }
        if (hasHold)
        {
            MsAct h = s.hold[ctl];
            p.ht = new System.Threading.Timer(delegate { p.held = true; MsDo(d, ctl, h, 0); }, null, h.holdMs, Timeout.Infinite);
        }
    }
    static void MsRelease(string key, string ctl)
    {
        string dev = key; MsPress p; MsDev d = MsDevByKey(dev); MsSet s = null;
        lock (msLock) { if (!msPress.TryGetValue(dev + "|" + ctl, out p)) return; if (d != null) s = MsActiveSet(d); }
        p.down = false; try { if (p.ht != null) p.ht.Dispose(); } catch { }
        if (p.held || d == null || s == null) return;
        MsAct ca = null; s.click.TryGetValue(ctl, out ca); MsAct da = null; s.dbl.TryGetValue(ctl, out da);
        if (da != null)
        {
            if (p.pend != null) { try { p.pend.Dispose(); } catch { } p.pend = null; MsDo(d, ctl, da, 0); }
            else p.pend = new System.Threading.Timer(delegate { p.pend = null; MsDo(d, ctl, ca, 0); }, null, d.dblMs, Timeout.Infinite);
        }
        else ThreadPool.QueueUserWorkItem(delegate { MsDo(d, ctl, ca, 0); });
    }

    // ---------- what an action does ----------
    static void MsDo(MsDev d, string ctl, MsAct a, int delta)
    {
        try
        {
            string t = a == null ? "keep" : a.type;
            Log("Amit Mouse: " + d.name + " " + ctl + " -> " + t + (a != null && a.value.Length > 0 ? " " + a.value : ""));
            if (t == "keep") MsReplay(ctl, delta);
            else if (t == "key") MsSendKeys(a.value);
            else if (t == "mouse") MsClick(a.value);
            else if (t == "set") MsSwitchSet(d, a.value);
            else if (t == "helper") MsRunHelper(a.value);
            // "none": nothing
        }
        catch (Exception ex) { Log("Amit Mouse: action failed: " + ex.Message); }
    }
    static void MsReplay(string ctl, int delta)
    {
        INPUT[] a;
        if (ctl == "left") a = new INPUT[] { Mouse(0x0002, 0), Mouse(0x0004, 0) };
        else if (ctl == "right") a = new INPUT[] { Mouse(0x0008, 0), Mouse(0x0010, 0) };
        else if (ctl == "middle") a = new INPUT[] { Mouse(0x0020, 0), Mouse(0x0040, 0) };
        else if (ctl == "back" || ctl == "forward") { uint x = ctl == "back" ? 1u : 2u; a = new INPUT[] { Mouse(0x0080, x), Mouse(0x0100, x) }; }
        else if (ctl == "wheelup" || ctl == "wheeldown") a = new INPUT[] { Mouse(0x0800, (uint)(delta == 0 ? (ctl == "wheelup" ? 120 : -120) : delta)) };
        else a = new INPUT[] { Mouse(0x1000, (uint)(delta == 0 ? (ctl == "tiltr" ? 120 : -120) : delta)) };
        SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));
    }
    static void MsClick(string what)
    {
        string w = (what ?? "").ToLowerInvariant(); INPUT[] a;
        if (w.StartsWith("left")) a = new INPUT[] { Mouse(0x0002, 0), Mouse(0x0004, 0) };
        else if (w.StartsWith("right")) a = new INPUT[] { Mouse(0x0008, 0), Mouse(0x0010, 0) };
        else if (w.StartsWith("middle")) a = new INPUT[] { Mouse(0x0020, 0), Mouse(0x0040, 0) };
        else if (w.StartsWith("back")) a = new INPUT[] { Mouse(0x0080, 1), Mouse(0x0100, 1) };
        else if (w.StartsWith("forward")) a = new INPUT[] { Mouse(0x0080, 2), Mouse(0x0100, 2) };
        else if (w.StartsWith("double")) a = new INPUT[] { Mouse(0x0002, 0), Mouse(0x0004, 0), Mouse(0x0002, 0), Mouse(0x0004, 0) };
        else return;
        SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));
    }
    static void MsSwitchSet(MsDev d, string setId)
    {
        MsSet hit = null; lock (msLock) { foreach (MsSet s in d.sets) if (s.id == setId) hit = s; if (hit != null) d.active = hit.id; }
        if (hit == null) return;
        MsSaveActive();
        try { ShowOverlay("Mouse " + d.name + ": set " + hit.num); HideOverlayLater(1500); } catch { }
    }
    static void MsRunHelper(string v)
    {
        string[] p = (v ?? "").Split(new char[] { '|' }, 2); if (p.Length < 2 || p[1].Length == 0) return;
        if (p[0] == "Menus") { OpenListedMenu(p[1]); return; }   // 1.98: the built-in group "Menus" = any menu in the Helper's own list (MenuList), opened by name; no bar button needed
        VoiceCand c = new VoiceCand(); c.Label = p[1]; c.Text = p[0] + "\t" + p[1]; c.Action = "barbutton";
        RunBarButton(c);
    }
    static void MsKeyDownUp(List<INPUT> l, ushort vk, bool ext, bool up)
    {
        INPUT i = new INPUT(); i.type = 1; i.u.ki.wVk = vk; i.u.ki.dwFlags = (up ? 2u : 0u) | (ext ? 1u : 0u); i.u.ki.dwExtraInfo = MARK; l.Add(i);
    }
    static void MsSendKeys(string combo)
    {
        if (String.IsNullOrEmpty(combo)) return;
        string[] parts = combo.Split(new string[] { " + " }, StringSplitOptions.None);
        List<ushort> mods = new List<ushort>(); ushort vk = 0; bool ext = false;
        foreach (string raw in parts)
        {
            string p = raw.Trim(); string lo = p.ToLowerInvariant();
            if (lo == "ctrl" || lo == "control") mods.Add(0x11); else if (lo == "alt") mods.Add(0x12); else if (lo == "shift") mods.Add(0x10); else if (lo == "win" || lo == "meta") mods.Add(0x5B);
            else if (lo == "enter") vk = 0x0D; else if (lo == "escape" || lo == "esc") vk = 0x1B; else if (lo == "tab") vk = 0x09; else if (lo == "backspace") vk = 0x08;
            else if (lo == "delete") { vk = 0x2E; ext = true; } else if (lo == "insert") { vk = 0x2D; ext = true; }
            else if (lo == "home") { vk = 0x24; ext = true; } else if (lo == "end") { vk = 0x23; ext = true; }
            else if (lo == "pageup") { vk = 0x21; ext = true; } else if (lo == "pagedown") { vk = 0x22; ext = true; }
            else if (lo == "arrowup") { vk = 0x26; ext = true; } else if (lo == "arrowdown") { vk = 0x28; ext = true; }
            else if (lo == "arrowleft") { vk = 0x25; ext = true; } else if (lo == "arrowright") { vk = 0x27; ext = true; }
            else if (lo == "space" || p == " ") vk = 0x20;
            else if (lo.Length >= 2 && lo[0] == 'f' && Char.IsDigit(lo[1])) { int n; if (Int32.TryParse(lo.Substring(1), out n) && n >= 1 && n <= 24) vk = (ushort)(0x70 + n - 1); }
            else if (p.Length == 1) { short r = VkKeyScan(p[0]); if (r != -1) vk = (ushort)(r & 0xFF); }
        }
        if (vk == 0 && mods.Count == 0) return;
        List<INPUT> l = new List<INPUT>();
        foreach (ushort m in mods) MsKeyDownUp(l, m, false, false);
        if (vk != 0) { MsKeyDownUp(l, vk, ext, false); MsKeyDownUp(l, vk, ext, true); }
        for (int i = mods.Count - 1; i >= 0; i--) MsKeyDownUp(l, mods[i], false, true);
        INPUT[] a = l.ToArray(); SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));
    }

    // ---------- what the page asks: which mouse, which control, just now ----------
    public static string MouseStatusJson(long since)
    {
        StringBuilder b = new StringBuilder("{\"ok\":true,\"raw\":" + (msRawOk ? "true" : "false") + ",\"error\":" + MsQ(msRawError) + ",\"master\":" + (msMaster ? "true" : "false") + ",\"suspended\":" + (MsSuspended() ? "true" : "false") + ",\"seq\":");
        lock (msLock)
        {
            b.Append(msSeq).Append(",\"lastDev\":" + MsQ(msLastDev) + ",\"lastAgeMs\":" + (Environment.TickCount - msLastTick) + ",\"devices\":[");
            bool first = true; int now = Environment.TickCount;
            foreach (KeyValuePair<string, int> kv in msSeen) { if (!first) b.Append(','); first = false; b.Append("{\"key\":" + MsQ(kv.Key) + ",\"ageMs\":" + (now - kv.Value) + "}"); }
            b.Append("],\"active\":{"); first = true;
            foreach (MsDev d in msDevs) { if (!first) b.Append(','); first = false; b.Append(MsQ(d.key) + ":" + MsQ(d.active)); }
            b.Append("},\"events\":[");
            first = true;
            foreach (MsEv e in msEvents) { if (e.seq <= since) continue; if (!first) b.Append(','); first = false; b.Append("{\"seq\":" + e.seq + ",\"dev\":" + MsQ(e.dev) + ",\"ctl\":" + MsQ(e.ctl) + ",\"down\":" + (e.down ? "true" : "false") + "}"); }
            b.Append("]}");
        }
        return b.ToString();
    }

    // =====================================================================================================
    //  AMIT KEYBOARD (Helper 1.88; Ryan and Robin, 2026-11-09). The same idea as Amit Mouse, with keys.
    //  Keyboards are told apart by Windows RAW INPUT (it names the device of every key but cannot block it); the low-level hook below can block a key but does not
    //  know the device. They are matched by a short look-back (about 25 ms), like the mouse. A key nobody can name passes through untouched.
    //  NOTHING is ever blocked unless this computer has a set that gives that key a job on that keyboard. SAFETY (never changed, whatever a set says):
    //  Ctrl, Alt, Shift, Windows and Esc pressed on their own; Ctrl+Alt+Shift+M (switches every set off AND puts every keyboard back on Set 1); Ctrl+Alt+Delete,
    //  Win+L, Alt+F4; and on the MAIN keyboard the typing keys of Set 1. Space held, then a number 1 to 9, switches to that numbered set in every set but Set 1.
    //  PRIVACY: the key hook never writes what is typed anywhere. Which key and which keyboard is only reported to the Amit Keyboard page while it is LEARNING
    //  (it asks every few seconds; after about six seconds of no asking nothing is recorded), and key actions are only logged in a short test.
    //  The setup comes from the Hub (Communications > Amit Keyboard) through /api/keyboard/sync and is kept in keyboard_config.json, so it works with no internet.
    // =====================================================================================================
    class KbAct { public string type = "keep", value = ""; public int holdMs = 500; }
    class KbSet
    {
        public string id = ""; public int num; public string label = ""; public bool spaceOn;
        public Dictionary<string, KbAct> click = new Dictionary<string, KbAct>();
        public Dictionary<string, KbAct> dbl = new Dictionary<string, KbAct>();
        public Dictionary<string, KbAct> hold = new Dictionary<string, KbAct>();
        public HashSet<string> bases = new HashSet<string>();      // keys that have a job of their own (alone, or held with Ctrl, Shift, Alt or Windows)
        public HashSet<string> starters = new HashSet<string>();   // keys that take part in a pair job: they wait a moment for a partner
    }
    class KbDev { public string key = "", name = ""; public bool primary, spaceNum = true, spaceIn1; public int dblMs = 300, spaceMs = 400; public string active = ""; public List<KbSet> sets = new List<KbSet>(); }
    class KbEv { public int tick; public string dev = "", code = ""; public bool down, used; }
    class KbLearnEv { public long seq; public string dev = "", code = ""; public bool down; }
    class KbPress
    {
        public string code = "", mods = ""; public int vk, scan, last, tick; public bool ext;
        public KbDev dev; public KbSet set; public KbAct click;
        public bool down = true, held, consumed, flushed, acted, second;
        public System.Threading.Timer ht;
    }

    static readonly object kbLock = new object();
    static List<KbDev> kbDevs = new List<KbDev>();
    static bool kbMaster = true, kbOn = false, kbVerbose = false, kbSuspendOn = false, kbRawOk = false;
    static int kbSuspendUntil, kbLearnUntil, kbTestUntil, kbLastTick, kbHookCount, kbRawCount;
    static string kbConfigPath = "", kbActivePath = "", kbLastDev = "", kbTestDev = "", kbRawError = "";
    static long kbSeq = 0;
    static List<KbEv> kbRing = new List<KbEv>();
    static List<KbLearnEv> kbLearn = new List<KbLearnEv>();
    static Dictionary<string, int> kbSeen = new Dictionary<string, int>();
    static Dictionary<string, KbPress> kbBlocked = new Dictionary<string, KbPress>();
    static Dictionary<string, System.Threading.Timer> kbDblWait = new Dictionary<string, System.Threading.Timer>();
    static KbPress kbPending = null;
    static IntPtr kbSetsHandle = IntPtr.Zero; static LowLevelProc kbSetsProc; static Thread kbHookThread; static Control kbHookCtl;
    static System.Collections.Concurrent.BlockingCollection<System.Action> kbQ = new System.Collections.Concurrent.BlockingCollection<System.Action>();
    static Thread kbWorker;
    static Dictionary<int, string> kbStd, kbExt;

    static bool KbSuspended() { return kbSuspendOn && unchecked(Environment.TickCount - kbSuspendUntil) < 0; }
    static bool KbTestActive() { return kbTestDev.Length > 0 && unchecked(Environment.TickCount - kbTestUntil) < 0; }
    static void KbEnqueue(System.Action a) { try { kbQ.Add(a); } catch { } }
    static void KbWorkerMain() { foreach (System.Action a in kbQ.GetConsumingEnumerable()) { try { a(); } catch (Exception ex) { Log("Amit Keyboard: action failed: " + ex.Message); } } }

    // ---------- the key names (the same names a browser gives: KeyA, Digit1, F5, NumpadEnter ...) ----------
    static void KbTables()
    {
        if (kbStd != null) return;
        Dictionary<int, string> s = new Dictionary<int, string>(); Dictionary<int, string> e = new Dictionary<int, string>();
        s[0x01] = "Escape"; string dg = "1234567890"; for (int i = 0; i < 10; i++) s[0x02 + i] = "Digit" + dg[i];
        s[0x0C] = "Minus"; s[0x0D] = "Equal"; s[0x0E] = "Backspace"; s[0x0F] = "Tab";
        string q = "QWERTYUIOP"; for (int i = 0; i < 10; i++) s[0x10 + i] = "Key" + q[i];
        s[0x1A] = "BracketLeft"; s[0x1B] = "BracketRight"; s[0x1C] = "Enter"; s[0x1D] = "ControlLeft";
        string a = "ASDFGHJKL"; for (int i = 0; i < 9; i++) s[0x1E + i] = "Key" + a[i];
        s[0x27] = "Semicolon"; s[0x28] = "Quote"; s[0x29] = "Backquote"; s[0x2A] = "ShiftLeft"; s[0x2B] = "Backslash";
        string z = "ZXCVBNM"; for (int i = 0; i < 7; i++) s[0x2C + i] = "Key" + z[i];
        s[0x33] = "Comma"; s[0x34] = "Period"; s[0x35] = "Slash"; s[0x36] = "ShiftRight"; s[0x37] = "NumpadMultiply"; s[0x38] = "AltLeft"; s[0x39] = "Space"; s[0x3A] = "CapsLock";
        for (int i = 0; i < 10; i++) s[0x3B + i] = "F" + (i + 1);
        s[0x45] = "NumLock"; s[0x46] = "ScrollLock";
        s[0x47] = "Numpad7"; s[0x48] = "Numpad8"; s[0x49] = "Numpad9"; s[0x4A] = "NumpadSubtract"; s[0x4B] = "Numpad4"; s[0x4C] = "Numpad5"; s[0x4D] = "Numpad6"; s[0x4E] = "NumpadAdd";
        s[0x4F] = "Numpad1"; s[0x50] = "Numpad2"; s[0x51] = "Numpad3"; s[0x52] = "Numpad0"; s[0x53] = "NumpadDecimal";
        s[0x56] = "IntlBackslash"; s[0x57] = "F11"; s[0x58] = "F12";
        for (int i = 0; i < 11; i++) s[0x64 + i] = "F" + (13 + i);   // F13 .. F23
        s[0x76] = "F24";
        e[0x1C] = "NumpadEnter"; e[0x1D] = "ControlRight"; e[0x35] = "NumpadDivide"; e[0x37] = "PrintScreen"; e[0x38] = "AltRight";
        e[0x47] = "Home"; e[0x48] = "ArrowUp"; e[0x49] = "PageUp"; e[0x4B] = "ArrowLeft"; e[0x4D] = "ArrowRight"; e[0x4F] = "End"; e[0x50] = "ArrowDown"; e[0x51] = "PageDown";
        e[0x52] = "Insert"; e[0x53] = "Delete"; e[0x5B] = "MetaLeft"; e[0x5C] = "MetaRight"; e[0x5D] = "ContextMenu"; e[0x5E] = "Power"; e[0x5F] = "Sleep"; e[0x63] = "WakeUp";
        kbExt = e; kbStd = s;
    }
    static string KbCodeOf(int vk, int scan, bool ext)
    {
        if (vk == 0xFF) return null;
        if (vk == 0x13) return "Pause";
        if (vk == 0x90) return "NumLock";
        if (vk >= 0xA6 && vk <= 0xB7)
        {
            switch (vk)
            {
                case 0xA6: return "BrowserBack"; case 0xA7: return "BrowserForward"; case 0xA8: return "BrowserRefresh"; case 0xA9: return "BrowserStop"; case 0xAA: return "BrowserSearch";
                case 0xAB: return "BrowserFavorites"; case 0xAC: return "BrowserHome"; case 0xAD: return "VolumeMute"; case 0xAE: return "VolumeDown"; case 0xAF: return "VolumeUp";
                case 0xB0: return "MediaTrackNext"; case 0xB1: return "MediaTrackPrevious"; case 0xB2: return "MediaStop"; case 0xB3: return "MediaPlayPause"; case 0xB4: return "LaunchMail";
                case 0xB5: return "MediaSelect"; case 0xB6: return "LaunchApp1"; case 0xB7: return "LaunchApp2";
            }
        }
        KbTables(); string c;
        if (ext) { if (scan == 0x2A || scan == 0x36) return null; if (kbExt.TryGetValue(scan, out c)) return c; }
        else if (kbStd.TryGetValue(scan, out c)) return c;
        return "Key:" + vk.ToString("X2");
    }
    static bool KbIsProt(string c)
    {
        switch (c) { case "ControlLeft": case "ControlRight": case "AltLeft": case "AltRight": case "ShiftLeft": case "ShiftRight": case "MetaLeft": case "MetaRight": case "Escape": case "Power": case "Sleep": case "WakeUp": return true; }
        return false;
    }
    static readonly System.Text.RegularExpressions.Regex kbTypingRx = new System.Text.RegularExpressions.Regex("^(Key[A-Z]|Digit\\d|Backquote|Minus|Equal|Bracket(Left|Right)|Backslash|Semicolon|Quote|Comma|Period|Slash|Space|Enter|Backspace|Tab)$");
    static string KbChord(string a, string b)
    {
        string x = a, y = b;
        if (b == "Space" || (a != "Space" && String.CompareOrdinal(b, a) < 0)) { x = b; y = a; }
        return x + "&" + y;
    }
    static string KbIdOf(string mods, string code) { return mods.Length == 0 ? code : mods + "|" + code; }
    static string KbModsNow()
    {
        string r = "";
        if ((GetAsyncKeyState(0x11) & 0x8000) != 0) r = "Ctrl";
        if ((GetAsyncKeyState(0x10) & 0x8000) != 0) r += (r.Length > 0 ? "+" : "") + "Shift";
        if ((GetAsyncKeyState(0x12) & 0x8000) != 0) r += (r.Length > 0 ? "+" : "") + "Alt";
        if ((GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0) r += (r.Length > 0 ? "+" : "") + "Win";
        return r;
    }
    static bool KbIsDigitKey(string c, out int n)
    {
        n = 0;
        if (c.Length == 6 && c.StartsWith("Digit") && c[5] >= '1' && c[5] <= '9') { n = c[5] - '0'; return true; }
        if (c.Length == 7 && c.StartsWith("Numpad") && c[6] >= '1' && c[6] <= '9') { n = c[6] - '0'; return true; }
        return false;
    }
    // what may never be given a job, whatever the page says (the page shows the same locks; this is the Helper's own guard)
    static bool KbControlOk(bool primary, int setNum, string id, bool spaceRuleOn)
    {
        int bar = id.IndexOf('|'); string mods = bar < 0 ? "" : id.Substring(0, bar), b = bar < 0 ? id : id.Substring(bar + 1);
        string[] parts = b.Split('&');
        foreach (string p in parts)
        {
            if (p.Length == 0 || KbIsProt(p)) return false;
            if (primary && setNum == 1 && kbTypingRx.IsMatch(p)) return false;
        }
        if (parts.Length > 2) return false;
        string m = "+" + mods + "+";
        bool ctrl = m.Contains("+Ctrl+"), alt = m.Contains("+Alt+"), shift = m.Contains("+Shift+"), win = m.Contains("+Win+");
        if (ctrl && alt && shift && b == "KeyM") return false;
        if (ctrl && alt && b == "Delete") return false;
        if (win && !ctrl && !alt && !shift && b == "KeyL") return false;
        if (alt && !ctrl && !shift && !win && b == "F4") return false;
        int dn; if (spaceRuleOn && parts.Length == 2 && parts[0] == "Space" && KbIsDigitKey(parts[1], out dn)) return false;
        return true;
    }

    // ---------- the setup ----------
    public static string KeyboardSync(string json) { return KbApply(json, false); }
    static KbSet KbActive(KbDev d) { foreach (KbSet s in d.sets) if (s.id == d.active) return s; return d.sets.Count > 0 ? d.sets[0] : null; }
    static string KbApply(string json, bool restoreActive)
    {
        try
        {
            Dictionary<string, object> root = MsJ.Parse(json) as Dictionary<string, object>;
            if (root == null) return "{\"ok\":false,\"error\":\"not a setup\"}";
            List<KbDev> nd = new List<KbDev>();
            foreach (object o in MsL(root, "devices"))
            {
                Dictionary<string, object> dv = o as Dictionary<string, object>; if (dv == null) continue;
                KbDev d = new KbDev(); d.key = MsS(dv, "device_key"); d.name = MsS(dv, "name"); d.primary = MsB(dv, "is_primary", false);
                Dictionary<string, object> st = MsD(dv, "settings");
                d.dblMs = Math.Max(150, Math.Min(800, MsI(st, "dbl", 300))); d.spaceMs = Math.Max(200, Math.Min(1500, MsI(st, "spaceMs", 400)));
                d.spaceNum = MsB(st, "spaceNum", true); d.spaceIn1 = MsB(st, "spaceIn1", false);
                int activeNum = MsI(st, "activeNum", 1);
                List<object> sl = MsL(dv, "sets"); bool several = sl.Count > 1;
                foreach (object so in sl)
                {
                    Dictionary<string, object> sd = so as Dictionary<string, object>; if (sd == null) continue;
                    KbSet s = new KbSet(); s.id = MsS(sd, "id"); s.num = MsI(sd, "num", 1); s.label = MsS(sd, "label");
                    s.spaceOn = several && d.spaceNum && (s.num != 1 || d.spaceIn1);
                    foreach (object ao in MsL(sd, "actions"))
                    {
                        Dictionary<string, object> ad = ao as Dictionary<string, object>; if (ad == null) continue;
                        KbAct a = new KbAct(); a.type = MsS(ad, "action_type"); a.value = MsS(ad, "action_value"); a.holdMs = Math.Max(200, Math.Min(3000, MsI(ad, "hold_ms", 500)));
                        string ctl = MsS(ad, "control_id"), slot = MsS(ad, "slot");
                        if (a.type == "key" && a.value.Trim().Length == 0) continue;
                        if (!KbControlOk(d.primary, s.num, ctl, s.spaceOn)) continue;
                        if (slot == "dbl") s.dbl[ctl] = a; else if (slot == "hold") s.hold[ctl] = a; else s.click[ctl] = a;
                        int bar = ctl.IndexOf('|'); string b = bar < 0 ? ctl : ctl.Substring(bar + 1);
                        if (b.IndexOf('&') > 0) { foreach (string pc in b.Split('&')) s.starters.Add(pc); }
                        else if (slot != "click" || a.type != "keep") s.bases.Add(b);
                    }
                    if (s.spaceOn) s.starters.Add("Space");
                    d.sets.Add(s);
                    if (s.num == activeNum) d.active = s.id;
                }
                if (d.active == "" && d.sets.Count > 0) d.active = d.sets[0].id;
                if (d.key.Length > 0 && d.sets.Count > 0) nd.Add(d);
            }
            bool master = MsB(root, "master", true);
            if (!restoreActive)
            {
                int susp = Math.Max(0, Math.Min(180, MsI(root, "suspendSeconds", 0))); kbSuspendOn = susp > 0; if (susp > 0) kbSuspendUntil = unchecked(Environment.TickCount + susp * 1000);
                string td = MsS(root, "testDevice"); int ts = Math.Max(0, Math.Min(120, MsI(root, "testSeconds", 0)));
                if (td.Length > 0 && ts > 0) { kbTestDev = td; kbTestUntil = unchecked(Environment.TickCount + ts * 1000); kbVerbose = MsB(root, "verbose", false); } else { kbTestDev = ""; kbVerbose = false; }
            }
            lock (kbLock) { kbDevs = nd; kbMaster = master; }
            kbOn = nd.Count > 0;
            try { File.WriteAllText(kbConfigPath, json, new UTF8Encoding(false)); } catch { }
            if (restoreActive) KbLoadActive();
            if (kbOn) KbEnsureHook();
            Log("Amit Keyboard: setup received (" + nd.Count + " keyboards, master " + (master ? "on" : "off") + ")");
            return "{\"ok\":true,\"keyboards\":" + nd.Count + "}";
        }
        catch (Exception ex) { Log("Amit Keyboard: setup not read: " + ex.Message); return "{\"ok\":false,\"error\":\"could not read the setup\"}"; }
    }
    static void KbSaveActive()
    {
        try
        {
            StringBuilder b = new StringBuilder();
            lock (kbLock) { foreach (KbDev d in kbDevs) b.AppendLine(d.key + "\t" + d.active); }
            File.WriteAllText(kbActivePath, b.ToString(), new UTF8Encoding(false));
        }
        catch { }
    }
    static void KbLoadActive()
    {
        try
        {
            if (!File.Exists(kbActivePath)) return;
            lock (kbLock)
            {
                foreach (string line in File.ReadAllLines(kbActivePath, Encoding.UTF8))
                {
                    string[] p = line.Split('\t'); if (p.Length < 2) continue;
                    foreach (KbDev d in kbDevs) if (d.key == p[0]) foreach (KbSet s in d.sets) if (s.id == p[1]) d.active = s.id;
                }
            }
        }
        catch { }
    }
    // the emergency switch (Ctrl+Alt+Shift+M) also puts every keyboard back on its Set 1, so nobody is left in a scrambled set
    static void KbEmergency(bool nowOn)
    {
        lock (kbLock)
        {
            kbMaster = nowOn;
            if (!nowOn)
            {
                foreach (KbDev d in kbDevs) { KbSet first = null; foreach (KbSet s in d.sets) if (first == null || s.num < first.num) first = s; if (first != null) d.active = first.id; }
                kbPending = null;
            }
        }
        if (!nowOn) KbSaveActive();
        SaveMasterTo(kbConfigPath, nowOn);
    }
    static void KeyboardSetsStart(string home)
    {
        kbSink = null;   // (the test seam is off in the real program)
        kbConfigPath = Path.Combine(home, "keyboard_config.json"); kbActivePath = Path.Combine(home, "keyboard_active.txt");
        KbTables();
        kbWorker = new Thread(KbWorkerMain); kbWorker.IsBackground = true; kbWorker.Start();
        try { if (File.Exists(kbConfigPath)) KbApply(File.ReadAllText(kbConfigPath, Encoding.UTF8), true); } catch { }
        kbWdTimer = new System.Threading.Timer(delegate { KbWatchdog(); }, null, 9000, 4000);
    }
    static System.Threading.Timer kbWdTimer;
    static void KbEnsureHook()
    {
        if (kbHookThread != null) return;
        kbHookThread = new Thread(delegate ()
        {
            try
            {
                kbHookCtl = new Control(); IntPtr h0 = kbHookCtl.Handle;
                kbSetsProc = new LowLevelProc(KbSetsCb);
                kbSetsHandle = SetWindowsHookEx(13, kbSetsProc, GetModuleHandle(null), 0);
                if (kbSetsHandle == IntPtr.Zero) Log("Amit Keyboard: could not watch the keyboard (error " + Marshal.GetLastWin32Error() + ")");
                Application.Run();
            }
            catch (Exception ex) { Log("Amit Keyboard: hook thread: " + ex.Message); }
        });
        kbHookThread.IsBackground = true; kbHookThread.SetApartmentState(ApartmentState.STA); kbHookThread.Start();
    }
    // Windows drops a low-level hook that is ever too slow, WITHOUT saying so. Raw input keeps arriving, the hook goes quiet: put it back (called every few seconds)
    static int kbWdRaw, kbWdHook;
    static void KbWatchdog()
    {
        try
        {
            if (!kbOn || kbHookCtl == null || !kbHookCtl.IsHandleCreated) return;
            int raw = kbRawCount, hk = kbHookCount;
            bool rawMoved = raw - kbWdRaw > 4, hookMoved = hk != kbWdHook;
            kbWdRaw = raw; kbWdHook = hk;
            if (rawMoved && !hookMoved)
            {
                Log("Amit Keyboard: the key hook stopped answering: putting it back");
                kbHookCtl.BeginInvoke(new System.Action(delegate ()
                {
                    try { if (kbSetsHandle != IntPtr.Zero) UnhookWindowsHookEx(kbSetsHandle); } catch { }
                    kbSetsHandle = SetWindowsHookEx(13, kbSetsProc, GetModuleHandle(null), 0);
                }));
            }
        }
        catch { }
    }

    // ---------- raw input: which keyboard did this ----------
    static void KbRawIn(IntPtr buf, int hdr)
    {
        string dev = MsDevName(Marshal.ReadIntPtr(buf, 8)); if (dev.Length == 0) return;
        int off = hdr; int make = (ushort)Marshal.ReadInt16(buf, off); int flg = (ushort)Marshal.ReadInt16(buf, off + 2); int vk = (ushort)Marshal.ReadInt16(buf, off + 6);
        string code = KbCodeOf(vk, make, (flg & 2) != 0); if (code == null) return;
        bool down = (flg & 1) == 0; int now = Environment.TickCount;
        kbRawCount++;
        lock (kbLock)
        {
            KbEv e = new KbEv(); e.tick = now; e.dev = dev; e.code = code; e.down = down; kbRing.Add(e);
            for (int i = kbRing.Count - 1; i >= 0; i--) if (now - kbRing[i].tick > 500 || kbRing.Count > 60) kbRing.RemoveAt(i);
            kbSeen[dev] = now; kbLastDev = dev; kbLastTick = now;
            if (unchecked(now - kbLearnUntil) < 0) KbAddLearn(dev, code, down);
        }
    }
    // one learn event per key press: the raw copy and the hook's copy of the same press (within 15 ms) count once
    static Dictionary<string, int> kbLearnDup = new Dictionary<string, int>();
    static void KbAddLearn(string dev, string code, bool down)
    {
        int now = Environment.TickCount;
        lock (kbLock)
        {
            string k = code + (down ? "v" : "^"); int t;
            if (kbLearnDup.TryGetValue(k, out t) && unchecked(now - t) >= 0 && unchecked(now - t) < 15) return;
            kbLearnDup[k] = now;
            KbLearnEv le = new KbLearnEv(); le.seq = ++kbSeq; le.dev = dev; le.code = code; le.down = down; kbLearn.Add(le);
            if (kbLearn.Count > 120) kbLearn.RemoveAt(0);
        }
    }
    // the keyboard behind this key: its name, "" when two keyboards pressed it together, null when nothing can be matched
    static string KbFindDev(string code, bool down, bool injected)
    {
        for (int tries = 0; tries < 4; tries++)
        {
            int now = Environment.TickCount; string found = null; KbEv first = null; bool two = false;
            lock (kbLock)
            {
                foreach (KbEv e in kbRing)
                {
                    if (e.used || e.code != code || e.down != down || now - e.tick > 25) continue;
                    if (first == null) { first = e; found = e.dev; } else if (e.dev != found) two = true;
                }
                if (two) return "";
                if (first != null) { first.used = true; return found; }
            }
            if (tries < 3) Thread.Sleep(1);
        }
        if (injected && KbTestActive()) return kbTestDev;   // only inside a short test that asked for it: a program-made key is named as the test keyboard
        return null;
    }

    // ---------- the hook ----------
    // While the Amit Keyboard page is learning keys and is the window in front, the function keys F1 to F24 are kept from the program in front
    // (so F5 does not refresh the page, F2 does not rename, F11 does not go full screen). The page asks every 800 ms (swallow=1); it stops about 2 s after the page stops asking.
    static int kbSwallowUntil;
    static bool KbSwallowing() { return unchecked(Environment.TickCount - kbSwallowUntil) < 0; }
    // the Keyboard page sits inside the Hub page in a browser; the keys are kept only while a browser window is the one in front (never in another program)
    static bool KbBrowserInFront() { string n = ProcessNameOf(GetForegroundWindow()); return n == "msedge" || n == "chrome" || n == "firefox" || n == "brave" || n == "opera" || n == "vivaldi"; }
    static IntPtr KbSetsCb(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                int vkS = Marshal.ReadInt32(lParam, 0);
                if (vkS >= 0x70 && vkS <= 0x87 && KbSwallowing() && KbBrowserInFront() && Marshal.ReadIntPtr(lParam, 16) != MARK)
                {
                    kbHookCount++;
                    // the key is kept from the program in front, but the page must still hear it (Windows may stop sending the raw copy of a key the hook takes): record it here, once (KbAddLearn drops the raw copy if both arrive)
                    try
                    {
                        int msgS = wParam.ToInt32(); bool downS = (msgS == 0x100 || msgS == 0x104);
                        string codeS = KbCodeOf(vkS, Marshal.ReadInt32(lParam, 4), (Marshal.ReadInt32(lParam, 8) & 1) != 0);
                        if (codeS != null && unchecked(Environment.TickCount - kbLearnUntil) < 0)
                        {
                            string devS = KbFindDev(codeS, downS, false);
                            if (string.IsNullOrEmpty(devS)) devS = kbLastDev;
                            if (!string.IsNullOrEmpty(devS)) KbAddLearn(devS, codeS, downS);
                        }
                    }
                    catch { }
                    return (IntPtr)1;
                }
                kbHookCount++;
                if (kbOn)
                {
                    IntPtr extra = Marshal.ReadIntPtr(lParam, 16);
                    if (extra != MARK)
                    {
                        int msg = wParam.ToInt32();
                        if (KbHook(Marshal.ReadInt32(lParam, 0), Marshal.ReadInt32(lParam, 4), Marshal.ReadInt32(lParam, 8), msg == 0x100 || msg == 0x104)) return (IntPtr)1;
                    }
                }
            }
        }
        catch { }
        return CallNextHookEx(kbSetsHandle, nCode, wParam, lParam);
    }
    static bool KbHook(int vk, int scan, int fl, bool down)
    {
        string code = KbCodeOf(vk, scan, (fl & 1) != 0); if (code == null) return false;
        int now = Environment.TickCount; bool injected = (fl & 0x10) != 0;
        if (!down)
        {
            KbPress up;
            lock (kbLock) { if (!kbBlocked.TryGetValue(code, out up)) return false; kbBlocked.Remove(code); }
            KbRelease(up);
            return true;   // the end of a key we took is always taken, so no key is ever left pressed
        }
        KbPress rep = null;
        lock (kbLock)
        {
            if (kbBlocked.TryGetValue(code, out rep))
            {
                if (unchecked(now - rep.last) < 1200) rep.last = now; else { kbBlocked.Remove(code); rep = null; }   // a key whose release was lost is forgotten after a moment
            }
        }
        if (rep != null) { KbRepeat(rep); return true; }
        if (!kbMaster || KbSuspended() || KbIsProt(code)) return false;
        string mods = KbModsNow();
        // Windows keeps a few for itself, and the emergency switch must always get through
        if (code == "Delete" && mods.Contains("Ctrl") && mods.Contains("Alt")) return false;
        if (code == "KeyM" && mods == "Ctrl+Shift+Alt") return false;
        string devOfThis = null; bool devKnown = false;
        KbPress pend; lock (kbLock) { pend = kbPending; }
        bool flushedNow = false;
        if (pend != null && pend.down && !pend.consumed && !pend.flushed && pend.code != code)
        {
            string cid = KbChord(pend.code, code), jid = KbIdOf(mods, cid);
            int bn = 0; bool builtin = pend.code == "Space" && pend.set != null && pend.set.spaceOn && KbIsDigitKey(code, out bn) && unchecked(now - pend.tick) >= pend.dev.spaceMs;
            KbAct pa = null; bool hasJob = pend.set != null && pend.set.click.TryGetValue(jid, out pa) && pa.type != "keep";
            if (builtin || hasJob)
            {
                if (!devKnown) { devOfThis = KbFindDev(code, true, injected); devKnown = true; }
                if (devOfThis != null && devOfThis == pend.dev.key)
                {
                    pend.consumed = true; try { if (pend.ht != null) pend.ht.Dispose(); } catch { }
                    KbPress sec = new KbPress(); sec.code = code; sec.second = true; sec.last = now;
                    lock (kbLock) { kbPending = null; kbBlocked[code] = sec; }
                    KbDev pd = pend.dev; KbPress pp = pend; KbAct fa = pa; int fn = bn; bool bi = builtin;
                    KbEnqueue(delegate () { if (bi) KbSwitchNum(pd, fn); else KbRunAct(pp, fa); });
                    return true;
                }
            }
            KbFlush(pend); flushedNow = true;   // not a partner: the key that was waiting goes first, so the typing stays in order
        }
        // does any keyboard have something for this key right now?
        KbDev dv = null; KbSet st = null;
        lock (kbLock)
        {
            if (!devKnown)
            {
                bool any = false;
                foreach (KbDev d in kbDevs) { KbSet s = KbActive(d); if (s != null && (s.bases.Contains(code) || s.starters.Contains(code))) any = true; }
                if (!any) { if (!flushedNow) return false; }
            }
        }
        if (!devKnown) { devOfThis = KbFindDev(code, true, injected); devKnown = true; }
        if (!String.IsNullOrEmpty(devOfThis))
            lock (kbLock) { foreach (KbDev d in kbDevs) if (d.key == devOfThis) { dv = d; st = KbActive(d); } }
        KbAct ca = null, da = null, ha = null; bool starter = false;
        if (st != null)
        {
            string id = KbIdOf(mods, code);
            st.click.TryGetValue(id, out ca); st.dbl.TryGetValue(id, out da); st.hold.TryGetValue(id, out ha);
            starter = st.starters.Contains(code);
        }
        bool own = (ca != null && ca.type != "keep") || da != null || ha != null;
        KbPress p = new KbPress(); p.code = code; p.vk = vk; p.scan = scan; p.ext = (fl & 1) != 0; p.mods = mods; p.last = now; p.tick = now; p.dev = dv; p.set = st; p.click = ca;
        if (st == null || (!own && !starter))
        {
            if (!flushedNow) return false;
            // a key was waiting and has just been let through: this one follows it, in order, instead of racing past it
            p.flushed = true; lock (kbLock) { kbBlocked[code] = p; }
            KbEnqueue(delegate () { KbReplayKey(p); });
            return true;
        }
        lock (kbLock) { kbBlocked[code] = p; if (starter) kbPending = p; }
        if (ha != null) { KbAct hh = ha; p.ht = new System.Threading.Timer(delegate { KbHoldFired(p, hh); }, null, ha.holdMs, Timeout.Infinite); }
        if (!(starter || da != null || ha != null)) { p.acted = true; KbAct ac = ca; KbEnqueue(delegate () { KbRunAct(p, ac); }); }
        return true;
    }
    static void KbFlush(KbPress p)
    {
        p.flushed = true; try { if (p.ht != null) p.ht.Dispose(); } catch { }
        lock (kbLock) { if (kbPending == p) kbPending = null; }
        KbEnqueue(delegate () { KbReplayKey(p); });
    }
    static void KbHoldFired(KbPress p, KbAct a)
    {
        if (p.consumed || p.flushed || !p.down) return;
        p.held = true; lock (kbLock) { if (kbPending == p) kbPending = null; }
        KbEnqueue(delegate () { KbRunAct(p, a); });
    }
    static void KbRepeat(KbPress p)
    {
        if (p.second || p.consumed || p.held || p.flushed || !p.acted) return;
        if (p.click != null && p.click.type == "key") { KbAct a = p.click; KbEnqueue(delegate () { KbRunAct(p, a); }); }   // a key that only sends keys keeps repeating while held
    }
    static void KbRelease(KbPress p)
    {
        p.down = false; try { if (p.ht != null) p.ht.Dispose(); } catch { }
        lock (kbLock) { if (kbPending == p) kbPending = null; }
        if (p.second || p.acted || p.consumed || p.held || p.flushed) return;
        KbAct da = null; if (p.set != null) p.set.dbl.TryGetValue(KbIdOf(p.mods, p.code), out da);
        if (da != null)
        {
            System.Threading.Timer t; lock (kbLock) { if (!kbDblWait.TryGetValue(p.code, out t)) t = null; else kbDblWait.Remove(p.code); }
            if (t != null) { try { t.Dispose(); } catch { } KbAct d2 = da; KbEnqueue(delegate () { KbRunAct(p, d2); }); }
            else
            {
                System.Threading.Timer nt = null;
                nt = new System.Threading.Timer(delegate { lock (kbLock) { kbDblWait.Remove(p.code); } KbAct c2 = p.click; KbEnqueue(delegate () { KbRunAct(p, c2); }); }, null, p.dev != null ? p.dev.dblMs : 300, Timeout.Infinite);
                lock (kbLock) { kbDblWait[p.code] = nt; }
            }
        }
        else { KbAct c3 = p.click; KbEnqueue(delegate () { KbRunAct(p, c3); }); }
    }

    // ---------- what a job does ----------
    static void KbRunAct(KbPress p, KbAct a)
    {
        string t = a == null ? "keep" : a.type;
        if (kbVerbose) Log("Amit Keyboard (test): " + (p.dev != null ? p.dev.name : "?") + " " + p.code + " -> " + t + (a != null && a.value.Length > 0 ? " " + a.value : ""));
        if (t == "keep") KbReplayKey(p);
        else if (t == "key") KbSendKeys(a.value);
        else if (t == "helper") { if (kbSink != null) kbSink("helper " + a.value); else MsRunHelper(a.value); }
        else if (t == "set")
        {
            string[] v = a.value.Split(new char[] { '|' }, 2);
            if (v.Length > 1 && v[1].Length > 0) KbSendKeys(v[1]);   // "send keys, then switch set"
            if (p.dev != null) KbSwitchSet(p.dev, v[0]);
        }
        // "none": nothing
    }
    static void KbKeyEvt(List<INPUT> l, ushort vk, ushort scan, bool ext, bool up)
    {
        INPUT i = new INPUT(); i.type = 1; i.u.ki.wVk = vk; i.u.ki.wScan = scan; i.u.ki.dwFlags = (up ? 2u : 0u) | (ext ? 1u : 0u); i.u.ki.dwExtraInfo = MARK; l.Add(i);
    }
    static System.Action<string> kbSink;   // a test only: when set, nothing is sent to Windows; what would have been done is passed here instead
    static void KbReplayKey(KbPress p)
    {
        if (kbSink != null) { kbSink("replay " + p.code); return; }
        List<INPUT> l = new List<INPUT>(); KbKeyEvt(l, (ushort)p.vk, (ushort)p.scan, p.ext, false); KbKeyEvt(l, (ushort)p.vk, (ushort)p.scan, p.ext, true);
        INPUT[] a = l.ToArray(); SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));
    }
    static void KbSwitchSet(KbDev d, string setId)
    {
        KbSet hit = null; lock (kbLock) { foreach (KbSet s in d.sets) if (s.id == setId) hit = s; if (hit != null) d.active = hit.id; }
        if (hit == null) return;
        KbSaveActive(); Log("Amit Keyboard: " + d.name + " switched to set " + hit.num);
        if (kbSink != null) { kbSink("set " + d.name + " " + hit.num); return; }
        try { ShowOverlay("Keyboard " + d.name + ": set " + hit.num + (hit.label.Length > 0 ? " - " + hit.label : "")); HideOverlayLater(1500); } catch { }
    }
    static void KbSwitchNum(KbDev d, int n)
    {
        KbSet hit = null; lock (kbLock) { foreach (KbSet s in d.sets) if (s.num == n) hit = s; }
        if (hit == null) { try { ShowOverlay("Keyboard " + d.name + " has no set " + n); HideOverlayLater(1500); } catch { } return; }
        KbSwitchSet(d, hit.id);
    }
    static void KbSendKeys(string combo)
    {
        if (String.IsNullOrEmpty(combo)) return;
        if (kbSink != null) { kbSink("send " + combo); return; }
        List<string> parts = new List<string>(); string c = combo;
        if (c == "+") parts.Add("+");
        else
        {
            bool endPlus = c.EndsWith("++"); if (endPlus) c = c.Substring(0, c.Length - 2);
            foreach (string x in c.Split(new char[] { '+' })) { string y = x.Trim(); if (y.Length > 0 || c.Length == 0) parts.Add(y); }
            if (endPlus) parts.Add("+");
        }
        List<ushort> mods = new List<ushort>(); ushort vk = 0; bool ext = false; bool needShift = false;
        foreach (string raw in parts)
        {
            string p = raw; string lo = p.ToLowerInvariant();
            if (lo == "ctrl" || lo == "control") { if (!mods.Contains(0x11)) mods.Add(0x11); }
            else if (lo == "alt") { if (!mods.Contains(0x12)) mods.Add(0x12); }
            else if (lo == "shift") { if (!mods.Contains(0x10)) mods.Add(0x10); }
            else if (lo == "win" || lo == "meta" || lo == "windows") { if (!mods.Contains(0x5B)) mods.Add(0x5B); }
            else if (lo == "enter") vk = 0x0D; else if (lo == "escape" || lo == "esc") vk = 0x1B; else if (lo == "tab") vk = 0x09; else if (lo == "backspace") vk = 0x08;
            else if (lo == "delete" || lo == "del") { vk = 0x2E; ext = true; } else if (lo == "insert") { vk = 0x2D; ext = true; }
            else if (lo == "home") { vk = 0x24; ext = true; } else if (lo == "end") { vk = 0x23; ext = true; }
            else if (lo == "pageup") { vk = 0x21; ext = true; } else if (lo == "pagedown") { vk = 0x22; ext = true; }
            else if (lo == "arrowup") { vk = 0x26; ext = true; } else if (lo == "arrowdown") { vk = 0x28; ext = true; }
            else if (lo == "arrowleft") { vk = 0x25; ext = true; } else if (lo == "arrowright") { vk = 0x27; ext = true; }
            else if (lo == "space" || p == " ") vk = 0x20;
            else if (lo == "capslock") vk = 0x14; else if (lo == "printscreen") { vk = 0x2C; ext = true; } else if (lo == "contextmenu") { vk = 0x5D; ext = true; }
            else if (lo == "audiovolumemute" || lo == "volumemute") vk = 0xAD; else if (lo == "audiovolumedown" || lo == "volumedown") vk = 0xAE; else if (lo == "audiovolumeup" || lo == "volumeup") vk = 0xAF;
            else if (lo == "mediatracknext") vk = 0xB0; else if (lo == "mediatrackprevious") vk = 0xB1; else if (lo == "mediastop") vk = 0xB2; else if (lo == "mediaplaypause") vk = 0xB3;
            else if (lo.Length >= 2 && lo[0] == 'f' && Char.IsDigit(lo[1])) { int n; if (Int32.TryParse(lo.Substring(1), out n) && n >= 1 && n <= 24) vk = (ushort)(0x70 + n - 1); }
            else if (p.Length == 1) { short r = VkKeyScan(p[0]); if (r != -1) { vk = (ushort)(r & 0xFF); if (((r >> 8) & 1) != 0) needShift = true; } }
        }
        if (vk == 0 && mods.Count == 0) return;
        if (needShift && !mods.Contains(0x10) && !mods.Contains(0x11) && !mods.Contains(0x12) && !mods.Contains(0x5B)) mods.Add(0x10);   // a capital or a # needs Shift; with Ctrl, Alt or Windows the letter is the key itself (Ctrl+S)
        List<INPUT> l = new List<INPUT>();
        foreach (ushort m in mods) MsKeyDownUp(l, m, false, false);
        if (vk != 0) { MsKeyDownUp(l, vk, ext, false); MsKeyDownUp(l, vk, ext, true); }
        for (int i = mods.Count - 1; i >= 0; i--) MsKeyDownUp(l, mods[i], false, true);
        INPUT[] a = l.ToArray(); SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT)));
    }
    static KbDev KbDevByKey(string key) { lock (kbLock) { foreach (KbDev d in kbDevs) if (d.key == key) return d; } return null; }

    // ---------- what the page asks: the keyboards and (only while it is learning) which key on which keyboard ----------
    public static string KeyboardStatusJson(long since, bool learn) { return KeyboardStatusJson(since, learn, false); }
    public static string KeyboardStatusJson(long since, bool learn, bool swallow)
    {
        if (learn) kbLearnUntil = unchecked(Environment.TickCount + 6000);
        if (swallow) { kbSwallowUntil = unchecked(Environment.TickCount + 2000); KbEnsureHook(); }
        StringBuilder b = new StringBuilder("{\"ok\":true,\"raw\":" + (kbRawOk ? "true" : "false") + ",\"hook\":" + (kbSetsHandle != IntPtr.Zero ? "true" : "false") + ",\"error\":" + MsQ(kbRawError) + ",\"master\":" + (kbMaster ? "true" : "false") + ",\"suspended\":" + (KbSuspended() ? "true" : "false") + ",\"seq\":");
        lock (kbLock)
        {
            b.Append(kbSeq).Append(",\"lastDev\":" + MsQ(kbLastDev) + ",\"lastAgeMs\":" + (Environment.TickCount - kbLastTick) + ",\"devices\":[");
            bool first = true; int now = Environment.TickCount;
            foreach (KeyValuePair<string, int> kv in kbSeen) { if (!first) b.Append(','); first = false; b.Append("{\"key\":" + MsQ(kv.Key) + ",\"ageMs\":" + (now - kv.Value) + "}"); }
            b.Append("],\"active\":{"); first = true;
            foreach (KbDev d in kbDevs) { if (!first) b.Append(','); first = false; b.Append(MsQ(d.key) + ":" + MsQ(d.active)); }
            b.Append("},\"events\":["); first = true;
            if (learn) foreach (KbLearnEv e in kbLearn) { if (e.seq <= since) continue; if (!first) b.Append(','); first = false; b.Append("{\"seq\":" + e.seq + ",\"dev\":" + MsQ(e.dev) + ",\"code\":" + MsQ(e.code) + ",\"down\":" + (e.down ? "true" : "false") + "}"); }
            b.Append("]}");
        }
        return b.ToString();
    }

    // =====================================================================================================
    //  The hook. Keep it quick: it runs on the mouse's own path and Windows drops a slow hook.
    // =====================================================================================================
    static IntPtr HookCb(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            lastHookTick = Environment.TickCount;
            if (nCode >= 0 && enabled)
            {
                int msg = wParam.ToInt32();
                if (msg == 0x200)   // mouse move: only matters while a press is waiting to become a hold
                {
                    int mx = Marshal.ReadInt32(lParam, 0), my = Marshal.ReadInt32(lParam, 4);
                    HookToScaled(ref mx, ref my);   // real pixels -> the scaled pixels the windows use (mixed-scaling screens)
                    if (msWatch != null) MsMove(mx, my);   // Amit Mouse: a held-back press turns into a drag
                    if (state == ST_PENDING) { if (OnMove(mx, my)) { } }
                    else if (state == ST_MENU) MenuMove(mx, my);
                }
                else if (msg == 0x20A)   // v1.63: the wheel, only while Voice is listening (the Voice menu)
                {
                    // 2.58: while the Aurora ring is open the wheel steps through the person's saved Auroras; the page underneath does not scroll
                    if (state == ST_MENU && menuReady && !welcomeRingActive && !vmOpen && Marshal.ReadIntPtr(lParam, IntPtr.Size == 8 ? 24 : 20) != MARK)
                    {
                        RingWheel((short)(((uint)Marshal.ReadInt32(lParam, 8)) >> 16));
                        return (IntPtr)1;
                    }
                    if (vmOpen || vmOpening || (state == ST_LISTEN && voiceMode))   // v1.85: a wheel turn while Voice is listening opens the menu (Ryan, 2026-11-08); it also moves inside a menu that is already open
                    {
                        IntPtr extraW = Marshal.ReadIntPtr(lParam, IntPtr.Size == 8 ? 24 : 20);
                        if (extraW != MARK)
                        {
                            int wdelta = (short)(((uint)Marshal.ReadInt32(lParam, 8)) >> 16);
                            int wx = Marshal.ReadInt32(lParam, 0), wy = Marshal.ReadInt32(lParam, 4);
                            HookToScaled(ref wx, ref wy);
                            if (VoiceWheel(wdelta, wx, wy)) return (IntPtr)1;
                        }
                    }
                    if (msOn)   // Amit Mouse (1.71): a wheel turn from a mouse that has a set for it
                    {
                        IntPtr exM = Marshal.ReadIntPtr(lParam, IntPtr.Size == 8 ? 24 : 20);
                        if (exM != MARK && MsHook(msg, (uint)Marshal.ReadInt32(lParam, 8))) return (IntPtr)1;
                    }
                }
                else if (msg == 0x20E)   // v1.71: the wheel tilt, only for Amit Mouse
                {
                    if (msOn)
                    {
                        IntPtr exT = Marshal.ReadIntPtr(lParam, IntPtr.Size == 8 ? 24 : 20);
                        if (exT != MARK && MsHook(msg, (uint)Marshal.ReadInt32(lParam, 8))) return (IntPtr)1;
                    }
                }
                else if (msg == 0x201 || msg == 0x202 || msg == 0x204 || msg == 0x205 || msg == 0x207 || msg == 0x208 || msg == 0x20B || msg == 0x20C)
                {
                    IntPtr extra = Marshal.ReadIntPtr(lParam, IntPtr.Size == 8 ? 24 : 20);
                    if (extra != MARK)
                    {
                        int x = Marshal.ReadInt32(lParam, 0), y = Marshal.ReadInt32(lParam, 4);
                        HookToScaled(ref x, ref y);   // real pixels -> scaled pixels (mixed-scaling screens)
                        uint md = (uint)Marshal.ReadInt32(lParam, 8);
                        if (msOn && (msg == 0x20B || msg == 0x20C || msg == 0x201 || msg == 0x202 || msg == 0x204 || msg == 0x205 || msg == 0x207 || msg == 0x208) && MsHook(msg, md)) return (IntPtr)1;   // a side button, or the left/right button of a NON-primary mouse, that has a set
                        if (HandleButton(msg, md, x, y)) return (IntPtr)1;
                    }
                }
            }
        }
        catch { }
        return CallNextHookEx(hookHandle, nCode, wParam, lParam);
    }

    // Windows removes a low-level mouse hook WITHOUT TELLING the program if the hook is ever too slow to answer. Then holding the button does
    // nothing and a right click behaves normally (seen in real use: dictation worked, then stopped, with nothing in the log). Every call of the
    // hook is timestamped. If the pointer has moved since the last check but the hook was not called at all, the hook is gone: put it back.
    static void HookWatchdog()
    {
        try
        {
            DpiRefresh();   // a monitor plugged in, switched on or rescaled changes the real/scaled map
            if (!enabled) return;
            POINT p;
            if (!GetCursorPos(out p)) return;
            int tick = lastHookTick;
            bool moved = p.x != prevX || p.y != prevY;
            bool hookSilent = tick == prevTick;
            prevX = p.x; prevY = p.y; prevTick = tick;
            if (moved && hookSilent && (DateTime.UtcNow - lastHookRestart).TotalSeconds > 8)
            {
                Log("Mouse hook stopped answering (the pointer moved but Windows did not call it): putting it back");
                RestartHook();
            }
        }
        catch { }
    }

    static void RestartHook()
    {
        lastHookRestart = DateTime.UtcNow;
        lock (sync) { state = ST_IDLE; token++; }
        try { HideMenuUi(); } catch { }
        try { if (hookThreadId != 0) PostThreadMessage(hookThreadId, 0x0012, IntPtr.Zero, IntPtr.Zero); } catch { }
        try { if (hookThread != null) hookThread.Join(1500); } catch { }
        hookOk = false;
        hookThread = new Thread(HookThread);
        hookThread.IsBackground = true;
        hookThread.SetApartmentState(ApartmentState.STA);
        hookThread.Start();
        lastHookTick = Environment.TickCount;
    }

    // Remember the last window the person was using, ignoring the Amit window itself. Seen in real use: dictations were typed into the Amit
    // window (or a browser page) because that was where the keyboard focus happened to be, so the words and the Enter never reached the chat.
    // the helper's own browser windows: the listening window of dictation, and the speaking / voice window of Read (v1.41). Words are never typed into these.
    static bool IsAmitHelperWindow(string title)
    {
        if (String.IsNullOrEmpty(title)) return false;
        return title.StartsWith("Amit Live (", StringComparison.OrdinalIgnoreCase) || title.StartsWith("Amit Live settings", StringComparison.OrdinalIgnoreCase) || title.StartsWith("Amit Read (", StringComparison.OrdinalIgnoreCase) || IsDictateTitle(title);   // v1.90: the listening window and its settings page were "Amit Whisper mode ..."
    }

    static void TrackForeground()
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return;
            if (WindowTitle(fg).Length == 0) return;                                              // not a real program window
            if (IsAmitHelperWindow(WindowTitle(fg))) return;   // the Amit window
            uint pid; GetWindowThreadProcessId(fg, out pid);
            Process hp = host;
            try { if (hp != null && !hp.HasExited && hp.Id == (int)pid) return; } catch { }       // the window belongs to the helper's own listening browser
            PushHist(fg);   // v1.51: a short history of the windows the person used, so a preview can go beside the one they were in
            lastUserWnd = fg;
        }
        catch { }
    }

    // Bring a window to the front and give it the keyboard focus. Windows normally refuses this from a background program, so the usual
    // workaround is used: join the input queue of the window that has the focus for a moment.
    static IntPtr showAmitReturnHwnd = IntPtr.Zero;      // 2.91: the window that opened Show Amit from a page's button; focus goes back to it after Send to form
    static bool FocusWindow(IntPtr h)
    {
        try
        {
            if (h == IntPtr.Zero) return false;
            if (IsIconic(h)) ShowWindow(h, 9);
            IntPtr fg = GetForegroundWindow();
            uint pid; uint fgThread = GetWindowThreadProcessId(fg, out pid);
            uint me = GetCurrentThreadId();
            bool attached = (fgThread != 0 && fgThread != me) && AttachThreadInput(me, fgThread, true);
            SetForegroundWindow(h);
            if (attached) AttachThreadInput(me, fgThread, false);
            Thread.Sleep(150);
            return GetForegroundWindow() == h;
        }
        catch { return false; }
    }

    // 2.66: what is this window? "class 'Chrome_WidgetWin_1', program msedge, title 'Amit Hub', size 1366x768" (for the Helper record; never throws)
    static string DescribeWindow(IntPtr h)
    {
        try
        {
            if (h == IntPtr.Zero) return "no window";
            StringBuilder cls = new StringBuilder(128); GetClassName(h, cls, 128);
            StringBuilder ttl = new StringBuilder(160); GetWindowText(h, ttl, 160);
            uint pid; GetWindowThreadProcessId(h, out pid);
            string prog = "?"; try { prog = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName; } catch { }
            string t = ttl.ToString(); if (t.Length > 50) t = t.Substring(0, 50);
            return "class '" + cls + "', program " + prog + ", title '" + t + "'";
        }
        catch { return "unknown window"; }
    }

    // 2.66: put a window above everything (even a full-screen browser) and give it the keyboard; true when it is now the window in front
    static bool LiftToFront(IntPtr h)
    {
        try { SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040); } catch { }     // TOPMOST, no move, no size, show
        return FocusWindow(h);
    }

    // What kind of thing has the KEYBOARD focus right now? 1 = a text box, 0 = clearly not (a web page, a button, a menu, a list...), -1 = cannot tell.
    // Measured in real use: VS Code's message box shows up as an Edit named "Message input" (editable); its conversation area is a Group.
    static int FocusedTextState(out string what)
    {
        int state = -1; string desc = "";
        Thread th = new Thread(delegate ()
        {
            try
            {
                AutomationElement el = AutomationElement.FocusedElement;
                if (el == null) return;
                state = ClassifyFocus(el, out desc);
            }
            catch { }
        });
        th.IsBackground = true;
        th.Start();
        if (!th.Join(600)) { what = "(timed out)"; return -1; }
        what = desc;
        return state;
    }

    // The same judgement for one element: 1 = a text box, 0 = clearly not, -1 = cannot tell (v1.76: shared by the one-off check above and the focus watcher below)
    static int ClassifyFocus(AutomationElement el, out string desc)
    {
        desc = "";
        ControlType ct = el.Current.ControlType;
        string cls = el.Current.ClassName ?? "";
        desc = ct.ProgrammaticName.Replace("ControlType.", "") + " \"" + (el.Current.Name ?? "") + "\"";
        if (ct == ControlType.Edit) return 1;
        object vp;
        if (el.TryGetCurrentPattern(ValuePattern.Pattern, out vp) && !((ValuePattern)vp).Current.IsReadOnly) return 1;
        if (ct == ControlType.Document && cls.IndexOf("edit", StringComparison.OrdinalIgnoreCase) >= 0) return 1;
        if (ct == ControlType.Document || ct == ControlType.Group || ct == ControlType.Pane || ct == ControlType.Menu || ct == ControlType.MenuItem || ct == ControlType.MenuBar
            || ct == ControlType.Button || ct == ControlType.Hyperlink || ct == ControlType.List || ct == ControlType.ListItem || ct == ControlType.Tab || ct == ControlType.TabItem
            || ct == ControlType.Text || ct == ControlType.Image || ct == ControlType.ToolBar || ct == ControlType.TitleBar || ct == ControlType.Window || ct == ControlType.Tree
            || ct == ControlType.TreeItem || ct == ControlType.DataItem || ct == ControlType.Table || ct == ControlType.CheckBox || ct == ControlType.RadioButton) return 0;
        return -1;
    }

    // =====================================================================================================
    //  v1.76: DICTATION FOLLOWS THE FOCUS (Ryan, 2026-11-08)
    //  While words are being typed into a text box, a small watcher looks at where the keyboard focus is about three times a second.
    //    - Focus moves to another text box (even in another program): typing simply carries on there.
    //    - Focus is clearly NOT in a text box: the words are held, not lost. If words keep coming for about a second with nowhere to type
    //      them, the typing dictation ends and the Dictate window opens with those words already in it.
    //    - Cannot tell (some programs do not describe their input): never counts as "no text box".
    //    - When the box changes, or Enter is pressed, the phrase typed so far stays where it is: the self-correcting typing never goes back
    //      to rewrite it (that rewrite is what reposted half of an earlier phrase into an emptied box).
    // =====================================================================================================
    static volatile int focusState = -1;
    static string focusKey = "";
    static int focusStamp = 0;
    static volatile bool focusWatch = false;
    static Thread focusThread;
    const int NoBoxHandoffMs = 1000;
    static bool blocked = false;
    static int blockedTick = 0;
    static readonly StringBuilder blockedText = new StringBuilder();
    static string blockedTail = "";
    static volatile bool handoffPending = false;
    static IntPtr lastTypedWnd = IntPtr.Zero;
    static volatile bool dictKbd = false, dictTouched = false;
    static int phraseBaseWords = 0;
    static bool noLeadingSpace = false;
    static string pendingHandoff = "";

    static void SetDictKbd(bool on) { dictKbd = on; dictTouched = false; PostKbd(on); }

    static void StartFocusWatch()
    {
        lock (typeLock)
        {
            blocked = false; blockedText.Length = 0; blockedTail = ""; phraseBaseWords = 0; noLeadingSpace = false; lastTypedWnd = IntPtr.Zero;
        }
        handoffPending = false; focusState = -1; focusKey = ""; focusStamp = 0;
        int gen = ++focusGen;   // a watcher left over from the dictation before sees a new number and ends itself
        focusWatch = true;
        SetDictKbd(true);
        focusThread = new Thread(delegate () { FocusLoop(gen); });
        focusThread.IsBackground = true;
        focusThread.Start();
    }

    static void StopFocusWatch()
    {
        focusWatch = false;
        SetDictKbd(false);
    }

    static int focusGen = 0;
    static void FocusLoop(int gen)
    {
        try
        {
            while (focusWatch && gen == focusGen)
            {
                if (state == ST_IDLE) break;
                EvalFocus();
                WatchTick();
                Thread.Sleep(350);
            }
        }
        catch (Exception ex) { Log("Focus watcher: " + ex.Message); }
        if (gen == focusGen) focusWatch = false;
    }

    // One look at the keyboard focus: st = 1 a text box, 0 clearly not (an Amit window counts as not), -1 cannot tell; key says which control it is
    // 3.32: Windows does not let a program that is NOT running as administrator type into a window that IS (and SendInput does not say so: it reports success).
    // So the Helper asks Windows about the two privilege levels itself. True only when it is certain; any doubt = false (never block on a guess).
    [DllImport("kernel32.dll", EntryPoint = "OpenProcess", SetLastError = true)] static extern IntPtr OpenProcessForElevation(uint access, bool inherit, uint pid);
    [DllImport("advapi32.dll", EntryPoint = "OpenProcessToken", SetLastError = true)] static extern bool OpenProcessTokenForElevation(IntPtr proc, uint access, out IntPtr token);
    [DllImport("advapi32.dll", EntryPoint = "GetTokenInformation", SetLastError = true)] static extern bool GetTokenElevation(IntPtr token, int infoClass, out int info, int len, out int returned);
    [DllImport("kernel32.dll", EntryPoint = "CloseHandle", SetLastError = true)] static extern bool CloseHandleForElevation(IntPtr h);
    static bool ProcessIsElevated(uint pid)
    {
        IntPtr hp = IntPtr.Zero, tok = IntPtr.Zero;
        try
        {
            hp = OpenProcessForElevation(0x1000, false, pid);   // PROCESS_QUERY_LIMITED_INFORMATION
            if (hp == IntPtr.Zero) return false;
            if (!OpenProcessTokenForElevation(hp, 0x0008, out tok)) return false;   // TOKEN_QUERY
            int elevated = 0, got = 0;
            if (!GetTokenElevation(tok, 20, out elevated, 4, out got)) return false;   // TokenElevation
            return elevated != 0;
        }
        catch { return false; }
        finally { if (tok != IntPtr.Zero) CloseHandleForElevation(tok); if (hp != IntPtr.Zero) CloseHandleForElevation(hp); }
    }
    static int helperElevatedState = -1;
    static bool HelperIsElevated()
    {
        if (helperElevatedState < 0) { try { helperElevatedState = ProcessIsElevated((uint)System.Diagnostics.Process.GetCurrentProcess().Id) ? 1 : 0; } catch { helperElevatedState = 0; } }
        return helperElevatedState == 1;
    }
    static IntPtr elevCheckedWnd = IntPtr.Zero; static bool elevCheckedResult = false;
    static bool TargetBlocksInput(IntPtr fg)
    {
        if (fg == IntPtr.Zero || HelperIsElevated()) return false;
        if (fg == elevCheckedWnd) return elevCheckedResult;
        uint pid = 0; GetWindowThreadProcessId(fg, out pid);
        bool blocked = pid != 0 && ProcessIsElevated(pid);
        elevCheckedWnd = fg; elevCheckedResult = blocked;
        if (blocked) Log("Dictation: the window in front runs as administrator, and Windows does not accept typed input from Amit there; the words are held and the Dictate window opens instead");
        return blocked;
    }

    static void LookAtFocus(out int st, out string key)
    {
        st = -1; key = "";
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || IsAmitHelperWindow(WindowTitle(fg))) { st = 0; key = "amit"; }
            else if (TargetBlocksInput(fg)) { st = 0; key = "admin:" + fg.ToInt64(); }
            else if (TerminalLike(ProcessNameOf(fg))) { st = -1; key = "term:" + fg.ToInt64(); }
            else
            {
                AutomationElement el = AutomationElement.FocusedElement;
                if (el != null)
                {
                    string d;
                    st = ClassifyFocus(el, out d);
                    StringBuilder kb = new StringBuilder(fg.ToInt64().ToString());
                    try { int[] rid = el.GetRuntimeId(); if (rid != null) foreach (int r in rid) { kb.Append('.'); kb.Append(r); } } catch { }
                    key = kb.ToString();
                }
                else key = "none:" + fg.ToInt64();
            }
        }
        catch { st = -1; }
    }

    static void EvalFocus()
    {
        int st; string key;
        LookAtFocus(out st, out key);
        string old = focusKey;
        focusState = st; focusStamp = Environment.TickCount;
        if (key != old)
        {
            focusKey = key;
            if (old.Length > 0) FreezePhrase();   // another box (or another window): what was typed for this phrase stays where it is
        }
    }

    // Is typing allowed right now?
    static bool GateOpen()
    {
        if (TestSink != null) return true;
        if (typingAborted) return false;
        if (!focusWatch) return ForegroundOk();                  // the watcher is not running (not a typing dictation): the older rule
        if (!textOnly) return true;
        if (Environment.TickCount - focusStamp > 3000) return true;   // no recent look: never block on old news
        return focusState != 0;
    }

    // noSpace: after Enter the box is usually empty (no space in front of the next words); after a change of focus a space is kept (it may be the same box redrawn)
    static void FreezePhrase() { lock (typeLock) { FreezePhraseLocked(false); } }
    static void FreezePhraseLocked(bool noSpace)
    {
        if (curTyped.Length > 0) { phraseBaseWords += Words(curTyped).Length; curTyped = ""; }
        phraseStarted = false;
        if (noSpace) noLeadingSpace = true;
    }

    // the words of the phrase after the part already typed somewhere else
    static string SkipBase(string desired)
    {
        if (phraseBaseWords <= 0) return desired;
        string[] w = Words(desired);
        if (w.Length <= phraseBaseWords) return "";
        return String.Join(" ", w, phraseBaseWords, w.Length - phraseBaseWords);
    }

    static void MarkBlocked() { if (!blocked) { blocked = true; blockedTick = Environment.TickCount; } }

    // words that could not be typed because no text box has the focus (called with typeLock held)
    static void NoteBlockedWords(string[] w, int from, int to, bool isFinal)
    {
        MarkBlocked();
        if (isFinal) { if (blockedText.Length > 0) blockedText.Append(' '); blockedText.Append(String.Join(" ", w, from, to - from)); blockedTail = ""; }
        else blockedTail = String.Join(" ", w, from, w.Length - from);
    }
    static void NoteBlockedPhrase(string desired, bool isFinal)
    {
        string rest = SkipBase(desired);
        if (curTyped.Length > 0 && rest.StartsWith(curTyped, StringComparison.OrdinalIgnoreCase)) rest = rest.Substring(curTyped.Length);
        rest = rest.Trim();
        if (rest.Length == 0) return;
        MarkBlocked();
        if (isFinal) { if (blockedText.Length > 0) blockedText.Append(' '); blockedText.Append(rest); blockedTail = ""; }
        else blockedTail = rest;
    }

    // back in a text box: type what was held meanwhile, before anything newer (called with typeLock held and the gate open)
    static void FlushBlockedLocked()
    {
        blocked = false; blockedTail = "";
        if (blockedText.Length == 0) return;
        string t = blockedText.ToString().Trim();
        blockedText.Length = 0;
        if (t.Length == 0) return;
        string piece = ((typedAny && !noLeadingSpace) ? " " : "") + t;
        noLeadingSpace = false;
        TypeText(piece);
        typedAny = true; lastTypedWnd = GetForegroundWindow();
        if (TestSink == null) Log("Typed (held while no text box had the focus): [" + piece + "]");
    }

    // runs every look of the watcher
    static void WatchTick()
    {
        bool open = GateOpen();
        if (open)
        {
            lock (typeLock) { if (blockedText.Length > 0) FlushBlockedLocked(); }
            return;
        }
        bool handoff = false;
        lock (typeLock) { handoff = blocked && (blockedText.Length > 0 || blockedTail.Length > 0) && Environment.TickCount - blockedTick >= NoBoxHandoffMs; }
        if (!handoff) return;
        long t;
        lock (sync) { if (state != ST_LISTEN || !latched) return; state = ST_FINISH; t = token; }
        handoffPending = true;
        Log("Dictation: no text box for a second while speaking, moving to the Dictate window");
        ThreadPool.QueueUserWorkItem(delegate { EndDictation(t); });
    }

    // the Dictate window opens (or is brought forward) with the words that had nowhere to go
    static void OpenDictateWithWords(string words, bool test = false)
    {
        autoTestNoDictation = test;   // the "do not start dictating afterwards" switch belongs to a test only; every real hand-over turns it off
        try
        {
            lock (dwLock) { pendingHandoff = words ?? ""; }
            IntPtr already = FindDictateWindowNow();
            if (already != IntPtr.Zero)
            {
                dictateWnd = already;
                if (IsIconic(already)) ShowWindow(already, 9);
                SetWindowPos(already, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);
                DictateEnqueue("handoff", "");
            }
            else { Point p = Cursor.Position; OpenDictateWindow(p.X, p.Y); }
            StartAutoPlaceWatch();   // v1.77: this window opened by itself, so it moves its words into the next text box
        }
        catch (Exception ex) { Log("OpenDictateWithWords: " + ex.Message); }
    }

    // the Dictate window asks for the words handed over to it (once)
    public static string DictateTakeHandoff()
    {
        string t;
        lock (dwLock) { t = pendingHandoff; pendingHandoff = ""; }
        return "{\"text\":\"" + JsonEsc(t) + "\"}";
    }

    // Enter at the end of a dictation (the "send when I let go" choice): only into the box the words were last typed into
    static bool EnterTargetOk()
    {
        if (TestSink != null) return true;
        if (typingAborted || lastTypedWnd == IntPtr.Zero) return false;
        return GetForegroundWindow() == lastTypedWnd && GateOpen();
    }

    // =====================================================================================================
    //  v1.77: A DICTATE WINDOW THAT OPENED BY ITSELF MOVES ITS WORDS INTO THE NEXT TEXT BOX (Ryan, 2026-11-08)
    //  When the Dictate window opened because the person left the text box while speaking (see WatchTick), a watcher looks at where the
    //  focus is. When it has been in a text box of another program for about a second, the window stops listening, hands over everything
    //  in its message, which is typed into that box (new lines as Shift+Enter, numbered sections as in Place), the window closes, and
    //  typing dictation starts in that box so the person just carries on. A window the person opened on purpose is left alone (Place).
    // =====================================================================================================
    static volatile bool dictateAuto = false;
    static int autoGen = 0;
    static volatile bool autoBusy = false, autoWaiting = false, autoPlacedOk = false;
    static volatile bool autoTestNoDictation = false;   // tests only: do not start typing dictation afterwards
    const int AutoSettleMs = 1000;

    static void StartAutoPlaceWatch()
    {
        int gen = ++autoGen;
        dictateAuto = true;
        Thread th = new Thread(delegate () { AutoPlaceLoop(gen); });
        th.IsBackground = true;
        th.Start();
    }

    static void AutoPlaceLoop(int gen)
    {
        try
        {
            string steadyKey = ""; int steadyTick = 0, begin = Environment.TickCount; bool seen = false;
            while (dictateAuto && gen == autoGen)
            {
                IntPtr w = FindDictateWindowNow();
                if (w == IntPtr.Zero)
                {
                    if (seen || Environment.TickCount - begin > 15000) break;   // closed by the person, or it never opened
                    Thread.Sleep(350); continue;
                }
                seen = true; dictateWnd = w;
                if (dPlacing) { steadyKey = ""; Thread.Sleep(350); continue; }   // the person pressed Place and is choosing the exact spot: that click is theirs
                int st; string key;
                LookAtFocus(out st, out key);
                IntPtr fg = GetForegroundWindow();
                if (st == 1 && fg != w && !autoBusy)
                {
                    if (key != steadyKey) { steadyKey = key; steadyTick = Environment.TickCount; }
                    else if (Environment.TickCount - steadyTick >= AutoSettleMs) { RequestAutoPlace(); break; }
                }
                else steadyKey = "";
                Thread.Sleep(350);
            }
        }
        catch (Exception ex) { Log("Auto place watcher: " + ex.Message); }
        if (gen == autoGen) dictateAuto = false;
    }

    // helper -> window: stop listening and send me what is in your message
    static void RequestAutoPlace()
    {
        if (autoBusy) return;
        autoBusy = true; autoPlacedOk = false;
        try
        {
            if (dListen) DictatePause();     // the window stops listening; its last words still reach it
            autoWaiting = true;
            DictateEnqueue("autoplace", "");
            int i = 0;
            while (autoWaiting && i < 60) { Thread.Sleep(100); i++; }
            if (autoWaiting) { autoWaiting = false; dictateAuto = false; Log("Dictate window: it did not answer the request to move its words; it stays as it is"); }
        }
        catch (Exception ex) { Log("RequestAutoPlace: " + ex.Message); autoWaiting = false; }
        finally { autoBusy = false; }
    }

    // window -> helper: here is the message; type it into the text box that has the focus, close the window, carry on dictating there
    public static string DictateAutoPlace(string text)
    {
        try
        {
            if (!autoWaiting) return "{\"ok\":false,\"reason\":\"notasked\"}";
            IntPtr fg = GetForegroundWindow();
            string what;
            int st = FocusedTextState(out what);
            if (st != 1 || fg == IntPtr.Zero || fg == dictateWnd || IsDictateTitle(WindowTitle(fg)))
            {
                autoWaiting = false; dictateAuto = false;
                Log("Dictate window: the text box was gone when it was time to move the words (" + what + ")");
                return "{\"ok\":false,\"reason\":\"nottext\"}";
            }
            string t = (text ?? "").TrimEnd();
            fgAtStart = IntPtr.Zero; typingAborted = false; typeModeDecided = false; typeMode = 0;
            if (t.Length > 0) { TypeBlock(t + " "); lastTypedWnd = fg; }
            Log("Dictate window: moved " + t.Length + " characters into " + FriendlyProgram(ProcessNameOf(fg)) + ": " + what);
            autoPlacedOk = true; autoWaiting = false; dictateAuto = false; autoGen++;
            IntPtr w = dictateWnd; dictateWnd = IntPtr.Zero;
            if (w != IntPtr.Zero) PostMessage(w, 0x0010, IntPtr.Zero, IntPtr.Zero);   // WM_CLOSE
            Point p = Cursor.Position;
            bool noDict = autoTestNoDictation; autoTestNoDictation = false;
            if (!noDict) ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(500); StartDictationInBox(p.X, p.Y); Log("Dictate window: typing dictation started in the box the words were moved to"); });
            return "{\"ok\":true}";
        }
        catch (Exception ex) { autoWaiting = false; Log("DictateAutoPlace: " + ex.Message); return "{\"ok\":false,\"reason\":\"error\"}"; }
    }

    // 3.35 ASK AMIT from the Dictate window (Ryan, 2026-12-31): the note is held here, the Dictate window closes (the note stays in its Recent list), and the same window the
    // Amit icon in the middle of the ring opens comes up. The page there asks /api/ask/pending and puts the note in its message box; the person sends it.
    static string askId = "", askText = "";
    static DateTime askAt = DateTime.MinValue;
    public static string DictateAsk(string text)
    {
        try
        {
            string t = (text ?? "").Trim();
            if (t.Length == 0) return "{\"ok\":false,\"reason\":\"empty\"}";
            if (t.Length > 20000) t = t.Substring(0, 20000);
            askText = t; askAt = DateTime.UtcNow; askId = Guid.NewGuid().ToString("N");
            autoWaiting = false; dictateAuto = false; autoGen++;
            IntPtr w = dictateWnd; dictateWnd = IntPtr.Zero;
            if (w != IntPtr.Zero) PostMessage(w, 0x0010, IntPtr.Zero, IntPtr.Zero);   // WM_CLOSE: it stays in front of everything, so it would cover the chat
            Log("Dictate window: Ask Amit with " + t.Length + " characters");
            ThreadPool.QueueUserWorkItem(delegate { OpenChatWindow(); });
            return "{\"ok\":true}";
        }
        catch (Exception ex) { Log("DictateAsk: " + ex.Message); return "{\"ok\":false,\"reason\":\"error\"}"; }
    }
    public static string AskPendingJson()
    {
        if (askText.Length == 0 || (DateTime.UtcNow - askAt).TotalMinutes > 10) return "{\"id\":\"\"}";
        return "{\"id\":\"" + askId + "\",\"text\":" + JsonQuote(askText) + "}";
    }

    // tests only (token-protected route): opens the Dictate window as if the person had left a text box, with these words in it
    public static string DictateTestHandoff(string words, bool noDictation)
    {
        OpenDictateWithWords(words, noDictation);
        return "{\"ok\":true}";
    }

    static bool TerminalLike(string p)
    {
        switch (p)
        {
            case "windowsterminal": case "conhost": case "openconsole": case "cmd": case "powershell": case "pwsh": case "putty": case "mintty": case "wezterm-gui": case "alacritty":
            case "mstsc": case "vmconnect": case "vmware": case "virtualboxvm": case "wsl": case "wslhost": return true;
        }
        return false;
    }

    static string FriendlyProgram(string p)
    {
        switch (p) { case "msedge": return "Edge"; case "chrome": return "Chrome"; case "firefox": return "Firefox"; case "code": return "VS Code"; case "notepad": return "Notepad"; case "explorer": return "File Explorer"; }
        return p.Length == 0 ? "this window" : p;
    }

    // Once per dictation, just before the first word would be typed (after the click into a text box under the pointer has had time to happen):
    // if the keyboard focus is clearly NOT a text box, type nothing and press no Enter, and say so. Without this, words and Enter went into
    // web pages and buttons and were silently lost.
    static void CheckTarget()
    {
        if (targetChecked) return;
        targetChecked = true;
        if (!textOnly || typingAborted || TestSink != null) return;
        try
        {
            IntPtr fg = GetForegroundWindow();
            string pn = ProcessNameOf(fg);
            if (TerminalLike(pn)) return;     // terminals and remote desktops do not describe their input to Windows; trust the person
            string what;
            int st = FocusedTextState(out what);
            Log("Focus check in " + (pn.Length > 0 ? pn : "?") + ": " + (st == 1 ? "a text box" : st == 0 ? "NOT a text box" : "could not tell") + " (" + what + ")");
            // v1.76: no longer a permanent stop: words are held, and if they keep coming with no text box in focus the Dictate window opens (see WatchTick)
            if (st == 0) Log("Dictation: focus is not a text box yet; words are held");
        }
        catch { }
    }

    static bool IsVoiceDown(int msg, uint md)
    {
        if (voiceButton.Length == 0 || voiceButton == button) return false;
        switch (voiceButton)
        {
            case "right": return msg == 0x204;
            case "middle": return msg == 0x207;
            case "x1": return msg == 0x20B && (md >> 16) == 1;
            case "x2": return msg == 0x20B && (md >> 16) == 2;
        }
        return false;
    }

    static bool IsVoiceUp(int msg, uint md)
    {
        if (voiceButton.Length == 0 || voiceButton == button) return false;
        switch (voiceButton)
        {
            case "right": return msg == 0x205;
            case "middle": return msg == 0x208;
            case "x1": return msg == 0x20C && (md >> 16) == 1;
            case "x2": return msg == 0x20C && (md >> 16) == 2;
        }
        return false;
    }

    static bool IsMyDown(int msg, uint md)
    {
        switch (button)
        {
            case "right": return msg == 0x204;
            case "middle": return msg == 0x207;
            case "x1": return msg == 0x20B && (md >> 16) == 1;
            case "x2": return msg == 0x20B && (md >> 16) == 2;
        }
        return false;
    }
    static bool IsMyUp(int msg, uint md)
    {
        switch (button)
        {
            case "right": return msg == 0x205;
            case "middle": return msg == 0x208;
            case "x1": return msg == 0x20C && (md >> 16) == 1;
            case "x2": return msg == 0x20C && (md >> 16) == 2;
        }
        return false;
    }

    static bool HandleButton(int msg, uint md, int x, int y)
    {
        // "Set button" from the settings page: the next right/middle/side button pressed becomes the trigger.
        if (learning && (msg == 0x204 || msg == 0x207 || msg == 0x20B))
        {
            string b = msg == 0x204 ? "right" : msg == 0x207 ? "middle" : ((md >> 16) == 1 ? "x1" : "x2");
            button = b; learning = false; swallowUpMsg = msg + 1; SaveSettings();
            Log("Button set to " + b);
            return true;
        }
        if (swallowUpMsg != 0 && msg == swallowUpMsg) { swallowUpMsg = 0; return true; }

        // v1.63: the Voice menu is open: a left click chooses the command under the pointer; a click anywhere else closes the menu (that click is not passed on)
        // v1.64: a menu that outlived Voice is cleared here, so it can never keep eating clicks
        if (vmOpen && !vmStandalone && !(voiceMode && state == ST_LISTEN)) VoiceMenuClose(false);
        if (vmOpen && vmStandalone && IsMyDown(msg, md)) VoiceMenuDismiss();   // v1.74: the ring's button pressed: the menu steps aside
        if (msg == 0x202 && vmSwallowUp)   // the release of a click the menu took: only swallowed if it comes straight after (never left waiting)
        {
            vmSwallowUp = false;
            if (unchecked(Environment.TickCount - vmSwallowUpTick) < 1500) return true;
        }
        // v1.67: a left click that is NOT on the menu's own window is never taken: the menu closes and the click goes through to what is underneath
        if (vmOpen && msg == 0x201 && !VoiceMenuWindowAt(x, y)) { Log("Voice menu: click away from the menu, closed it and let the click through"); VoiceMenuDismiss(); }
        if (vmOpen && msg == 0x201)
        {
            vmSwallowUp = true; vmSwallowUpTick = Environment.TickCount;
            int vt = VoiceMenuTabHit(x, y);
            int vh = (vt >= 0) ? -1 : VoiceMenuHit(x, y);
            if (vt >= 0) VoiceMenuSetTab(vt);
            else if (vh >= 0) VoiceMenuChoose(vh);
            else if (!vmRect.Contains(x, y)) VoiceMenuDismiss();
            return true;
        }

        // Talk (v1.33): remember where the last left click was, and whether it was a drag or double click (a selection), so the speaker knows where to read from
        if (talkState != "off" && state != ST_MENU && (msg == 0x201 || msg == 0x202)) TalkNoteMouse(msg, x, y);

        // Amit Live is open: the ring owns the mouse buttons until a choice is made or Esc is pressed
        if (state == ST_MENU)
        {
            // v1.24.2: any button pressed while the pointer is off the ring closes it (the press and its release are held back from the program underneath)
            if ((msg == 0x201 || msg == 0x204 || msg == 0x207 || msg == 0x20B) && IsOffRing(x, y))
            {
                swallowUpMsg = msg + 1;
                ThreadPool.QueueUserWorkItem(delegate { CloseMenu("a button was pressed away from the ring"); });
                return true;
            }
            if (msg == 0x201)   // left button: a choice is made where the pointer is (a click off the ring does nothing, and is not passed on)
            {
                swallowUpMsg = 0x202;
                int hit = LiveHit(x, y);
                if (hit >= 0) ThreadPool.QueueUserWorkItem(delegate { ChooseLive(hit); });
                else if (hit == -2) ThreadPool.QueueUserWorkItem(delegate { ChooseCenter(); });
                return true;
            }
            if (IsMyDown(msg, md)) { swallowUpMsg = msg + 1; return true; }
            if (IsMyUp(msg, md))
            {
                // v1.22.2: hold, slide to a choice, let go = chosen. Letting go in the middle (or barely moving) leaves the ring open,
                // where a left click on a choice still works.
                int ddx = x - ringRestX, ddy = y - ringRestY;
                // v1.28: letting go over the Amit icon in the middle (which is where the pointer is when the ring opens) chooses Ask Amit at once, like letting go over any wedge
                int hitUp = LiveHit(x, y);
                int up = (ddx * ddx + ddy * ddy >= 400 || (liveRest >= 0 && hitUp == liveRest)) ? hitUp : -1;   // 3.34: letting go on the default without moving chooses it
                if (liveCycled && ddx * ddx + ddy * ddy < 400) { }   // 2.58: the wheel was turned and the pointer did not move: the ring stays open, nothing is chosen
                else if (hitUp == -2) ThreadPool.QueueUserWorkItem(delegate { ChooseCenter(); });
                else if (up >= 0) ThreadPool.QueueUserWorkItem(delegate { ChooseLive(up); });
                return true;
            }
            return false;
        }

        // a single press of the Voice button: starts Voice (a second press while Voice is listening ends it). The press and its release are not passed on.
        // While the ring is open or Amit is busy dictating, the button behaves normally.
        // v1.62: it acts when the button is LET GO, and only if it was a click. A hold (500 ms or more) does nothing here: it is reserved for the mouse set picker.
        if (voicePend && IsVoiceUp(msg, md))
        {
            voicePend = false;
            if (vmOpen) { VoiceMenuChoose(vmSel); return true; }   // v1.63: the Voice menu is open: the middle click chooses the highlighted command
            int heldMs = unchecked(Environment.TickCount - voiceDownTick);
            if (heldMs < voiceHoldMs)
            {
                bool start = false, stop = false; long vt = 0;
                lock (sync)
                {
                    if (state == ST_IDLE || MouseFreeDuringDictation()) start = true;   // independence rule (Ryan, 2026-11-08): dictation running does not stop the menu
                    else if (state == ST_LISTEN && voiceMode) { state = ST_FINISH; vt = token; stop = true; }
                }
                if (start) ThreadPool.QueueUserWorkItem(delegate { RunDefaultButton("Settings|Amit menu"); });   // v1.83: a middle click with nothing else to do runs the standard button Settings > Amit menu, like any other button
                else if (stop) ThreadPool.QueueUserWorkItem(delegate { EndVoice(vt, ""); });
            }
            return true;
        }
        if (IsVoiceDown(msg, md))
        {
            if (state == ST_IDLE && MsSuspended()) return false;   // the person is editing their mouse sets: the middle button is an ordinary button until they leave the editor
            if (OverPreviewWindow(x, y)) return false;   // v1.65: over an Amit preview the button belongs to the preview
            bool can = false;
            lock (sync)
            {
                if (state == ST_IDLE || (state == ST_LISTEN && voiceMode) || MouseFreeDuringDictation()) can = true;
            }
            if (can) { voicePend = true; voiceDownTick = Environment.TickCount; return true; }
            return false;
        }

        // v1.53: a double-right-click brings up the Amit Helper bar (only while nothing else is going on with the button)
        if (msg == 0x204 || msg == 0x205) { if (DoubleRight(msg, x, y)) return true; }

        // v1.56: the Dictate window's Place is waiting for a click: the click goes through, then the place is checked and the message typed there (a click inside the Dictate window itself is not a place)
        if (msg == 0x201 && dPlacing) { if (!OverDictateWindow(x, y)) ThreadPool.QueueUserWorkItem(delegate { DictateAfterClick(); }); return false; }

        // waiting for the person to click where held words should go: a left click on a text box types them there (the click itself goes through)
        if (msg == 0x201) { if (placing) ThreadPool.QueueUserWorkItem(delegate { PlaceAfterClick(); }); return false; }

        lock (sync)
        {
            if (IsMyDown(msg, md))
            {
                if (state == ST_LISTEN && latched)
                {
                    // latched dictation: one plain press of the button stops it (the press and its release are swallowed so no menu opens)
                    state = ST_FINISH; swallowUpMsg = msg + 1;
                    long ts = token;
                    ThreadPool.QueueUserWorkItem(delegate { EndDictation(ts); });
                    return true;
                }
                if (state != ST_IDLE) return false;          // a press while still finishing the last one behaves as a normal click
                state = ST_PENDING; downX = x; downY = y;
                long t = ++token;
                if (holdTimer != null) holdTimer.Dispose();
                holdTimer = new System.Threading.Timer(delegate { OnHold(t); }, null, holdMs, Timeout.Infinite);
                return true;
            }
            if (IsMyUp(msg, md))
            {
                if (state == ST_PENDING)
                {
                    if (holdTimer != null) { holdTimer.Dispose(); holdTimer = null; }
                    state = ST_IDLE; token++;
                    ThreadPool.QueueUserWorkItem(delegate { InjectButton(true, true); });   // a plain tap: replay it as a normal click
                    return true;
                }
                if (state == ST_LISTEN && voiceMode) return false;   // 2.10: Voice was started from the keyboard or the menu, so this button's PRESS went through to the program (the state is not idle); its release must go through too, or Windows is left holding the button down
                if (state == ST_LISTEN && latched) return false;
                if (state == ST_LISTEN && latchMode)
                {
                    // the first release: keep listening
                    latched = true; lastSpeech = DateTime.UtcNow;
                    if (capTimer != null) capTimer.Dispose();
                    long tc = token;
                    capTimer = new System.Threading.Timer(delegate { CapReached(tc); }, null, LatchCapSeconds * 1000, Timeout.Infinite);
                    if (silenceTimer != null) silenceTimer.Dispose();
                    silenceTimer = new System.Threading.Timer(delegate { SilenceCheck(); }, null, 10000, 10000);
                    ThreadPool.QueueUserWorkItem(delegate { ShowOverlay("Amit is listening\nKeep talking. Right-click once to stop."); });
                    return true;
                }
                if (state == ST_LISTEN)
                {
                    state = ST_FINISH;
                    long t = token;
                    ThreadPool.QueueUserWorkItem(delegate { EndDictation(t); });
                    return true;
                }
                if (state == ST_PASS) { state = ST_IDLE; return false; }   // the drag we let through ends normally
                return false;
            }
        }
        return false;
    }

    // moving more than a few pixels before the hold time means the person is dragging, not dictating
    static bool OnMove(int x, int y)
    {
        lock (sync)
        {
            if (state != ST_PENDING) return false;
            int dx = x - downX, dy = y - downY;
            if (dx * dx + dy * dy < 144) return false;
            if (holdTimer != null) { holdTimer.Dispose(); holdTimer = null; }
            state = ST_PASS; token++;
            ThreadPool.QueueUserWorkItem(delegate { InjectButton(true, false); });       // give the app the button press it never saw
        }
        return false;
    }

    static void OnHold(long t)
    {
        int x, y;
        lock (sync)
        {
            if (state != ST_PENDING || token != t) return;
            if (liveMenu)
            {
                // Amit Live: open the ring around the pointer instead of starting to listen
                state = ST_MENU; x = downX; y = downY;
                menuReady = false; liveHover = -1; menuOpenX = x; menuOpenY = y; lastUse = DateTime.UtcNow;
                ThreadPool.QueueUserWorkItem(delegate { OpenMenu(x, y, t); });
                return;
            }
            state = ST_LISTEN; x = downX; y = downY;
            voiceMode = false;
            latched = false; placing = false; lastSpeech = DateTime.UtcNow;
            if (silenceTimer != null) { silenceTimer.Dispose(); silenceTimer = null; }
            lock (holdLock) { holdBuf.Length = 0; }
            startSent = false; typedAny = false; audioStarted = false; segTyped = 0; lastInterim = ""; endedEvt.Reset();
            correctionOk = false; curTyped = ""; phraseStarted = false; typingAborted = false; fgAtStart = IntPtr.Zero; lastTargetName = ""; modeReady.Reset(); typeModeDecided = false; typeMode = 0; targetChecked = false; abortMsg = "";
            if (capTimer != null) capTimer.Dispose();
            capTimer = new System.Threading.Timer(delegate { CapReached(t); }, null, MaxListenSeconds * 1000, Timeout.Infinite);
        }
        lastUse = DateTime.UtcNow;
        ThreadPool.QueueUserWorkItem(delegate { BeginDictation(x, y, t, true); });
    }

    static void SilenceCheck()
    {
        long t;
        lock (sync)
        {
            if (!(state == ST_LISTEN && latched)) return;
            if ((DateTime.UtcNow - lastSpeech).TotalSeconds < SilenceStopSeconds) return;
            state = ST_FINISH; t = token;
        }
        Log("Stopped listening: no speech for " + SilenceStopSeconds + " seconds");
        ThreadPool.QueueUserWorkItem(delegate { EndDictation(t); });
    }

    // Holding area: nothing someone says is lost. Written to a file as well, so it survives a crash or a cancelled placement.
    static string HoldFilePath() { return Path.Combine(Path.GetDirectoryName(settingsPath), "whisper_last_dictation.txt"); }

    static void PlaceCancel(string why)
    {
        placing = false;
        if (placeTimer != null) { placeTimer.Dispose(); placeTimer = null; }
        ShowOverlay(why + "\nYour words are saved in:\n" + HoldFilePath());
        HideOverlayLater(5000);
    }

    static void PlaceTick()
    {
        if (!placing) return;
        if ((GetAsyncKeyState(0x1B) & 0x8000) != 0) { PlaceCancel("Cancelled."); return; }
        if ((DateTime.UtcNow - placeStart).TotalSeconds > PlaceWaitSeconds) PlaceCancel("Nobody picked a place in time.");
    }

    static void PlaceAfterClick()
    {
        try
        {
            if (!placing) return;
            Thread.Sleep(350);          // let the click land and give the field the focus
            if (!placing) return;
            string what;
            int st = FocusedTextState(out what);
            if (st == 0)
            {
                ShowOverlay("That is not a text box\nClick inside one, or press Esc to cancel.");
                return;
            }
            string text = placeText;
            placing = false;
            if (placeTimer != null) { placeTimer.Dispose(); placeTimer = null; }
            fgAtStart = IntPtr.Zero; typingAborted = false;
            TypeText(text);
            Log("Placed held words (" + text.Length + " characters) into: " + what);
            ShowOverlay("Done\nYour words were typed there.");
            HideOverlayLater(1500);
        }
        catch (Exception ex) { Log("PlaceAfterClick: " + ex.Message); }
    }

    static void CapReached(long t)
    {
        lock (sync) { if (state != ST_LISTEN || token != t) return; state = ST_FINISH; }
        EndDictation(t);
    }

    static bool StillHeld(long t) { lock (sync) { return state == ST_LISTEN && token == t; } }

    // v1.60: stop dictation now and let the last words in flight be typed (the Ask Amit button on a phone photo calls this before it reads the note)
    public static bool FinishDictationNow()
    {
        long t;
        lock (sync) { if (state != ST_LISTEN) return false; state = ST_FINISH; t = token; }
        EndDictation(t);
        return true;
    }

    // =====================================================================================================
    //  Dictation
    // =====================================================================================================
    static void BeginDictation(int x, int y, long t, bool clickInto)
    {
        try
        {
            StartFocusWatch();   // v1.76: follow the keyboard focus while words are typed
            ShowOverlay("Amit is getting ready...");
            // v2.12: no internet = say so now, not halfway into a sentence
            if (!InternetOk())
            {
                Log("Dictation: no internet, not starting");
                modeReady.Set();
                ShowOverlay("Internet error\nDictation needs the internet and cannot reach it.\nCheck the connection, then try again.");
                HideOverlayLater(5000);
                lock (sync) { if (token == t) state = ST_IDLE; }
                return;
            }
            // v2.12: every dictation starts on a brand new listening page, so nothing old (a stale connection) is carried over
            if (freshEachDictation) { Log("Dictation: starting a fresh listening page"); CloseHost(); }
            if (!PageAlive())
            {
                ShowOverlay("Amit is getting ready\nThe first time takes a few seconds.");
                if (!EnsureHost()) { modeReady.Set(); ShowOverlay("Amit cannot listen here\nAmit Helper needs Microsoft Edge or Google Chrome."); HideOverlayLater(3500); lock (sync) { if (token == t) state = ST_IDLE; } return; }
                int waited = 0;
                while (!PageAlive() && waited < 15000 && StillHeld(t)) { Thread.Sleep(100); waited += 100; }
            }
            if (!StillHeld(t)) return;     // let go before it was ready: EndDictation deals with it
            if (!PageAlive()) { ShowOverlay("Amit could not start listening\nThe listening window did not start."); HideOverlayLater(3500); lock (sync) { if (token == t) state = ST_IDLE; } return; }
            Command("start");
            startSent = true;
            if (!StillHeld(t)) { Command("stop"); return; }   // let go in the instant it started: stop it again
            // "Listening, speak now" is shown when the page reports that it really is listening (OnPageEvent, audiostart).
            // The listening has already been asked to start; putting the cursor in the field under the pointer happens alongside it.
            bool editable = IsEditableAt(x, y);
            dictBoxOk = editable; dictBoxX = x; dictBoxY = y;   // 2.82: where the words are meant to go, in case the focus has to be taken back
            if (editable && clickInto) InjectLeft();     // from Amit Live the pointer has moved on, so no click: the text box that already has the focus gets the words
            // self-correcting typing only where the field is known to be an ordinary text box and is not a web address bar
            correctionOk = editable && !AddressBarLike(lastTargetName);
            modeReady.Set();
        }
        catch (Exception ex) { Log("BeginDictation: " + ex.Message); }
        finally { modeReady.Set(); }
    }

    static bool AddressBarLike(string name)
    {
        if (String.IsNullOrEmpty(name)) return false;
        return name.IndexOf("address", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("search bar", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("omnibox", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("location bar", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static void EndDictation(long t)
    {
        try
        {
            if (capTimer != null) { capTimer.Dispose(); capTimer = null; }
            if (!startSent)
            {
                HideOverlayLater(300);
                lock (sync) { if (token == t) state = ST_IDLE; }
                return;
            }
            bool tooQuick = !audioStarted;
            if (tooQuick) { ShowOverlay("Amit was not ready yet\nWait until it says Amit is listening, then speak."); HideOverlayLater(2400); }
            else Thread.Sleep(350);   // keep listening a moment longer so the last word is not cut off
            Command("stop");
            DateTime stopAt = DateTime.UtcNow;
            bool gotEnd = endedEvt.WaitOne(3000);
            Log("Stopped listening: the page confirmed in " + (int)(DateTime.UtcNow - stopAt).TotalMilliseconds + " ms" + (gotEnd ? "" : " (no confirmation, timed out)"));
            string left; int leftFrom;
            lock (sync) { left = lastInterim; lastInterim = ""; leftFrom = segTyped; segTyped = 0; }
            // (self-correcting mode has already typed every word of the unfinished phrase)
            if (!correctionOk && left != null && left.Trim().Length > 0) { string[] lw = Words(left); TypeWords(lw, Math.Min(leftFrom, lw.Length), lw.Length, true); }
            curTyped = ""; phraseStarted = false; phraseBaseWords = 0;
            // v1.76: words that had nowhere to go because no text box had the focus move to the Dictate window (see WatchTick)
            bool handoff = handoffPending; handoffPending = false;
            string moved = "";
            if (handoff) { lock (typeLock) { moved = (blockedText.ToString() + " " + blockedTail).Trim(); blockedText.Length = 0; blockedTail = ""; blocked = false; } }
            // Keep everything that was said (holding area + file). If nothing could be typed because there was no text box, offer to place it.
            string heldAll;
            lock (holdLock)
            {
                string lt = left == null ? "" : left.Trim();
                if (lt.Length > 0 && !holdBuf.ToString().EndsWith(lt)) { if (holdBuf.Length > 0) holdBuf.Append(' '); holdBuf.Append(lt); }
                heldAll = holdBuf.ToString();
            }
            if (heldAll.Trim().Length > 0) { try { File.WriteAllText(HoldFilePath(), heldAll, Encoding.UTF8); } catch { } }
            bool needPlace = !handoff && typingAborted && !typedAny && heldAll.Trim().Length > 0 && !tooQuick;
            if (needPlace)
            {
                placeText = heldAll; placeStart = DateTime.UtcNow; placing = true;
                if (placeTimer != null) placeTimer.Dispose();
                placeTimer = new System.Threading.Timer(delegate { PlaceTick(); }, null, 100, 100);
                Log("No text box: holding " + heldAll.Length + " characters until a text box is clicked");
                ShowOverlay("Amit heard you, but there is no text box\nClick where you want this, or press Esc to cancel.");
            }
            // Optional: letting go also means "send". Only if words were really typed, and only if the window you were typing in
            // still has focus (never press Enter somewhere else).
            if (!handoff && sendEnter && typedAny && !tooQuick && EnterTargetOk())
            {
                Thread.Sleep(120);   // let the last typed characters land first
                PressEnter();
                Log("Pressed Enter (send on release)");
            }
            startSent = false;
            if (handoff) { HideOverlay(); OpenDictateWithWords(moved); }
            else if (needPlace) { }
            else if (typingAborted && abortMsg.Length > 0 && !typedAny) { ShowOverlay(abortMsg); HideOverlayLater(4500); }
            else if (!tooQuick) { ShowOverlay(typedAny ? (sendEnter ? "Amit heard you\nSending..." : "Amit heard you") : "Amit did not hear anything\nTry again, a little closer to the microphone."); HideOverlayLater(typedAny ? 800 : 1800); }
        }
        catch (Exception ex) { Log("EndDictation: " + ex.Message); }
        finally
        {
            latched = false; micOnlyMode = false;
            StopFocusWatch();
            if (silenceTimer != null) { silenceTimer.Dispose(); silenceTimer = null; }
            lock (sync) { if (token == t && state == ST_FINISH) state = ST_IDLE; }
        }
    }

    static bool SessionActive() { lock (sync) { return (state == ST_LISTEN || state == ST_FINISH || state == ST_STOPPEND) && startSent; } }

    // "Amit is listening" shows while nothing has been said yet; once words are coming through (this is only used then) it says "Amit is dictating"
    static string ListenHead() { return latched ? "Amit is dictating (right-click to stop)" : "Amit is dictating"; }

    // Called by the bridge for every event the page posts: "kind\ntext"
    public static void OnPageEvent(string body)
    {
        try
        {
            if (body == null) return;
            int nl = body.IndexOf('\n');
            string kind = nl < 0 ? body.Trim() : body.Substring(0, nl).Trim();
            string text = nl < 0 ? "" : body.Substring(nl + 1).Trim();
            if (kind == "stalled") { OnStalled(text); return; }   // v2.12: sound heard, no words coming back
            if ((kind == "interim" || kind == "final") && !(SessionActive() && voiceMode)) text = SwapMyWords(text);   // 3.36: My Words first, wherever the words are going
            if (DictateEvent(kind, text)) return;   // v1.56: while the Dictate window is listening, the words go to it, not into a program
            switch (kind)
            {
                case "micok":
                    if (!micOk) { micOk = true; SaveSettings(); }
                    if (hostLaunchedVisible) { hostLaunchedVisible = false; MinimizeHost(); }
                    break;
                case "diag":
                    Log("Page: " + text);
                    break;
                case "audiostart":
                    if (!micOk) { micOk = true; SaveSettings(); }
                    if (SessionActive())
                    {
                        audioStarted = true;
                        if (voiceMode) { micAnchorX = voiceX; micAnchorY = voiceY; ShowOverlay("@@MICON"); break; }   // Ryan 2026-11-21: only the small blinking microphone, no help text
                        ShowOverlay("Amit is listening\nSpeak now");
                        // Where will the words go? Remember which window has the focus now; if that changes while typing, typing stops.
                        // If the Amit window itself has the focus, typing would go into it and be lost: put the focus back on the window the
                        // person was last using, or, if that is not possible, type nothing and say why.
                        IntPtr fg = GetForegroundWindow();
                        bool ours = IsAmitHelperWindow(WindowTitle(fg));
                        if (ours)
                        {
                            // 2.82: seen 2026-12-04: the helper's own window (the listening page or the Dictate window closing) still had the focus a moment after the
                            // words were moved, one try was not enough, and the whole dictation was thrown away. Try again a few times, and if the box the words are meant
                            // for is known (it was checked as a real text box), click into it.
                            modeReady.WaitOne(700);
                            for (int tryNo = 0; tryNo < 4 && ours; tryNo++)
                            {
                                if (FocusWindow(lastUserWnd)) { fg = GetForegroundWindow(); ours = IsAmitHelperWindow(WindowTitle(fg)); if (!ours) { Log("The Amit window had the focus; moved it back to " + ProcessNameOf(fg) + " (try " + (tryNo + 1) + ")"); break; } }
                                if (tryNo >= 1 && dictBoxOk) { ClickIntoBox(dictBoxX, dictBoxY); fg = GetForegroundWindow(); ours = IsAmitHelperWindow(WindowTitle(fg)); if (!ours) { Log("The Amit window had the focus; clicked into the text box at " + dictBoxX + "," + dictBoxY + " (try " + (tryNo + 1) + ")"); break; } }
                                Thread.Sleep(150);
                            }
                        }
                        if (ours)
                        {
                            typingAborted = true;
                            abortMsg = "Amit can't type into its own window\nClick where you want the words, then hold the button again.";
                            Log("Dictation target: the Amit window itself - nothing typed, no Enter");
                            ShowOverlay(abortMsg);
                            HideOverlayLater(4500);
                        }
                        else
                        {
                            fgAtStart = fg;
                            string tt = WindowTitle(fg); if (tt.Length > 50) tt = tt.Substring(0, 50);
                            Log("Dictation target: " + ProcessNameOf(fg) + " \"" + tt + "\"");
                        }
                    }
                    break;
                case "interim":
                    if (SessionActive() && !talkMuteDictation)   // v1.38: if Read starts speaking while dictation is listening, the microphone hears Amit's own voice: it is not typed and no box is shown
                    {
                        if (voiceMode) { VoiceInterim(text); break; }
                        modeReady.WaitOne(700);   // wait (briefly) until we know what kind of field this is
                        CheckTarget();
                        lock (sync) { lastInterim = text; }
                        if (text.Length > 0) lastSpeech = DateTime.UtcNow;
                        if (correctionOk)
                        {
                            if (text.Length > 0) ApplyPhrase(Capitalize(text), false);
                        }
                        else
                        {
                            // append-only: type the words that have settled; keep the last one back (the engine still revises it)
                            string[] w = Words(text);
                            int from, upto;
                            lock (sync) { from = segTyped; upto = Math.Max(segTyped, w.Length - HoldBackWords); segTyped = upto; }
                            if (!TypeWords(w, from, upto, false)) { lock (sync) { segTyped = from; } }   // nowhere to type: keep these words for later
                        }
                        if (text.Length > 0) ShowOverlay(ListenHead() + "\n" + Tail(text));
                    }
                    break;
                case "final":
                    if (SessionActive() && text.Length > 0 && !talkMuteDictation)
                    {
                        if (voiceMode) { VoiceFinal(text); break; }
                        lastSpeech = DateTime.UtcNow;
                        lock (holdLock) { if (holdBuf.Length > 0) holdBuf.Append(' '); holdBuf.Append(text); }
                        modeReady.WaitOne(700);
                        CheckTarget();
                        if (correctionOk)
                        {
                            // the phrase is finished: replace what was typed with the engine's finished version (capitals, punctuation)
                            ApplyPhrase(text, true);
                            lock (sync) { lastInterim = ""; segTyped = 0; }
                            curTyped = ""; phraseStarted = false; phraseBaseWords = 0;
                        }
                        else
                        {
                            // append-only: type whatever of the phrase has not been typed yet
                            string[] w = Words(text);
                            int from;
                            lock (sync) { from = Math.Min(segTyped, w.Length); segTyped = 0; lastInterim = ""; }
                            TypeWords(w, from, w.Length, true);
                        }
                        ShowOverlay(ListenHead() + "\n" + Tail(text));
                    }
                    break;
                case "ended":
                    endedEvt.Set();
                    break;
                case "error":
                    if (SessionActive())
                    {
                        if (text == "not-allowed" || text == "service-not-allowed") ShowOverlay("Amit cannot hear you\nThe microphone is not allowed. Open the Amit Helper window and press Allow.");
                        else if (text == "no-mic") ShowOverlay("Amit cannot hear you\nNo microphone was found.");
                        else if (text == "network") ShowOverlay("Amit cannot hear you\nThe speech service could not be reached.");
                        else ShowOverlay("Amit cannot listen\n" + text);
                        HideOverlayLater(3000);
                    }
                    Log("Page reported: " + text);
                    endedEvt.Set();
                    break;
            }
        }
        catch (Exception ex) { Log("OnPageEvent: " + ex.Message); }
    }

    static string[] Words(string s) { return s.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries); }

    static string Capitalize(string s) { return s.Length == 0 ? s : Char.ToUpperInvariant(s[0]) + s.Substring(1); }

    static int CommonPrefixLength(string a, string b)
    {
        int n = Math.Min(a.Length, b.Length), i = 0;
        while (i < n && a[i] == b[i]) i++;
        return i;
    }

    static string WindowTitle(IntPtr h)
    {
        try { StringBuilder sb = new StringBuilder(256); GetWindowText(h, sb, 256); return sb.ToString(); } catch { return ""; }
    }

    // Typing is allowed only while the window that had focus when listening began still has it.
    static bool ForegroundOk()
    {
        if (TestSink != null) return true;
        if (typingAborted) return false;
        if (fgAtStart == IntPtr.Zero) return true;     // not known: do not block
        if (GetForegroundWindow() == fgAtStart) return true;
        typingAborted = true;
        abortMsg = "Amit stopped typing\nThe window you were typing in is no longer in front.";
        Log("Stopped typing: the window that had focus changed");
        ShowOverlay(abortMsg);
        HideOverlayLater(3000);
        return false;
    }

    static void PressEnter()
    {
        if (TestSink != null) { TestSink("\n"); return; }
        INPUT[] a = new INPUT[2];
        a[0].type = 1; a[0].u.ki.wVk = 0x0D; a[0].u.ki.dwExtraInfo = MARK;
        a[1].type = 1; a[1].u.ki.wVk = 0x0D; a[1].u.ki.dwFlags = 0x0002; a[1].u.ki.dwExtraInfo = MARK;
        SendInput(2, a, Marshal.SizeOf(typeof(INPUT)));
    }

    // =====================================================================================================
    //  DOUBLE-RIGHT-CLICK (v1.53): brings up the Amit Helper bar. Always watched here, because this program is always running (the bar program
    //  can be closed or not started: this starts it). Two short right taps close together, at the same spot, while nothing else is going on.
    //  The first tap is replayed as a normal click as always (it may open a menu); the second press and its release are swallowed, a menu the
    //  first click opened is closed with Esc, and the bar is shown (an event the bar listens on) or started with --show.
    // =====================================================================================================
    [StructLayout(LayoutKind.Sequential)] struct GUITHREADINFO { public int cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public RECT rcCaret; }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO gti);
    [DllImport("user32.dll")] static extern uint GetDoubleClickTime();
    static int rdTick = 0, rdX = 0, rdY = 0, rdDownAt = 0;
    static bool rdArmed = false, rdDown = false;
    static string barDir = "";
    static void PressEscape()
    {
        INPUT[] a = new INPUT[2];
        a[0].type = 1; a[0].u.ki.wVk = 0x1B; a[0].u.ki.dwExtraInfo = MARK;
        a[1].type = 1; a[1].u.ki.wVk = 0x1B; a[1].u.ki.dwFlags = 0x0002; a[1].u.ki.dwExtraInfo = MARK;
        SendInput(2, a, Marshal.SizeOf(typeof(INPUT)));
    }
    static bool MenuIsOpen()
    {
        try { GUITHREADINFO g = new GUITHREADINFO(); g.cbSize = Marshal.SizeOf(typeof(GUITHREADINFO)); return GetGUIThreadInfo(0, ref g) && (g.flags & 0x14) != 0; }   // in menu mode / popup menu mode
        catch { return false; }
    }
    static bool DoubleRight(int msg, int x, int y)
    {
        try
        {
            if (msg == 0x204)   // right button down
            {
                if (state != ST_IDLE) { rdDown = false; rdArmed = false; return false; }
                int now = Environment.TickCount; int dbl = Math.Min((int)GetDoubleClickTime(), 450);
                if (rdArmed && unchecked(now - rdTick) < dbl && Math.Abs(x - rdX) < 8 && Math.Abs(y - rdY) < 8)
                {
                    rdArmed = false; rdDown = false; swallowUpMsg = 0x205;   // this press is swallowed, and so is its release
                    ThreadPool.QueueUserWorkItem(delegate { OnDoubleRight(); });
                    return true;
                }
                rdTick = now; rdX = x; rdY = y; rdArmed = false; rdDown = true; rdDownAt = now;
            }
            else if (msg == 0x205 && rdDown)
            {
                rdDown = false;
                if (unchecked(Environment.TickCount - rdDownAt) < Math.Max(150, holdMs - 40)) rdArmed = true;   // a short tap: a second one soon makes a double
            }
        }
        catch { }
        return false;
    }
    static void OnDoubleRight()
    {
        try
        {
            Thread.Sleep(70);
            if (MenuIsOpen()) PressEscape();   // close the menu the first click opened
            SignalBar();
        }
        catch (Exception e) { Log("Double right-click: " + e.Message); }
    }
    // AMIT-MENU: amit-bar
    static void SignalBar()
    {
        try { EventWaitHandle h = EventWaitHandle.OpenExisting("Local\\AmitBarShow"); h.Set(); h.Close(); Log("Double right-click: the Amit Helper bar was shown"); return; }
        catch { }
        try
        {
            string exe = Path.Combine(barDir ?? "", "AmitBar.exe");
            if (File.Exists(exe)) { ProcessStartInfo psi = new ProcessStartInfo(exe, "--show"); psi.UseShellExecute = false; Process.Start(psi); Log("Double right-click: the Amit Helper bar was started"); }
            else Log("Double right-click: the Amit Helper bar is not installed (" + exe + ")");
        }
        catch (Exception e) { Log("Double right-click: " + e.Message); }
    }

    // 3.32: returns false when Windows took fewer keystrokes than were sent (SendInput's own count). It cannot see input that Windows blocks for an
    // administrator window (that is not reported by SendInput at all: see TargetBlocksInput), but it does catch a refusal or a partial send.
    static bool SendBackspaces(int n)
    {
        if (n <= 0) return true;
        if (TestSink != null) { TestSink(new String('\b', n)); return true; }
        AutoTypeMode();
        bool allOk = true;
        int size = Marshal.SizeOf(typeof(INPUT));
        if (typeMode == 1)
        {
            for (int k = 0; k < n; k++)
            {
                INPUT[] bs = new INPUT[2];
                bs[0].type = 1; bs[0].u.ki.wVk = 0x08; bs[0].u.ki.dwExtraInfo = MARK;
                bs[1].type = 1; bs[1].u.ki.wVk = 0x08; bs[1].u.ki.dwFlags = 0x0002; bs[1].u.ki.dwExtraInfo = MARK;
                if (SendInput(2, bs, size) != 2) allOk = false;
                Thread.Sleep(typeDelayMs);
            }
            return allOk;
        }
        while (n > 0)
        {
            int c = Math.Min(n, 100);
            INPUT[] a = new INPUT[c * 2];
            for (int i = 0; i < c; i++)
            {
                a[i * 2].type = 1; a[i * 2].u.ki.wVk = 0x08; a[i * 2].u.ki.dwExtraInfo = MARK;
                a[i * 2 + 1].type = 1; a[i * 2 + 1].u.ki.wVk = 0x08; a[i * 2 + 1].u.ki.dwFlags = 0x0002; a[i * 2 + 1].u.ki.dwExtraInfo = MARK;
            }
            if (SendInput((uint)(c * 2), a, size) != (uint)(c * 2)) allOk = false;
            n -= c;
            if (n > 0) Thread.Sleep(4);
        }
        return allOk;
    }

    // Self-correcting typing: make what is typed for this phrase equal "desired" by backspacing the part that differs and typing the rest.
    static void ApplyPhrase(string desired, bool isFinal)
    {
        lock (typeLock)
        {
            if (dictTouched) { dictTouched = false; FreezePhraseLocked(true); }   // Enter was pressed since the last words: what is typed so far stays where it is
            if (!GateOpen()) { NoteBlockedPhrase(desired, isFinal); return; }
            if (blockedText.Length > 0) FlushBlockedLocked(); else { blocked = false; blockedTail = ""; }
            desired = SkipBase(desired);   // the part of this phrase typed before a change of box, or before Enter, is never typed again
            string old = curTyped;
            int p = CommonPrefixLength(old, desired);
            int back = old.Length - p;
            string add = desired.Substring(p);
            if (back == 0 && add.Length == 0) return;
            if (back > (isFinal ? MaxFinalRewrite : MaxLiveBackspace))   // too big a change: wait for a later update
            {
                if (TestSink == null && isFinal) Log("Correction skipped: the finished phrase would need " + back + " characters rewritten (the limit is " + MaxFinalRewrite + "); the live version stays as typed");
                return;
            }
            string sep = (!phraseStarted && typedAny && !noLeadingSpace) ? " " : "";
            noLeadingSpace = false;
            bool backsOk = SendBackspaces(back);
            bool typedOk = backsOk && TypeText(sep + add);
            if (!backsOk || !typedOk)
            {
                // 3.32: Windows took fewer keystrokes than were sent, so what is on screen no longer matches curTyped. Never correct this phrase again:
                // a later correction would backspace characters that were never typed and could delete the person's own text.
                if (TestSink == null) Log("Typing was not fully accepted by the window (" + (backsOk ? "the new words" : "the backspaces") + "): this phrase is left as it is and will not be corrected");
                FreezePhraseLocked(false);
                return;
            }
            curTyped = desired; phraseStarted = true; typedAny = true; lastTypedWnd = GetForegroundWindow();
            if (TestSink == null) Log("Typed: [" + (back > 0 ? "<-" + back + ">" : "") + sep + add + "]");
        }
    }

    // types words[from..to) as one piece of text, with a space in front of it if something was already typed this time.
    // Returns false when it could not (no text box has the focus): the words are held, see NoteBlockedWords.
    static bool TypeWords(string[] w, int from, int to, bool isFinal = false)
    {
        if (w == null || to <= from) return true;
        lock (typeLock)
        {
            if (dictTouched) { dictTouched = false; FreezePhraseLocked(true); }
            if (!GateOpen()) { NoteBlockedWords(w, from, to, isFinal); return false; }
            if (blockedText.Length > 0) FlushBlockedLocked(); else { blocked = false; blockedTail = ""; }
            string piece = ((typedAny && !noLeadingSpace) ? " " : "") + String.Join(" ", w, from, to - from);
            noLeadingSpace = false;
            if (!TypeText(piece) && TestSink == null) Log("Typing was not fully accepted by the window: [" + piece + "]");
            typedAny = true; lastTypedWnd = GetForegroundWindow();
            if (TestSink == null) Log("Typed: [" + piece + "]");
            return true;
        }
    }

    static string Tail(string s) { return s.Length > 110 ? "..." + s.Substring(s.Length - 110) : s; }

    // =====================================================================================================
    //  The listening page link (the bridge's /api/whisper/wait calls WaitCommand)
    // =====================================================================================================
    static void Command(string name) { lock (cmdLock) { cmdSeq++; cmdName = name; Monitor.PulseAll(cmdLock); } }

    // since < 0: tell me where you are now (a freshly loaded page ignores old commands)
    public static string WaitCommand(long since, int timeoutMs)
    {
        int myGen;
        lock (cmdLock) { myGen = hostGen; pageWaiting++; pageSeen = DateTime.UtcNow; }
        try
        {
            lock (cmdLock)
            {
                if (since < 0 || since > cmdSeq) return "{\"seq\":" + cmdSeq + ",\"cmd\":\"none\"}";   // new page, or the helper restarted: just say where we are
                if (cmdSeq <= since) Monitor.Wait(cmdLock, timeoutMs);
                return "{\"seq\":" + cmdSeq + ",\"cmd\":\"" + (cmdSeq > since ? cmdName : "none") + "\"}";
            }
        }
        finally { lock (cmdLock) { if (myGen == hostGen) { pageWaiting--; pageSeen = DateTime.UtcNow; } } }   // a request left over from a window that has since closed must not make the page look alive
    }

    // Is a listening window really there? Seen in real use: after the window closed (turned itself off, or was closed by hand) its last
    // "waiting for a command" request stayed open inside the helper for up to 20 seconds, so the helper thought the page was alive,
    // sent "start listening" into nothing, and the person talked for ten seconds with nothing captured. So: if the window process is gone,
    // the page is dead at once, and requests left over from it are forgotten.
    static bool PageAlive()
    {
        lock (cmdLock)
        {
            if (host != null)
            {
                bool dead = false;
                try { dead = host.HasExited; } catch { dead = true; }
                if (dead) { host = null; hostGen++; pageWaiting = 0; pageSeen = DateTime.MinValue; }
            }
            return pageWaiting > 0 || (DateTime.UtcNow - pageSeen).TotalSeconds < 4;
        }
    }

    // =====================================================================================================
    //  The browser window that does the listening
    // =====================================================================================================
    static string FindBrowser()
    {
        string pf = Environment.GetEnvironmentVariable("ProgramFiles") ?? @"C:\Program Files";
        string pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? @"C:\Program Files (x86)";
        string lad = Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "";
        string[] paths = new string[] {
            Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"),
            Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"),
            Path.Combine(lad, @"Google\Chrome\Application\chrome.exe") };
        foreach (string p in paths) { try { if (File.Exists(p)) return p; } catch { } }
        return null;
    }

    static bool EnsureHost()
    {
        lock (cmdLock)
        {
            if (host != null) { try { if (!host.HasExited) return true; } catch { } }
            string exe = FindBrowser();
            if (exe == null) { Log("No Edge or Chrome found"); return false; }
            try
            {
                browserUsed = exe.IndexOf("msedge", StringComparison.OrdinalIgnoreCase) >= 0 ? "edge" : "chrome";
                Directory.CreateDirectory(profileDir);
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                // First run: a visible window in the bottom right corner so the person can press Allow for the microphone.
                // Afterwards: started off-screen and minimized so it never shows, and focus is handed straight back.
                string pos = micOk ? "-32000,-32000" : (wa.Right - 440) + "," + (wa.Bottom - 280);
                // The anti-slowdown switches keep a minimized/hidden window running at full speed (a hidden browser window is normally slowed down).
                string args = "--user-data-dir=\"" + profileDir + "\" --no-first-run --no-default-browser-check --disable-sync"
                    + " --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --autoplay-policy=no-user-gesture-required"
                    + " --disable-features=Translate,CalculateNativeWinOcclusion,IntensiveWakeUpThrottling,OptimizationHints,MediaRouter"
                    + " --renderer-process-limit=1 --disable-gpu --disable-extensions --disable-background-networking --disable-component-update --disable-default-apps --disable-breakpad --disable-domain-reliability --disable-client-side-phishing-detection --no-pings"
                    + " --app=http://localhost:" + bridgePort + "/whisper?host=1 --window-size=560,600 --window-position=" + pos;
                IntPtr fg = GetForegroundWindow();
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = true;
                psi.WindowStyle = micOk ? ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal;
                hostLaunchedVisible = !micOk;
                host = Process.Start(psi);
                Log("Started the listening page in " + browserUsed + (micOk ? " (off-screen, minimized)" : " (visible, first run)"));
                if (micOk) ThreadPool.QueueUserWorkItem(delegate { KeepHostHidden(fg); });
                return true;
            }
            catch (Exception ex) { Log("Could not start the browser: " + ex.Message); return false; }
        }
    }

    // v2.12 (Ryan, 2026-11-20): fresh listening page per dictation, internet check, and the on-screen warning when words stop coming.
    static bool freshEachDictation = true;
    static volatile bool reconnecting = false;
    // 3.29: the stall messages on screen and the fresh listening page are limited, so sound that is not speech (music, noise) cannot make them open and close again and again
    static DateTime lastStallOverlay = DateTime.MinValue, lastFullReconnect = DateTime.MinValue;
    static bool StallOverlayAllowed() { if ((DateTime.UtcNow - lastStallOverlay).TotalSeconds < 60) return false; lastStallOverlay = DateTime.UtcNow; return true; }
    static bool FullReconnectAllowed() { if ((DateTime.UtcNow - lastFullReconnect).TotalSeconds < 60) return false; lastFullReconnect = DateTime.UtcNow; return true; }

    // Asks Windows' own two connection-test addresses (plain http, tiny answer). Only both failing means "no internet".
    static bool InternetOk()
    {
        string[] urls = { "http://www.msftconnecttest.com/connecttest.txt", "http://www.msftncsi.com/ncsi.txt" };
        foreach (string u in urls)
        {
            try
            {
                System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(u);
                rq.Timeout = 2500; rq.ReadWriteTimeout = 2500; rq.AllowAutoRedirect = false; rq.UserAgent = "AmitHelper";
                using (System.Net.HttpWebResponse rs = (System.Net.HttpWebResponse)rq.GetResponse()) { if ((int)rs.StatusCode == 200) return true; }
            }
            catch (Exception ex) { Log("Internet check: " + u + " did not answer (" + ex.Message + ")"); }
        }
        return false;
    }

    // closes the old listening page and starts a new one; true when the new page answers
    static bool FreshHost()
    {
        CloseHost();
        if (!EnsureHost()) return false;
        int waited = 0;
        while (!PageAlive() && waited < 15000) { Thread.Sleep(100); waited += 100; }
        return PageAlive();
    }

    // The listening page says sound is heard but no words come back ("notice" after 2 s; "restart:N" when it restarts its recognizer, N in a row).
    static void OnStalled(string text)
    {
        try
        {
            if (!(SessionActive() || dListen)) return;
            if ((coderMic || questionMic) && !SessionActive())   // 2.40: nothing would take the box down again; reconnect quietly if the words stop twice
            {
                int k = 0; if (text.StartsWith("restart:")) Int32.TryParse(text.Substring(8), out k);
                if (k >= 2 && !reconnecting && FullReconnectAllowed()) { reconnecting = true; ThreadPool.QueueUserWorkItem(delegate { FullReconnect(); }); }
                return;
            }
            if (text == "notice")
            {
                Log("Warning shown: sound heard, no words for 2 seconds");
                if (StallOverlayAllowed()) ShowOverlay("Amit hears you, but no words are coming back\nStill trying...");
                return;
            }
            if (text.StartsWith("restart:"))
            {
                int n = 0; Int32.TryParse(text.Substring(8), out n);
                if (StallOverlayAllowed()) ShowOverlay("Words stopped coming back\nReconnecting...");
                if (n >= 2 && !reconnecting && FullReconnectAllowed()) { reconnecting = true; ThreadPool.QueueUserWorkItem(delegate { FullReconnect(); }); }
            }
        }
        catch (Exception ex) { Log("OnStalled: " + ex.Message); }
    }

    static void FullReconnect()
    {
        try
        {
            Log("Dictation: words stopped twice in a row, reconnecting on a fresh listening page");
            bool quiet = (coderMic || questionMic) && !SessionActive();
            if (!InternetOk()) { if (quiet) return; ShowOverlay("Internet error\nDictation lost the connection to the internet.\nIt keeps trying."); HideOverlayLater(6000); return; }
            if (!FreshHost()) { if (quiet) return; ShowOverlay("Amit could not reconnect\nThe listening window did not start."); HideOverlayLater(5000); return; }
            Command("start");
            Log("Dictation: reconnected on a fresh listening page");
        }
        catch (Exception ex) { Log("FullReconnect: " + ex.Message); }
        finally { reconnecting = false; }
    }

    static void CloseHost()
    {
        Process h;
        lock (cmdLock) { h = host; host = null; hostGen++; pageWaiting = 0; pageSeen = DateTime.MinValue; }
        if (h == null) return;
        try { if (!h.HasExited) { h.CloseMainWindow(); if (!h.WaitForExit(1500)) h.Kill(); } } catch { }
    }

    static IntPtr FindHostWindow()
    {
        IntPtr found = IntPtr.Zero;
        try
        {
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                StringBuilder sb = new StringBuilder(256);
                GetWindowText(h, sb, 256);
                if (sb.ToString().IndexOf("Amit Live (listening)", StringComparison.OrdinalIgnoreCase) >= 0) { found = h; return false; }
                return true;
            }, IntPtr.Zero);
        }
        catch { }
        if (found != IntPtr.Zero && found != iconSetWhisperWnd) { iconSetWhisperWnd = found; SetWindowIconFromFile(found, iconWhisperPath, ref iconBigWhisper, ref iconSmallWhisper); }
        return found;
    }

    // Sets the size and place the window has when someone restores it from the taskbar, and leaves it minimized. (A browser app window
    // remembers its last size; the first version of it was small, so it opened tiny.)
    static void PlaceHostMinimized(IntPtr h)
    {
        try
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = Math.Min(wa.Width - 80, Math.Max(640, (int)(wa.Width * 0.32)));
            int ht = Math.Min(wa.Height - 80, Math.Max(760, (int)(wa.Height * 0.62)));
            WINDOWPLACEMENT wp = new WINDOWPLACEMENT();
            wp.length = Marshal.SizeOf(typeof(WINDOWPLACEMENT));
            wp.showCmd = 7;   // minimized, without taking focus
            wp.rcNormal.left = wa.Left + (wa.Width - w) / 2; wp.rcNormal.top = wa.Top + (wa.Height - ht) / 2;
            wp.rcNormal.right = wp.rcNormal.left + w; wp.rcNormal.bottom = wp.rcNormal.top + ht;
            SetWindowPlacement(h, ref wp);
        }
        catch { }
    }

    // Minimizes the listening window if it is showing. Returns true if it had to (it was not already minimized).
    static bool MinimizeHost()
    {
        bool changed = false;
        try { IntPtr hp = FindHostWindow(); if (hp != IntPtr.Zero && !IsIconic(hp)) { PlaceHostMinimized(hp); changed = true; } } catch { }
        try
        {
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                StringBuilder sb = new StringBuilder(256);
                GetWindowText(h, sb, 256);
                if (sb.ToString().IndexOf("Amit Live (listening)", StringComparison.OrdinalIgnoreCase) >= 0 && !IsIconic(h)) { ShowWindow(h, 7); changed = true; }   // minimize without taking focus
                return true;
            }, IntPtr.Zero);
        }
        catch { }
        return changed;
    }

    // For the first few seconds after the listening window starts: if it has come up anyway, minimize it, and give focus back to
    // the window the person was using (a new window grabs focus, and typed words would otherwise go into it).
    static void KeepHostHidden(IntPtr previous)
    {
        try
        {
            bool refocused = false, placed = false;
            for (int n = 0; n < 40; n++)
            {
                Thread.Sleep(150);
                if (!placed)
                {
                    IntPtr hw = FindHostWindow();
                    if (hw != IntPtr.Zero)
                    {
                        bool wasShowing = !IsIconic(hw);
                        PlaceHostMinimized(hw);
                        placed = true;
                        if (wasShowing && !refocused) { refocused = true; if (previous != IntPtr.Zero && !IsIconic(previous)) SetForegroundWindow(previous); }
                    }
                }
                if (MinimizeHost() && !refocused)
                {
                    refocused = true;
                    if (previous != IntPtr.Zero && !IsIconic(previous)) SetForegroundWindow(previous);
                }
                if (refocused && n > 6) { /* keep checking a little longer in case it reappears */ }
                if (refocused && n > 20) break;
            }
        }
        catch { }
    }

    static bool HostGone() { lock (cmdLock) { if (host == null) return true; try { return host.HasExited; } catch { return true; } } }

    // not used for the time the person chose (Keep ready): close the listening window so it does not hold memory for nothing
    static void IdleCheck()
    {
        try
        {
            // v1.56: while the Dictate window is listening the page must stay; if the window has been closed, stop listening
            if (dListen)
            {
                if (coderMic || questionMic || DateTime.UtcNow < questionPendingUntil) { lastUse = DateTime.UtcNow; return; }   // 2.56: also while a question window is starting   // 2.49: neither has a Dictate window; without this the question window cycled every 10 seconds   // 2.39: the Coding page's microphone has no Dictate window; it stays on until the person turns it off
                if (FindDictateWindowNow() == IntPtr.Zero) { dListen = false; Command("stop"); Log("The Dictate window is gone: listening stopped"); }
                else lastUse = DateTime.UtcNow;
                return;
            }
            int closeAfter = CloseAfterSeconds();
            // If the person asked for it to be kept ready but the window is gone (closed by hand, or it stopped), bring it back quietly.
            if (keepReady != "press" && enabled && micOk && HostGone() && (closeAfter == 0 || (DateTime.UtcNow - lastUse).TotalSeconds < closeAfter)) { EnsureHost(); return; }
            if (closeAfter == 0) return;   // "never": the person chose to keep it running all the time
            if ((DateTime.UtcNow - lastUse).TotalSeconds < closeAfter) return;
            lock (sync) { if (state != ST_IDLE) return; }
            if (host != null) { Log("Closing the idle listening page"); CloseHost(); }
        }
        catch { }
    }

    // =====================================================================================================
    //  Typing and clicking
    // =====================================================================================================
    static void InjectButton(bool down, bool up)
    {
        uint dn, upf, data = 0;
        switch (button)
        {
            case "middle": dn = 0x0020; upf = 0x0040; break;
            case "x1": dn = 0x0080; upf = 0x0100; data = 1; break;
            case "x2": dn = 0x0080; upf = 0x0100; data = 2; break;
            default: dn = 0x0008; upf = 0x0010; break;
        }
        List<INPUT> l = new List<INPUT>();
        if (down) l.Add(Mouse(dn, data));
        if (up) l.Add(Mouse(upf, data));
        SendInput((uint)l.Count, l.ToArray(), Marshal.SizeOf(typeof(INPUT)));
    }
    static void InjectLeft()
    {
        INPUT[] a = new INPUT[] { Mouse(0x0002, 0), Mouse(0x0004, 0) };
        SendInput(2, a, Marshal.SizeOf(typeof(INPUT)));
    }
    static INPUT Mouse(uint flags, uint data)
    {
        INPUT i = new INPUT(); i.type = 0;
        i.u.mi.dwFlags = flags; i.u.mi.mouseData = data; i.u.mi.dwExtraInfo = MARK;
        return i;
    }

    public static Action<string> TestSink;   // tests only: when set, text is handed here instead of being typed into a window

    // How text reaches the window that has focus:
    //   0 = all characters in one batch (fast; works in nearly every program)
    //   1 = one character at a time with a short pause (Notepad and some Store apps drop or garble characters that arrive too fast:
    //       measured in a fresh Notepad: all at once 3 of 8 correct, 3 ms apart 7 of 8, 10 ms apart 8 of 8)
    static int typeMode = 0;
    static int typeDelayMs = 12;
    static bool typeModeDecided = false;

    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    static string ProcessNameOf(IntPtr h) { try { uint pid; GetWindowThreadProcessId(h, out pid); return Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant(); } catch { return ""; } }
    static bool SlowInputApp(string name) { return name == "notepad" || name == "applicationframehost" || name == "stickynotes"; }

    // Decide, once per dictation, how to type into the window that has focus.
    static void AutoTypeMode()
    {
        if (typeModeDecided || TestSink != null) return;
        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero || IsAmitHelperWindow(WindowTitle(fg))) return;
        string n = ProcessNameOf(fg);
        typeMode = SlowInputApp(n) ? 1 : 0; typeModeDecided = true;
        Log("Typing into " + (n.Length > 0 ? n : "an unknown program") + ": " + (typeMode == 1 ? "paced, one character at a time" : "normal"));
    }

    static bool TypeText(string s)   // 3.32: false when Windows took fewer keystrokes than were sent
    {
        if (String.IsNullOrEmpty(s)) return true;
        if (TestSink != null) { TestSink(s); return true; }
        AutoTypeMode();
        bool allOk = true;
        if (typeMode == 1)
        {
            int size1 = Marshal.SizeOf(typeof(INPUT));
            foreach (char c in s)
            {
                if (c == '\r' || c == '\n') continue;
                INPUT[] one = new INPUT[2];
                one[0].type = 1; one[0].u.ki.wScan = c; one[0].u.ki.dwFlags = 0x0004; one[0].u.ki.dwExtraInfo = MARK;
                one[1].type = 1; one[1].u.ki.wScan = c; one[1].u.ki.dwFlags = 0x0004 | 0x0002; one[1].u.ki.dwExtraInfo = MARK;
                if (SendInput(2, one, size1) != 2) allOk = false;
                Thread.Sleep(typeDelayMs);
            }
            return allOk;
        }
        List<INPUT> l = new List<INPUT>();
        foreach (char c in s)
        {
            if (c == '\r' || c == '\n') continue;
            INPUT d = new INPUT(); d.type = 1; d.u.ki.wScan = c; d.u.ki.dwFlags = 0x0004; d.u.ki.dwExtraInfo = MARK;
            INPUT u = new INPUT(); u.type = 1; u.u.ki.wScan = c; u.u.ki.dwFlags = 0x0004 | 0x0002; u.u.ki.dwExtraInfo = MARK;
            l.Add(d); l.Add(u);
        }
        int size = Marshal.SizeOf(typeof(INPUT));
        for (int i = 0; i < l.Count; i += 120)
        {
            int n = Math.Min(120, l.Count - i);
            INPUT[] chunk = new INPUT[n];
            l.CopyTo(i, chunk, 0, n);
            if (SendInput((uint)n, chunk, size) != (uint)n) allOk = false;
            if (l.Count > 120) Thread.Sleep(4);
        }
        return allOk;
    }

    // 2.82: where dictation is meant to type (set once the spot was checked to be a real text box)
    static volatile bool dictBoxOk = false;
    static volatile int dictBoxX = 0, dictBoxY = 0;

    // the same question as IsEditableAt, silently (no log, no side effects): used to look around the pointer
    static bool EditableQuiet(int x, int y)
    {
        bool result = false;
        Thread th = new Thread(delegate ()
        {
            try
            {
                AutomationElement el = AutomationElement.FromPoint(new System.Windows.Point(x, y));
                if (el == null) return;
                if (el.Current.ControlType == ControlType.Edit) { result = true; return; }
                object vp;
                if (el.TryGetCurrentPattern(ValuePattern.Pattern, out vp)) result = !((ValuePattern)vp).Current.IsReadOnly;
                if (!result && el.Current.ControlType == ControlType.Document)
                {
                    string cls = el.Current.ClassName ?? "";
                    if (cls.IndexOf("edit", StringComparison.OrdinalIgnoreCase) >= 0) result = true;
                }
            }
            catch { }
        });
        th.IsBackground = true;
        th.Start();
        if (!th.Join(250)) return false;
        return result;
    }

    // 2.82 (Ryan 2026-12-04: "if it's close to a text box, go ahead and put it in the text box"): look in rings around the pointer, nearest first, for a text box
    static bool FindEditableNear(int x, int y, out int nx, out int ny)
    {
        nx = x; ny = y;
        int[] radii = new int[] { 14, 28, 44, 64, 90 };
        int[,] dirs = new int[,] { { 0, 1 }, { 0, -1 }, { 1, 0 }, { -1, 0 }, { 1, 1 }, { -1, 1 }, { 1, -1 }, { -1, -1 } };   // below first: a chat box is usually just under the pointer
        int started = Environment.TickCount;
        foreach (int r in radii)
        {
            for (int d = 0; d < 8; d++)
            {
                if (Environment.TickCount - started > 2500) return false;
                int px = x + dirs[d, 0] * (dirs[d, 0] != 0 && dirs[d, 1] != 0 ? (r * 7 / 10) : r);
                int py = y + dirs[d, 1] * (dirs[d, 0] != 0 && dirs[d, 1] != 0 ? (r * 7 / 10) : r);
                if (EditableQuiet(px, py)) { nx = px; ny = py; return true; }
            }
        }
        return false;
    }

    // click once at a spot that was checked to be a text box, then put the pointer back where it was
    static void ClickIntoBox(int x, int y)
    {
        try
        {
            Point back = Cursor.Position;
            Cursor.Position = new Point(x, y);
            Thread.Sleep(60);
            InjectLeft();
            Thread.Sleep(150);
            Cursor.Position = back;
        }
        catch (Exception ex) { Log("ClickIntoBox: " + ex.Message); }
    }

    // Is there a text box under the pointer? Windows accessibility can say (it can be slow or hang, so it gets 400 ms).
    static bool IsEditableAt(int x, int y)
    {
        bool result = false;
        string seen = "nothing";
        Thread th = new Thread(delegate ()
        {
            try
            {
                AutomationElement el = AutomationElement.FromPoint(new System.Windows.Point(x, y));
                if (el == null) return;
                seen = el.Current.ControlType.ProgrammaticName;
                lastTargetName = el.Current.Name ?? "";
                if (el.Current.ControlType == ControlType.Edit) { result = true; return; }
                object vp;
                if (el.TryGetCurrentPattern(ValuePattern.Pattern, out vp)) result = !((ValuePattern)vp).Current.IsReadOnly;
                // Multi-line boxes (Notepad, Word-style editors, WinForms) are reported as a "Document" whose window class says Edit
                if (!result && el.Current.ControlType == ControlType.Document)
                {
                    string cls = el.Current.ClassName ?? "";
                    seen += " " + cls;
                    if (cls.IndexOf("edit", StringComparison.OrdinalIgnoreCase) >= 0) result = true;
                }
            }
            catch (Exception ex) { seen = "error " + ex.Message; }
        });
        th.IsBackground = true;
        th.Start();
        if (!th.Join(400)) { Log("Press at " + x + "," + y + ": accessibility check took too long, no click-first"); return false; }
        Log("Press at " + x + "," + y + ": under the pointer is " + seen + " \"" + lastTargetName + "\"" + (result ? " (a text box: clicking into it first)" : " (not a text box: typing where the cursor already is)"));
        return result;
    }

    // =====================================================================================================
    //  The box next to the cursor
    // =====================================================================================================
    class OverlayForm : Form
    {
        Label lblTitle, lblBody;
        PictureBox pic;
        FlowLayoutPanel head, bodyPanel;
        static readonly Color Dark = Color.FromArgb(24, 26, 32);
        // The round badge for one icon file, drawn ONCE at its exact size, over gold, so the soft edge blends into gold and not into the dark card (which looked like a
        // blurry black rim). The icon's gold ring sits about 1.5% inside its picture, so it is drawn slightly larger to reach the edge. Kept per file.
        static readonly Dictionary<string, Bitmap> badges = new Dictionary<string, Bitmap>();
        static Bitmap BadgeFor(string path, int S)
        {
            if (path == null || !File.Exists(path)) return null;
            Bitmap have;
            if (badges.TryGetValue(path, out have)) return have;
            using (Bitmap src = new Bitmap(path))
            {
                Bitmap b = new Bitmap(S, S);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.FromArgb(212, 175, 55));
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    float d = S * 4f / 256f;
                    g.DrawImage(src, new RectangleF(-d, -d, S + 2 * d, S + 2 * d));
                    // a thin gold rim over the very edge, so no dark or half-blended pixel can show around the circle
                    using (Pen rim = new Pen(Color.FromArgb(212, 175, 55), 3.4f)) { g.DrawEllipse(rim, 1.7f, 1.7f, S - 3.4f, S - 3.4f); }
                }
                badges[path] = b;
                return b;
            }
        }

        // Which icon a message belongs to: dictation messages show the microphone, Read messages the speaker, everything else (Ask Amit) the Amit icon.
        static string IconForTitle(string title)
        {
            string t = title ?? "";
            string f = null;
            if (t.StartsWith("Read ") || t.StartsWith("That is a ")) f = iconReadPath;
            else if (t.StartsWith("Amit is listening") || t.StartsWith("Amit is dictating") || t.StartsWith("Amit heard") || t.StartsWith("Amit did not hear") || t.StartsWith("Amit cannot")
                || t.StartsWith("Amit could not start") || t.StartsWith("Amit was not ready") || t.StartsWith("Amit is getting ready")
                || t.StartsWith("That is not a text box") || t == "Done") f = iconWhisperPath;
            return (f != null && File.Exists(f)) ? f : iconPath;
        }

        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Dark; Opacity = 0.96;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(0);
            // The window is cut to a shape (see ApplyShape): Amit's icon floats on its own, and only the words get a dark card behind them.
            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.FlowDirection = FlowDirection.TopDown; flow.WrapContents = false;
            flow.AutoSize = true; flow.AutoSizeMode = AutoSizeMode.GrowAndShrink; flow.Margin = new Padding(0); flow.Padding = new Padding(0); flow.BackColor = Dark;
            head = new FlowLayoutPanel();
            head.FlowDirection = FlowDirection.LeftToRight; head.WrapContents = false;
            head.AutoSize = true; head.AutoSizeMode = AutoSizeMode.GrowAndShrink; head.Margin = new Padding(0, 0, 0, 6); head.Padding = new Padding(0); head.BackColor = Dark;
            pic = new PictureBox();
            pic.SizeMode = PictureBoxSizeMode.Zoom; pic.Size = new Size(60, 60); pic.Margin = new Padding(0, 0, 8, 0); pic.BackColor = Dark;
            try
            {
                Bitmap b0 = BadgeFor(iconPath, pic.Width);
                if (b0 != null) { pic.Image = b0; pic.SizeMode = PictureBoxSizeMode.Normal; pic.BackColor = Color.FromArgb(212, 175, 55); }
            }
            catch (Exception ex) { Log("Box icon not loaded: " + ex.Message); }
            lblTitle = new Label();
            lblTitle.AutoSize = true; lblTitle.Margin = new Padding(0, 8, 0, 0); lblTitle.Padding = new Padding(12, 6, 12, 6); lblTitle.BackColor = Dark;
            lblTitle.ForeColor = Color.FromArgb(232, 201, 106); lblTitle.Font = new Font("Segoe UI Semibold", 13f);
            bodyPanel = new FlowLayoutPanel();
            bodyPanel.FlowDirection = FlowDirection.TopDown; bodyPanel.WrapContents = false;
            bodyPanel.AutoSize = true; bodyPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink; bodyPanel.Margin = new Padding(0); bodyPanel.Padding = new Padding(18, 12, 18, 12); bodyPanel.BackColor = Dark;
            lblBody = new Label();
            lblBody.AutoSize = true; lblBody.Margin = new Padding(0); lblBody.MaximumSize = new Size(760, 0); lblBody.BackColor = Dark;
            lblBody.ForeColor = Color.FromArgb(240, 238, 230); lblBody.Font = new Font("Segoe UI", 17f);
            if (pic.Image != null) head.Controls.Add(pic);
            head.Controls.Add(lblTitle);
            bodyPanel.Controls.Add(lblBody);
            flow.Controls.Add(head); flow.Controls.Add(bodyPanel);
            Controls.Add(flow);
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000020; return cp; }   // no focus, no taskbar button, clicks pass through
        }

        // where a control sits inside this window
        Rectangle InForm(Control c)
        {
            Point p = Point.Empty;
            for (Control x = c; x != null && x != this; x = x.Parent) p.Offset(x.Left, x.Top);
            return new Rectangle(p, c.Size);
        }

        // Cut the window to its outline: a circle for the icon, a box for the title (when there is one), a box for the words.
        // Everything else is see-through.
        void ApplyShape()
        {
            GraphicsPath gp = new GraphicsPath();
            if (pic.Image != null && head.Visible) gp.AddEllipse(InForm(pic));
            if (lblTitle.Visible) gp.AddRectangle(InForm(lblTitle));
            if (bodyPanel.Visible) gp.AddRectangle(InForm(bodyPanel));
            if (gp.PointCount == 0) gp.AddRectangle(new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)));
            Region old = Region;
            Region = new Region(gp);
            if (old != null) old.Dispose();
            gp.Dispose();
        }

        // a picture of the box as it looks (see-through parts shown light grey), for the self-test
        public Bitmap Snapshot()
        {
            using (Bitmap raw = new Bitmap(Width, Height))
            {
                DrawToBitmap(raw, new Rectangle(0, 0, Width, Height));
                Bitmap outp = new Bitmap(Width, Height);
                using (Graphics g = Graphics.FromImage(outp))
                {
                    g.Clear(Color.FromArgb(235, 235, 235));
                    if (Region != null) g.SetClip(Region, CombineMode.Replace);
                    g.DrawImage(raw, 0, 0);
                }
                return outp;
            }
        }

        // ---- v1.56: dictating into a text box shows only a small microphone beside it (no words, no title): dim while Amit is getting ready,
        // blinking green once it is really listening. The words appear only in the text box.
        bool micMode = false, micOnNow = false, micPhase = false;
        System.Windows.Forms.Timer blinkTimer;
        Bitmap micDim, micGlow, micPlain;
        const int MicSize = 40, MicRing = 4;
        // the gold microphone on its black circle, with a band around it: black when off, green when listening (so the green ring blinks around the microphone).
        // The icon file is read with the Windows icon loader (the same one that sets the taskbar icons): the normal image loader cannot read this file.
        void BuildMic()
        {
            if (micPlain != null) return;
            Bitmap src = null;
            try
            {
                if (iconWhisperPath != null && File.Exists(iconWhisperPath))
                {
                    IntPtr hi = LoadImage(IntPtr.Zero, iconWhisperPath, 1, 64, 64, 0x10);   // IMAGE_ICON, from file
                    if (hi != IntPtr.Zero) { using (Icon ic = Icon.FromHandle(hi)) { src = new Bitmap(ic.ToBitmap()); } }
                }
            }
            catch (Exception ex) { Log("Microphone badge: " + ex.Message); }
            Bitmap plain = new Bitmap(MicSize, MicSize);
            using (Graphics g = Graphics.FromImage(plain))
            {
                g.Clear(Dark);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.SmoothingMode = SmoothingMode.HighQuality; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                int inner = MicSize - 2 * MicRing;
                if (src != null) g.DrawImage(src, new RectangleF(MicRing, MicRing, inner, inner));
                else using (Pen rim = new Pen(Color.FromArgb(212, 175, 55), 2f)) { g.DrawEllipse(rim, MicRing + 1f, MicRing + 1f, inner - 2f, inner - 2f); }
            }
            Bitmap glow = new Bitmap(plain);
            using (Graphics g = Graphics.FromImage(glow))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                using (Pen gp = new Pen(Color.FromArgb(62, 207, 110), (float)MicRing)) { g.DrawEllipse(gp, MicRing / 2f, MicRing / 2f, MicSize - (float)MicRing, MicSize - (float)MicRing); }
            }
            Bitmap dim = new Bitmap(plain);
            using (Graphics g = Graphics.FromImage(dim))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(125, 40, 42, 50))) { g.FillEllipse(sb, 0, 0, MicSize, MicSize); }
            }
            if (src != null) src.Dispose();
            micPlain = plain; micGlow = glow; micDim = dim;
        }
        void SetMic(bool listening)
        {
            if (micMode && Visible && micOnNow == listening) return;   // nothing changed: leave the blink running
            BuildMic();
            bool entering = !micMode || !Visible;
            if (entering)
            {
                micMode = true;
                pic.SizeMode = PictureBoxSizeMode.Normal; pic.Size = new Size(MicSize, MicSize); pic.Margin = new Padding(0); pic.BackColor = Dark;
                lblTitle.Visible = false; bodyPanel.Visible = false; head.Visible = true; head.Margin = new Padding(0);
                if (blinkTimer == null)
                {
                    blinkTimer = new System.Windows.Forms.Timer(); blinkTimer.Interval = 520;
                    blinkTimer.Tick += delegate { if (micMode && micOnNow && Visible) { micPhase = !micPhase; pic.Image = micPhase ? micGlow : micPlain; } };
                }
            }
            micOnNow = listening;
            if (listening) { micPhase = true; pic.Image = micGlow; blinkTimer.Start(); }
            else { blinkTimer.Stop(); pic.Image = micDim; }
            PerformLayout();
            if (entering)
            {
                Rectangle wa = Screen.FromPoint(new Point(micAnchorX, micAnchorY)).WorkingArea;
                int x = micAnchorX + 14, y = micAnchorY + 22;
                Size sz = PreferredSize;
                if (x + sz.Width > wa.Right) x = wa.Right - sz.Width - 4;
                if (y + sz.Height > wa.Bottom) y = micAnchorY - sz.Height - 12;
                Location = new Point(Math.Max(wa.Left, x), Math.Max(wa.Top, y));
            }
            if (!Visible) Show();
            PerformLayout();
            ApplyShape();
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        }
        void LeaveMic()
        {
            micMode = false; micOnNow = false;
            if (blinkTimer != null) blinkTimer.Stop();
            pic.Size = new Size(60, 60); pic.Margin = new Padding(0, 0, 8, 0);
            head.Margin = new Padding(0, 0, 0, 6);
        }

        public void SetMsg(string t)
        {
            if (t.StartsWith("@@MIC", StringComparison.Ordinal)) { SetMic(t == "@@MICON"); return; }
            if (micMode) LeaveMic();
            // the first line is the title; anything after a line break is the body
            int nl = t.IndexOf('\n');
            string title = nl < 0 ? t : t.Substring(0, nl);
            try { Bitmap nb = BadgeFor(IconForTitle(title), pic.Width); if (nb != null && !object.ReferenceEquals(pic.Image, nb)) pic.Image = nb; } catch { }
            bool iconSaysIt = false;   // v1.43: the icon is now a microphone, not Amit's own, so the words "Amit is listening" / "Amit is dictating" always show beside it
            lblTitle.Text = iconSaysIt ? "" : title;
            lblTitle.Visible = !iconSaysIt;
            lblBody.Text = nl < 0 ? "" : t.Substring(nl + 1);
            bodyPanel.Visible = lblBody.Text.Length > 0;
            head.Visible = pic.Image != null || lblTitle.Visible;
            PerformLayout();
            Point p = Cursor.Position;
            Rectangle wa = Screen.FromPoint(p).WorkingArea;
            int x = p.X + 18, y = p.Y + 26;
            Size sz = PreferredSize;
            if (x + sz.Width > wa.Right) x = wa.Right - sz.Width - 4;
            if (y + sz.Height > wa.Bottom) y = p.Y - sz.Height - 12;
            Location = new Point(Math.Max(wa.Left, x), Math.Max(wa.Top, y));
            if (!Visible) Show();
            PerformLayout();
            ApplyShape();
            // "Always on top" is not kept by a window shown this way (measured: the box was visible but sat BEHIND Edge), so ask for it every time.
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // HWND_TOPMOST, no move, no resize, no activation
        }
    }
    static OverlayForm overlay;
    static Thread overlayThread;
    static readonly ManualResetEvent overlayReady = new ManualResetEvent(false);
    static long hideToken = 0;

    static void EnsureOverlay()
    {
        if (overlayThread != null) { overlayReady.WaitOne(2000); return; }
        lock (sync)
        {
            if (overlayThread != null) return;
            overlayThread = new Thread(delegate ()
            {
                try
                {
                    overlay = new OverlayForm();
                    IntPtr h = overlay.Handle;
                    // The helper is started as a hidden process, and Windows gives the FIRST window such a process shows the "hidden"
                    // setting it was started with, so the live-words box never appeared (measured). Use up that first call on the
                    // box while it is off-screen, so every real showing afterwards works.
                    overlay.Location = new Point(-32000, -32000);
                    ShowWindow(h, 4);   // SW_SHOWNOACTIVATE
                    ShowWindow(h, 0);   // SW_HIDE
                    overlayReady.Set();
                    Application.Run();
                }
                catch (Exception ex) { Log("Overlay: " + ex.Message); }
            });
            overlayThread.IsBackground = true;
            overlayThread.SetApartmentState(ApartmentState.STA);
            overlayThread.Start();
        }
        overlayReady.WaitOne(3000);
    }

    // v1.56: while dictating into a text box (micOnlyMode) the usual "Amit is listening / dictating" box is replaced by a small microphone: dim while getting
    // ready, blinking green while listening, gone when it ends. Words and "Amit heard you" never show; real problems (no microphone, cannot type there) still do.
    static volatile bool micOnlyMode = false;
    static int micAnchorX, micAnchorY;
    // 3.31: the question Voice is waiting on ("Did you mean ..." or "Run X?"). Listening for the answer used to paint over it at once, so it was never seen.
    static volatile string voiceQuestion = "";
    static string KeepVoiceQuestion(string text)
    {
        if (!voiceMode || voicePhase < 2 || voiceQuestion.Length == 0 || text == null) return text;
        if (text.StartsWith("Amit is getting ready", StringComparison.Ordinal)) return voiceQuestion + "\nGetting ready...";
        if (text == "@@MICON" || text.StartsWith("Amit is listening", StringComparison.Ordinal)) return voiceQuestion + "\nListening now";
        return text;
    }
    static void ShowOverlay(string text)
    {
        try
        {
            text = KeepVoiceQuestion(text);
            if (micOnlyMode && !voiceMode && text != null)
            {
                if (text.StartsWith("Amit is getting ready", StringComparison.Ordinal)) text = "@@MICWAIT";
                else if (text.StartsWith("Amit is listening", StringComparison.Ordinal) || text.StartsWith("Amit is dictating", StringComparison.Ordinal)) text = "@@MICON";
                else if (text == "Amit heard you" || text.StartsWith("Amit heard you\n", StringComparison.Ordinal) || text.StartsWith("Amit did not hear anything", StringComparison.Ordinal))
                { Interlocked.Increment(ref hideToken); HideOverlay(); return; }
            }
            Interlocked.Increment(ref hideToken);
            EnsureOverlay();
            OverlayForm f = overlay;
            if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { f.SetMsg(text); }));
        }
        catch { }
    }
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr h, int index);

    // Self-test of the live-words box from inside the running helper: shows it, then reports what Windows says about it.
    public static string TestOverlay(string msg)
    {
        try
        {
            ShowOverlay("Amit is listening\nThis is the live words box");
            Thread.Sleep(700);
            OverlayForm f = overlay;
            if (f == null || !f.IsHandleCreated) return "no box window was created";
            string r = "";
            f.Invoke(new Action(delegate
            {
                Rectangle b = f.Bounds;
                int ex = GetWindowLong(f.Handle, -20);
                try { using (Bitmap pngBmp = f.Snapshot()) { pngBmp.Save(Path.Combine(Path.GetDirectoryName(logPath), "whisper_box_test.png"), System.Drawing.Imaging.ImageFormat.Png); } } catch { }
                r = "windowVisible=" + IsWindowVisible(f.Handle) + ";formVisible=" + f.Visible + ";bounds=" + b.X + "," + b.Y + "," + b.Width + "x" + b.Height + ";topmost=" + ((ex & 0x8) != 0);
            }));
            HideOverlayLater(7000);
            return r;
        }
        catch (Exception ex) { return "error: " + ex.Message; }
    }

    static void HideOverlay()
    {
        try { OverlayForm f = overlay; if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { f.Hide(); })); } catch { }
    }
    static void HideOverlayLater(int ms)
    {
        long t = Interlocked.Read(ref hideToken);
        System.Threading.Timer tm = null;
        tm = new System.Threading.Timer(delegate { if (Interlocked.Read(ref hideToken) == t) HideOverlay(); if (tm != null) tm.Dispose(); }, null, ms, Timeout.Infinite);
    }

    // =====================================================================================================
    //  Amit Live (v1.05): the ring of choices around the pointer
    // =====================================================================================================
    class LiveItem
    {
        public string Id, Label, Caption;
        public string Icon = "";   // 2.21: for a bar button, the button's OWN icon from the bar (an emoji or an imported picture "img:<8 hex>"); read from bar_icons.txt, never saved in ring_sets.txt
        public string Kind = "builtin", Arg = "", Glyph = "";   // 2.18: Kind builtin | bar (Arg = profile TAB button) | menu (Arg = a menu id from MenuList); Glyph = a built-in picture id or a letter
        public LiveItem(string id, string label, string caption) { Id = id; Label = label; Caption = caption; }
    }

    // 2.18 AURORA SETS (Ryan, 2026-11-22): the ring shows whichever set the person picked. The file ring_sets.txt (in %LOCALAPPDATA%\AmitComputerHealth) holds the person's own sets;
    // the set called Default is always there and is ALWAYS the five built-in choices: nobody changes it (2.59, Ryan 2026-12-01); only a new Helper release can. A changed Default from before 2.59 is kept as "My Aurora". A set lists only what the person wants: built-ins, any bar button, any listed menu.
    //   active<TAB>Set name                       which set the ring shows (missing or unknown = Default)
    //   set<TAB>Set name                          starts a set
    //   builtin<TAB>dictate|showamit|voice|talk|mobile
    //   bar<TAB>Profile<TAB>Button name<TAB>icon  (icon optional: a built-in picture id or one letter; none = the first letter of the name)
    //   menu<TAB>menu id<TAB>Label<TAB>icon       (a menu from the Helper's own list, see MenuList)
    // At most 10 per set. Lines starting with # are notes. Read each time the ring opens, so a change shows the next time.
    const int LiveMaxItems = 10;
    static string RingSetsFile() { return Path.Combine(Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "", "AmitComputerHealth"), "ring_sets.txt"); }
    // 3.37 RING PROFILES (Ryan, 2026-12-31): the ring shows one of the person's own bar profiles, Aurora unless they chose another. The choice is made in the Hub (saved to their account)
    // and kept here in ring_profile.txt; the mouse wheel on the open ring steps through the profiles. Sets made in the old editor (ring_sets.txt) keep working until a profile is chosen.
    static string RingProfileFile() { return Path.Combine(Path.GetDirectoryName(RingSetsFile()), "ring_profile.txt"); }
    static bool LegacyRing()
    {
        return !File.Exists(RingProfileFile()) && File.Exists(RingSetsFile()) && !ReadRingSets(RingSetsFile()).Active.Equals("Default", StringComparison.OrdinalIgnoreCase);
    }
    static List<string> RingProfileNames()
    {
        List<string> r = new List<string>();
        try
        {
            string f = Path.Combine(Path.GetDirectoryName(RingSetsFile()), "bar_buttons.txt");
            if (File.Exists(f))
                foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
                {
                    string[] a = line.Split('\t');
                    if (a.Length >= 2 && a[0].Trim().Length > 0 && a[1].Trim().Length > 0 && !r.Contains(a[0].Trim())) r.Add(a[0].Trim());
                }
        }
        catch (Exception ex) { Log("Ring profiles: " + ex.Message); }
        return r;
    }
    static string CurrentRingProfile(List<string> names)
    {
        string want = "";
        try { if (File.Exists(RingProfileFile())) want = File.ReadAllText(RingProfileFile(), Encoding.UTF8).Trim(); } catch { }
        foreach (string n in names) if (n.Equals(want, StringComparison.OrdinalIgnoreCase)) return n;
        foreach (string n in names) if (n.Equals("Aurora", StringComparison.OrdinalIgnoreCase)) return n;
        return null;
    }
    // a profile as ring wedges (the first 10). Aurora's own five keep their drawings and start straight from the pointer.
    static List<LiveItem> ProfileRing(string profile)
    {
        List<LiveItem> res = new List<LiveItem>(), std = DefaultLiveItems();
        bool aurora = profile.Equals("Aurora", StringComparison.OrdinalIgnoreCase);
        foreach (string nm in ProfileButtons(profile))
        {
            if (res.Count >= LiveMaxItems) break;
            if (nm.Equals("Change my Aurora", StringComparison.OrdinalIgnoreCase)) continue;   // 3.38: the editor lives on the bar at the right, never on the ring (Ryan, 2026-12-31)
            LiveItem it = null;
            if (aurora) foreach (LiveItem d in std) if (d.Label.Equals(nm, StringComparison.OrdinalIgnoreCase)) it = d;
            res.Add(it ?? MakeBarItem(profile, nm, ""));
        }
        return res.Count > 0 ? res : std;
    }
    static List<LiveItem> LoadLiveItems()
    {
        if (LegacyRing()) return LoadLiveItemsFrom(RingSetsFile(), null);
        string n = CurrentRingProfile(RingProfileNames());
        return n == null ? DefaultLiveItems() : ProfileRing(n);
    }
    class RingSetFile
    {
        public string Active = "Default";
        public List<string> Names = new List<string>();
        public Dictionary<string, List<LiveItem>> Sets = new Dictionary<string, List<LiveItem>>(StringComparer.OrdinalIgnoreCase);
    }
    static LiveItem CopyLiveItem(LiveItem s)
    {
        LiveItem c = new LiveItem(s.Id, s.Label, s.Caption); c.Kind = s.Kind; c.Arg = s.Arg; c.Glyph = s.Glyph; return c;
    }
    static LiveItem MakeBarItem(string profile, string name, string glyph)
    {
        LiveItem it = new LiveItem("bar:" + profile + "/" + name, name, "");
        it.Kind = "bar"; it.Arg = profile + "\t" + name; it.Glyph = glyph ?? "";
        return it;
    }
    static LiveItem MakeMenuItem(string menuId, string label, string glyph)
    {
        LiveItem it = new LiveItem("menu:" + menuId, label, "");
        it.Kind = "menu"; it.Arg = menuId; it.Glyph = glyph ?? "";
        return it;
    }
    // 2.22 A WHOLE PROFILE ON THE RING (Ryan, 2026-11-22): a set may hold the line "profile<TAB>Name". The ring then shows every button of that bar profile, in the profile's order (up to 10),
    // and follows the profile by itself: add, rename or remove a button in the Hub and the ring changes the next time it opens. The set keeps only the profile's name.
    static LiveItem MakeProfileItem(string profile)
    {
        LiveItem it = new LiveItem("profile:" + profile, "All of " + profile + " (follows it)", "");
        it.Kind = "profile"; it.Arg = profile;
        return it;
    }
    static List<string> ProfileButtons(string profile)
    {
        List<string> r = new List<string>();
        try
        {
            string f = Path.Combine(Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "", "AmitComputerHealth"), "bar_buttons.txt");
            if (File.Exists(f))
                foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
                {
                    string[] a = line.TrimEnd('\r', '\n').Split('\t');
                    if (a.Length >= 2 && a[0].Trim().Equals(profile, StringComparison.OrdinalIgnoreCase) && a[1].Trim().Length > 0 && !r.Contains(a[1].Trim())) r.Add(a[1].Trim());
                }
        }
        catch { }
        return r;
    }
    // what the ring really draws: the set with each profile marker replaced by that profile's buttons (never more than LiveMaxItems, no button twice)
    static List<LiveItem> ExpandProfiles(List<LiveItem> src)
    {
        bool any = false; foreach (LiveItem x in src) if (x.Kind == "profile") any = true;
        if (!any) return src;
        List<LiveItem> res = new List<LiveItem>();
        foreach (LiveItem it in src)
        {
            if (it.Kind == "profile")
            {
                foreach (string nm in ProfileButtons(it.Arg))
                {
                    if (res.Count >= LiveMaxItems) break;
                    LiveItem b = MakeBarItem(it.Arg, nm, "");
                    bool dup = false; foreach (LiveItem y in res) if (y.Id == b.Id) dup = true;
                    if (!dup) res.Add(b);
                }
            }
            else if (res.Count < LiveMaxItems) res.Add(it);
        }
        return res;
    }
    // Reads ring_sets.txt. A missing or unreadable file is just the Default set. Default is always there (the five built-in choices unless the person changed it).
    static RingSetFile ReadRingSets(string file)
    {
        RingSetFile rs = new RingSetFile();
        try
        {
            if (File.Exists(file))
            {
                string cur = "";
                List<LiveItem> defs = DefaultLiveItems();
                foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
                {
                    string line = raw.TrimEnd('\r', '\n');
                    if (line.Trim().Length == 0 || line.TrimStart().StartsWith("#")) continue;
                    string[] p = line.Split('\t');
                    string k = p[0].Trim().ToLowerInvariant();
                    if (k == "active" && p.Length > 1) { rs.Active = p[1].Trim(); continue; }
                    if (k == "set" && p.Length > 1)
                    {
                        cur = p[1].Trim();
                        if (cur.Length > 0 && !rs.Sets.ContainsKey(cur)) { rs.Sets[cur] = new List<LiveItem>(); rs.Names.Add(cur); }
                        continue;
                    }
                    if (cur.Length == 0 || !rs.Sets.ContainsKey(cur) || rs.Sets[cur].Count >= LiveMaxItems) continue;
                    List<LiveItem> l = rs.Sets[cur];
                    if (k == "builtin" && p.Length > 1)
                    {
                        foreach (LiveItem d in defs) if (d.Id == p[1].Trim().ToLowerInvariant()) { l.Add(CopyLiveItem(d)); break; }
                    }
                    else if (k == "bar" && p.Length > 2 && p[1].Trim().Length > 0 && p[2].Trim().Length > 0)
                        l.Add(MakeBarItem(p[1].Trim(), p[2].Trim(), p.Length > 3 ? p[3].Trim() : ""));
                    else if (k == "profile" && p.Length > 1 && p[1].Trim().Length > 0)
                        l.Add(MakeProfileItem(p[1].Trim()));
                    else if (k == "menu" && p.Length > 2 && p[1].Trim().Length > 0 && p[2].Trim().Length > 0)
                        l.Add(MakeMenuItem(p[1].Trim(), p[2].Trim(), p.Length > 3 ? p[3].Trim() : ""));
                }
            }
        }
        catch (Exception ex) { Log("Aurora sets: could not read ring_sets.txt (" + ex.Message + "); the default ring is used"); }
        if (!rs.Sets.ContainsKey("Default")) { rs.Sets["Default"] = DefaultLiveItems(); rs.Names.Insert(0, "Default"); }
        else LockDefaultSet(rs);
        if (!rs.Sets.ContainsKey(rs.Active)) rs.Active = "Default";
        return rs;
    }
    // 2.59: Default is the same for everyone. If the file holds a different Default (made before 2.59, or typed in by hand), that ring is kept under the name "My Aurora"
    // (and stays on the ring if it was the one in use), and Default goes back to the built-in choices.
    static void LockDefaultSet(RingSetFile rs)
    {
        List<LiveItem> had = rs.Sets["Default"], std = DefaultLiveItems();
        bool same = had.Count == std.Count;
        for (int i = 0; same && i < std.Count; i++) if (had[i].Id != std[i].Id) same = false;
        if (!same && had.Count > 0)
        {
            string name = "My Aurora"; int k = 2;
            while (rs.Sets.ContainsKey(name)) name = "My Aurora " + k++;
            int at = 0; for (int i = 0; i < rs.Names.Count; i++) if (rs.Names[i].Equals("Default", StringComparison.OrdinalIgnoreCase)) at = i;
            rs.Sets[name] = had; rs.Names.Insert(at + 1, name);
            if (rs.Active.Equals("Default", StringComparison.OrdinalIgnoreCase)) rs.Active = name;
        }
        rs.Sets["Default"] = std;
    }
    static bool WriteRingSets(string file, RingSetFile rs)
    {
        try
        {
            StringBuilder b = new StringBuilder();
            b.Append("# Aurora sets. Written by the Aurora editor; it can also be edited by hand (fields are separated by a TAB).\r\n");
            b.Append("# builtin<TAB>id   |   bar<TAB>Profile<TAB>Button<TAB>icon   |   menu<TAB>menu id<TAB>Label<TAB>icon\r\n");
            b.Append("active\t" + rs.Active + "\r\n");
            foreach (string n in rs.Names)
            {
                b.Append("set\t" + n + "\r\n");
                foreach (LiveItem it in rs.Sets[n])
                {
                    if (it.Kind == "profile") b.Append("profile\t" + it.Arg + "\r\n");
                    else if (it.Kind == "bar") b.Append("bar\t" + it.Arg + "\t" + it.Glyph + "\r\n");
                    else if (it.Kind == "menu") b.Append("menu\t" + it.Arg + "\t" + it.Label + "\t" + it.Glyph + "\r\n");
                    else b.Append("builtin\t" + it.Id + "\r\n");
                }
            }
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, b.ToString(), new UTF8Encoding(false));
            return true;
        }
        catch (Exception ex) { Log("Aurora sets: could not save ring_sets.txt (" + ex.Message + ")"); return false; }
    }
    static List<LiveItem> LoadLiveItemsFrom(string file, string setOverride)
    {
        RingSetFile rs = ReadRingSets(file);
        string want = String.IsNullOrEmpty(setOverride) ? rs.Active : setOverride;
        List<LiveItem> got;
        if (rs.Sets.TryGetValue(want, out got)) { got = ExpandProfiles(got); if (got.Count > 0) return got; }
        return DefaultLiveItems();
    }


    // THE FIVE ORIGINAL AURORA CHOICES AS BUTTONS (Ryan, 2026-11-22, 2.20): each can be run by a bar button (step "Open a menu"). Dictate and Voice start at the pointer.
    static void PointerNow(out int x, out int y) { x = 0; y = 0; POINT pt; if (GetCursorPos(out pt)) { x = pt.x; y = pt.y; } }
    // AMIT-MENU: ring-dictate
    static void RingDictateNow() { int x, y; PointerNow(out x, out y); StartDictationFromMenu(x, y); }
    // AMIT-MENU: ring-showamit
    static void RingShowAmitNow() { StartShowAmit(); }
    // AMIT-MENU: ring-voice
    static void RingVoiceNow() { int x, y; PointerNow(out x, out y); StartVoiceListen(x, y, 1); }
    // AMIT-MENU: ring-talk
    static void RingTalkNow() { StartTalk(); }
    // AMIT-MENU: ring-mobile
    static void RingMobileNow() { StartMobile(); }
    // 3.09 AMIT'S WORKSHOP BUTTONS (Ryan, 2026-12-06): the four buttons that sat under the Coding screen are bar buttons now. The bar button step is "Open a menu" with one of the ids below.
    // The press is handed to the Coder engine as a file in its inbox (what = press); the engine passes it to the Workshop page as an event and the PAGE sends it the way its own button did,
    // so the person's Claude account is still checked on every send. If the page is not open and connected, it is opened and the press is not kept.
    // AMIT-MENU: coder-save
    // AMIT-MENU: coder-scripture
    // AMIT-MENU: coder-apps
    // AMIT-MENU: coder-release
    // AMIT-MENU: coder-sessions
    // AMIT-MENU: coder-resume
    static void CoderButtonPress(string key)
    {
        try
        {
            string root = Path.Combine(Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "", "AmitComputerHealth"), "AmitCoder");
            bool open = false;
            try
            {
                System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(Path.Combine(root, "engine.json")), "\"at\":(\\d+)");
                long now = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
                bool engine = m.Success && now - long.Parse(m.Groups[1].Value) < 15000;
                open = engine && (DateTime.UtcNow - File.GetLastWriteTimeUtc(Path.Combine(root, "alive.touch"))).TotalSeconds < 20;
            }
            catch { }
            if (open)
            {
                string inbox = Path.Combine(root, "inbox");
                Directory.CreateDirectory(inbox);
                string name = DateTime.UtcNow.Ticks.ToString("D20") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                string tmp = Path.Combine(inbox, name + ".tmp");
                File.WriteAllText(tmp, "{\"what\":\"press\",\"body\":{\"button\":\"" + key + "\"}}", new UTF8Encoding(false));
                File.Move(tmp, Path.Combine(inbox, name + ".json"));
                Log("Workshop button: pressed " + key);
            }
            else
            {
                ProcessStartInfo psi = new ProcessStartInfo("https://askamit.org/AmitCoder/AmitCoder.html"); psi.UseShellExecute = true; Process.Start(psi);
                Log("Workshop button: " + key + " - the Workshop page was not open, so it was opened");
            }
        }
        catch (Exception ex) { Log("Workshop button: " + ex.Message); }
    }

    // 3.37: the editor is in the Hub (Helper tab), where the person is signed in and everything is saved to their account
    // AMIT-MENU: aurora-editor
    public static string OpenAuroraEditor()
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("https://askamit.org/Hub/amit-hub.html?helper=aurora"); psi.UseShellExecute = true; Process.Start(psi);
            Log("Change my Aurora: opened the Hub");
            return "{\"ok\":true}";
        }
        catch (Exception ex) { Log("OpenAuroraEditor: " + ex.Message); return "{\"ok\":false}"; }
    }
    // 2.58: Windows keeps a background program's new window behind the others; lift it above them for a moment and give it the keyboard
    static void ComeToFront(Form w) { try { w.TopMost = true; FocusWindow(w.Handle); w.TopMost = false; } catch (Exception ex) { Log("ComeToFront: " + ex.Message); } }
    static bool IsGlyphId(string s) { return s == "dictate" || s == "showamit" || s == "voice" || s == "talk" || s == "mobile"; }
    // the picture on a wedge: a built-in choice keeps its own drawing; a custom one uses a chosen built-in drawing, or a ring with a letter in it
    // 2.21: the bar's own icons for the ring. bar_icons.txt (profile TAB button TAB icon) is written by the bar every time it takes in a new copy of the person's buttons.
    static Dictionary<string, string> barIconCache = new Dictionary<string, string>();
    static DateTime barIconStamp = DateTime.MinValue;
    static void ResolveBarIcons(List<LiveItem> items)
    {
        try
        {
            string f = Path.Combine(Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "", "AmitComputerHealth"), "bar_icons.txt");
            lock (barIconCache)
            {
                if (File.Exists(f))
                {
                    DateTime t = File.GetLastWriteTimeUtc(f);
                    if (t != barIconStamp)
                    {
                        barIconCache.Clear();
                        foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
                        {
                            string[] a = line.TrimEnd('\r', '\n').Split('\t');
                            if (a.Length >= 3 && a[2].Trim().Length > 0) barIconCache[a[0].Trim() + "\t" + a[1].Trim()] = a[2].Trim();
                        }
                        barIconStamp = t;
                    }
                }
                foreach (LiveItem it in items)
                    if (it.Kind == "bar") { string v; it.Icon = barIconCache.TryGetValue(it.Arg, out v) ? v : ""; }
            }
        }
        catch { }
    }
    static Dictionary<string, Bitmap> importedIconCache = new Dictionary<string, Bitmap>();
    static Bitmap ImportedRingIcon(string icon)
    {
        if (icon == null || icon.Length != 12 || !icon.StartsWith("img:")) return null;
        lock (importedIconCache)
        {
            Bitmap b;
            if (importedIconCache.TryGetValue(icon, out b)) return b;
            b = null;
            try
            {
                string id = icon.Substring(4);
                foreach (char ch in id) if (!Uri.IsHexDigit(ch)) { importedIconCache[icon] = null; return null; }
                string p = Path.Combine(Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "", "AmitComputerHealth"), "icons\\" + id + ".png");
                if (File.Exists(p)) using (Bitmap raw = new Bitmap(p)) b = new Bitmap(raw);
            }
            catch { b = null; }
            importedIconCache[icon] = b;
            return b;
        }
    }
    const int LiveIconOnlyFrom = 7;   // 7 or more wedges: icons only (larger), the name shows in the middle while the pointer is on one
    // draws one wedge's picture at a scale (1 = the usual size)
    static void DrawItemIcon(Graphics g, LiveItem it, float cx, float cy, Color col, float scale)
    {
        if (scale == 1f) { DrawItemIcon(g, it, cx, cy, col); return; }
        GraphicsState gs = g.Save();
        g.TranslateTransform(cx, cy); g.ScaleTransform(scale, scale);
        DrawItemIcon(g, it, 0f, 0f, col);
        g.Restore(gs);
    }
    static void DrawItemIcon(Graphics g, LiveItem it, float cx, float cy, Color col)
    {
        if (it.Kind == "builtin") { DrawGlyph(g, it.Id, cx, cy, col); return; }
        if (IsGlyphId(it.Glyph)) { DrawGlyph(g, it.Glyph, cx, cy, col); return; }
        if (it.Glyph.Length == 0 && it.Icon.Length > 0)
        {
            Bitmap im = ImportedRingIcon(it.Icon);
            if (im != null)
            {
                InterpolationMode old = g.InterpolationMode; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(im, cx - 15f, cy - 15f, 30f, 30f);
                g.InterpolationMode = old;
                return;
            }
            if (!it.Icon.StartsWith("img:"))
            {
                using (Font ef = new Font("Segoe UI Emoji", 21f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (SolidBrush eb = new SolidBrush(col))
                using (StringFormat esf = new StringFormat())
                {
                    esf.Alignment = StringAlignment.Center; esf.LineAlignment = StringAlignment.Center;
                    g.DrawString(it.Icon, ef, eb, new RectangleF(cx - 20f, cy - 20f, 40f, 40f), esf);
                }
                return;
            }
        }
        string s = it.Glyph.Length > 0 ? it.Glyph : (it.Label.Length > 0 ? it.Label : "?");
        s = s.Substring(0, 1).ToUpperInvariant();
        using (Pen p = new Pen(col, 2.2f)) g.DrawEllipse(p, cx - 12f, cy - 12f, 24f, 24f);
        using (Font f = new Font("Segoe UI Semibold", 12f))
        using (SolidBrush b = new SolidBrush(col))
        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
            g.DrawString(s, f, b, cx, cy + 1f, sf);
        }
    }
    // tests only: loads a set from a file and draws the ring to a picture (nothing on screen)
    public static int TestHover = -1;
    public static string RingSetTest(string file, string setName, string pngPath, string icon)
    {
        try
        {
            iconPath = icon;
            List<LiveItem> items = LoadLiveItemsFrom(file, setName);
            StringBuilder r = new StringBuilder("ok n=" + items.Count + ":");
            foreach (LiveItem it in items) r.Append(" [" + it.Kind + " " + it.Label + "]");
            using (Bitmap b = RenderLive(items, TestHover, false))
            using (Bitmap outp = new Bitmap(b.Width, b.Height))
            using (Graphics g = Graphics.FromImage(outp))
            {
                g.Clear(Color.FromArgb(70, 80, 100));
                g.DrawImage(b, 0, 0);
                outp.Save(pngPath, ImageFormat.Png);
            }
            return r.ToString();
        }
        catch (Exception ex) { return "error: " + ex.Message; }
    }

    // What is in the ring. Fixed for now; later this list comes from each person's own choices, saved under their Hub login
    // (2 choices, 6, 10 - the ring divides itself into however many there are).
    static List<LiveItem> liveItems = DefaultLiveItems();
    static List<LiveItem> DefaultLiveItems()
    {
        List<LiveItem> l = new List<LiveItem>();
        l.Add(new LiveItem("dictate", "Dictate", "Talk to type"));
        l.Add(new LiveItem("showamit", "Show Amit", "Show an area"));
        l.Add(new LiveItem("voice", "Voice", "Say what to do"));
        l.Add(new LiveItem("talk", "Read", "Read it aloud"));
        l.Add(new LiveItem("mobile", "Mobile", "Photo from phone"));
        return l;
    }

    const int LiveHalf = 200;     // half the width of the window (the ring, its glow and the hint line all fit inside)
    const int LiveCenter = 56;    // pointer closer than this to the middle: it is on the Amit icon, which is the Ask Amit button (v1.26)
    const int LiveDead = 66;     // pointer closer than this to the middle: nothing is chosen
    const int LiveInner = 74;     // the ring is drawn from here...
    const int LiveOuter = 160;    // ...to here
    const int LiveReach = 176;    // pointer farther out than this: nothing is chosen
    const int LiveFailSeconds = 90;   // safety: if nobody chooses or presses Esc, it closes by itself
    static readonly Color[] LiveColors = new Color[] {
        Color.FromArgb(232, 190, 70), Color.FromArgb(70, 160, 255), Color.FromArgb(80, 215, 140),
        Color.FromArgb(172, 110, 255), Color.FromArgb(255, 132, 98), Color.FromArgb(60, 208, 210) };
    static readonly Color LiveHot = Color.FromArgb(244, 232, 190, 70);   // the choice under the pointer: Amit gold, solid (the one colour to change if a different highlight is wanted)
    static Bitmap liveIcon;
    static bool liveIconTried = false;

    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pprSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);

    // The window that shows the ring: see-through everywhere except the drawing (per-pixel transparency), never takes the focus,
    // never shows a taskbar button, and the mouse passes straight through it (the hook below does the picking).
    class LiveForm : Form
    {
        public LiveForm()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            Text = "Amit Live"; Size = new Size(LiveHalf * 2, LiveHalf * 2);
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x00080000 | 0x08000000 | 0x00000080 | 0x00000020 | 0x00000008; return cp; }   // layered, no focus, tool window, click-through, topmost
        }
    }
    static LiveForm liveForm;
    static Thread liveThread;
    static readonly ManualResetEvent liveReady = new ManualResetEvent(false);

    static void EnsureLiveForm()
    {
        EnsureOverlay();   // the live-words box takes the "first window of a hidden process" quirk (see EnsureOverlay) so this one never does
        if (liveThread != null) { liveReady.WaitOne(2000); return; }
        lock (sync)
        {
            if (liveThread != null) return;
            liveThread = new Thread(delegate ()
            {
                try
                {
                    liveForm = new LiveForm();
                    IntPtr h = liveForm.Handle;
                    liveReady.Set();
                    Application.Run();
                }
                catch (Exception ex) { Log("Amit Live window: " + ex.Message); }
            });
            liveThread.IsBackground = true;
            liveThread.SetApartmentState(ApartmentState.STA);
            liveThread.Start();
        }
        liveReady.WaitOne(3000);
    }

    // is this point outside the ring (farther out than the ring reaches)? false while the ring is not yet painted
    static bool IsOffRing(int x, int y)
    {
        if (!menuReady) return false;
        double dx = x - menuCx, dy = y - menuCy;
        return dx * dx + dy * dy > (double)LiveReach * LiveReach;
    }

    // which choice is at this screen point (-1 = none: the middle, off the ring, or no ring open)
    static int LiveHit(int x, int y)
    {
        if (!menuReady) return -1;
        List<LiveItem> items = liveItems;
        int n = items.Count;
        if (n == 0) return -1;
        double dx = x - menuCx, dy = y - menuCy;
        double r = Math.Sqrt(dx * dx + dy * dy);
        if (r < LiveCenter) return -2;      // the Amit icon in the middle (Ask Amit)
        if (r < LiveDead || r > LiveReach) return -1;
        double ang = Math.Atan2(dy, dx) * 180.0 / Math.PI;     // degrees clockwise from 3 o'clock (the screen's y grows downward)
        double w = 360.0 / n;
        double a = (ang + 90.0 + w / 2.0) % 360.0;              // the first choice is centred at the top
        if (a < 0) a += 360.0;
        int i = (int)(a / w);
        return i >= n ? n - 1 : i;
    }

    static GraphicsPath LiveSector(float cx, float cy, float rIn, float rOut, float start, float sweep)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddArc(cx - rOut, cy - rOut, rOut * 2f, rOut * 2f, start, sweep);
        p.AddArc(cx - rIn, cy - rIn, rIn * 2f, rIn * 2f, start + sweep, -sweep);
        p.CloseFigure();
        return p;
    }

    static void DrawGlyph(Graphics g, string id, float cx, float cy, Color col)
    {
        using (Pen p = new Pen(col, 2.2f))
        {
            p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
            if (id == "dictate")           // a microphone
            {
                using (GraphicsPath cap = new GraphicsPath())
                {
                    cap.AddArc(cx - 5f, cy - 13f, 10f, 10f, 180f, 180f);
                    cap.AddArc(cx - 5f, cy - 3f, 10f, 10f, 0f, 180f);
                    cap.CloseFigure();
                    g.DrawPath(p, cap);
                }
                g.DrawArc(p, cx - 9f, cy - 9f, 18f, 16f, 0f, 180f);
                g.DrawLine(p, cx, cy + 7f, cx, cy + 12f);
                g.DrawLine(p, cx - 5f, cy + 12f, cx + 5f, cy + 12f);
            }
            else if (id == "showamit")     // a camera
            {
                g.DrawRectangle(p, cx - 11f, cy - 6f, 22f, 16f);
                g.DrawLine(p, cx - 5f, cy - 6f, cx - 3f, cy - 10f);
                g.DrawLine(p, cx - 3f, cy - 10f, cx + 3f, cy - 10f);
                g.DrawLine(p, cx + 3f, cy - 10f, cx + 5f, cy - 6f);
                g.DrawEllipse(p, cx - 5f, cy - 3f, 10f, 10f);
            }
            else if (id == "voice")        // a speech bubble with a sound wave inside
            {
                g.DrawRectangle(p, cx - 11f, cy - 10f, 22f, 15f);
                g.DrawLine(p, cx - 5f, cy + 5f, cx - 7f, cy + 11f);
                g.DrawLine(p, cx - 7f, cy + 11f, cx + 1f, cy + 5f);
                g.DrawLine(p, cx - 6f, cy - 4f, cx - 6f, cy - 1f);
                g.DrawLine(p, cx - 2f, cy - 7f, cx - 2f, cy + 2f);
                g.DrawLine(p, cx + 2f, cy - 5f, cx + 2f, cy);
                g.DrawLine(p, cx + 6f, cy - 4f, cx + 6f, cy - 1f);
            }
            else if (id == "talk")         // a loudspeaker with sound waves
            {
                g.DrawLines(p, new PointF[] { new PointF(cx - 11f, cy - 4f), new PointF(cx - 5f, cy - 4f), new PointF(cx + 2f, cy - 10f), new PointF(cx + 2f, cy + 10f), new PointF(cx - 5f, cy + 4f), new PointF(cx - 11f, cy + 4f), new PointF(cx - 11f, cy - 4f) });
                g.DrawArc(p, cx + 3f, cy - 6f, 8f, 12f, -55f, 110f);
                g.DrawArc(p, cx + 3f, cy - 11f, 14f, 22f, -55f, 110f);
            }
            else if (id == "mobile")       // a phone with its camera lens
            {
                g.DrawRectangle(p, cx - 7f, cy - 13f, 14f, 26f);
                g.DrawEllipse(p, cx - 2.5f, cy - 8f, 5f, 5f);
                g.DrawLine(p, cx - 2f, cy + 9f, cx + 2f, cy + 9f);
            }
            else g.DrawEllipse(p, cx - 6f, cy - 6f, 12f, 12f);
        }
    }

    static Bitmap LiveIcon()
    {
        if (liveIconTried) return liveIcon;
        liveIconTried = true;
        try { if (iconPath != null && File.Exists(iconPath)) liveIcon = new Bitmap(iconPath); }
        catch (Exception ex) { Log("Amit Live icon not loaded: " + ex.Message); }
        return liveIcon;
    }

    // Windows wants the colours of a see-through picture already multiplied by their opacity
    static void Premultiply(Bitmap bmp)
    {
        Rectangle r = new Rectangle(0, 0, bmp.Width, bmp.Height);
        BitmapData bd = bmp.LockBits(r, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            int bytes = Math.Abs(bd.Stride) * bd.Height;
            byte[] buf = new byte[bytes];
            Marshal.Copy(bd.Scan0, buf, 0, bytes);
            for (int i = 0; i + 3 < bytes; i += 4)
            {
                int a = buf[i + 3];
                if (a == 255) continue;
                if (a == 0) { buf[i] = 0; buf[i + 1] = 0; buf[i + 2] = 0; continue; }
                buf[i] = (byte)(buf[i] * a / 255); buf[i + 1] = (byte)(buf[i + 1] * a / 255); buf[i + 2] = (byte)(buf[i + 2] * a / 255);
            }
            Marshal.Copy(buf, 0, bd.Scan0, bytes);
        }
        finally { bmp.UnlockBits(bd); }
    }

    // Draws the whole ring: a dark glass plate, one glowing wedge per choice (the one under the pointer burns brighter), Amit in the middle.
    static Bitmap RenderLive(List<LiveItem> items, int hover, bool premultiply)
    {
        int S = LiveHalf * 2;
        float C = LiveHalf;
        Bitmap bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            g.Clear(Color.Transparent);
            ResolveBarIcons(items);
            int n = items.Count;
            float pr = LiveOuter + 10f;
            using (SolidBrush plate = new SolidBrush(Color.FromArgb(170, 9, 11, 18))) g.FillEllipse(plate, C - pr, C - pr, pr * 2f, pr * 2f);
            if (n > 0)
            {
                float w = 360f / n;
                float gap = n > 1 ? 2.4f : 0f;
                for (int i = 0; i < n; i++)
                {
                    Color col = LiveColors[i % LiveColors.Length];
                    bool hot = i == hover;
                    float mid = -90f + i * w;
                    float start = mid - w / 2f + gap / 2f;
                    float sweep = Math.Min(w - gap, 359.5f);
                    double rad = mid * Math.PI / 180.0;
                    // flat, no gradient: every choice is one even, see-through tint; the one under the pointer fills solid with the highlight colour
                    using (GraphicsPath sec = LiveSector(C, C, LiveInner, LiveOuter, start, sweep))
                    {
                        using (SolidBrush fill = new SolidBrush(hot ? LiveHot : Color.FromArgb(92, col))) g.FillPath(fill, sec);
                        using (Pen edge = new Pen(hot ? Color.FromArgb(255, 255, 244, 205) : Color.FromArgb(215, col), hot ? 3f : 1.6f)) g.DrawPath(edge, sec);
                    }
                    float lr = (LiveInner + LiveOuter) / 2f;
                    float lx = C + (float)(Math.Cos(rad) * lr), ly = C + (float)(Math.Sin(rad) * lr);
                    Color tc = hot ? Color.FromArgb(24, 22, 30) : Color.FromArgb(240, 240, 236);
                    if (n >= LiveIconOnlyFrom) { DrawItemIcon(g, items[i], lx, ly, hot ? Color.FromArgb(24, 22, 30) : col, 1.35f); continue; }   // 2.21: icons only; the name shows in the middle on hover
                    DrawItemIcon(g, items[i], lx, ly - 17f, hot ? Color.FromArgb(24, 22, 30) : col);
                    string lab = items[i].Label; int maxLab = n > 6 ? 11 : 14; if (lab.Length > maxLab) lab = lab.Substring(0, maxLab - 1) + "...";
                    using (Font f1 = new Font("Segoe UI Semibold", n > 6 ? 9.5f : 12f))
                    using (Font f2 = new Font("Segoe UI", 8.5f))
                    using (SolidBrush b1 = new SolidBrush(tc))
                    using (SolidBrush b2 = new SolidBrush(Color.FromArgb(hot ? 230 : 170, tc)))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                        g.DrawString(lab, f1, b1, lx, ly + 12f, sf);
                        if (n <= 6 && items[i].Caption.Length > 0) g.DrawString(items[i].Caption, f2, b2, lx, ly + 29f, sf);
                    }
                }
            }
            // Amit in the middle (v1.26: it is the Ask Amit button; a gold halo shows when the pointer is on it)
            if (hover == -2) using (SolidBrush halo = new SolidBrush(LiveHot)) g.FillEllipse(halo, C - 56f, C - 56f, 112f, 112f);
            Bitmap ic = LiveIcon();
            if (ic != null)
            {
                using (GraphicsPath cp = new GraphicsPath())
                {
                    cp.AddEllipse(C - 50f, C - 50f, 100f, 100f);
                    g.SetClip(cp);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(ic, C - 52f, C - 52f, 104f, 104f);
                    g.ResetClip();
                }
                using (Pen ring = new Pen(Color.FromArgb(235, 212, 175, 55), 3f)) g.DrawEllipse(ring, C - 50f, C - 50f, 100f, 100f);
            }
            else
            {
                using (SolidBrush cd = new SolidBrush(Color.FromArgb(240, 14, 16, 24))) g.FillEllipse(cd, C - 48f, C - 48f, 96f, 96f);
                using (Pen ring = new Pen(Color.FromArgb(235, 212, 175, 55), 3f)) g.DrawEllipse(ring, C - 48f, C - 48f, 96f, 96f);
                using (Font cf = new Font("Segoe UI Semibold", 15f))
                using (SolidBrush cb = new SolidBrush(Color.FromArgb(232, 201, 106)))
                using (StringFormat csf = new StringFormat())
                {
                    csf.Alignment = StringAlignment.Center; csf.LineAlignment = StringAlignment.Center;
                    g.DrawString("Amit", cf, cb, C, C, csf);
                }
            }
            // 2.21: with 7 or more wedges the wedges carry icons only, so the name of the one under the pointer is shown in the middle
            string banner = premultiply ? liveBanner : null;   // 2.58: only on the real ring, never in the editor's picture
            if (banner != null)
            {
                if (banner.Length > 15) banner = banner.Substring(0, 14) + "...";
                using (Font bf1 = new Font("Segoe UI Semibold", 12.5f))
                using (Font bf2 = new Font("Segoe UI", 9f))
                using (StringFormat bsf = new StringFormat())
                {
                    bsf.Alignment = StringAlignment.Center; bsf.LineAlignment = StringAlignment.Center;
                    RectangleF box = new RectangleF(C - 68f, C - 27f, 136f, 54f);
                    using (GraphicsPath bp = new GraphicsPath())
                    {
                        bp.AddArc(box.X, box.Y, 24f, 24f, 180, 90); bp.AddArc(box.Right - 24f, box.Y, 24f, 24f, 270, 90); bp.AddArc(box.Right - 24f, box.Bottom - 24f, 24f, 24f, 0, 90); bp.AddArc(box.X, box.Bottom - 24f, 24f, 24f, 90, 90); bp.CloseFigure();
                        using (SolidBrush pb = new SolidBrush(Color.FromArgb(245, 14, 16, 24))) g.FillPath(pb, bp);
                        using (Pen pe = new Pen(Color.FromArgb(235, 212, 175, 55), 2f)) g.DrawPath(pe, bp);
                    }
                    using (SolidBrush t1 = new SolidBrush(Color.FromArgb(245, 240, 232))) g.DrawString(banner, bf1, t1, new RectangleF(box.X, box.Y + 4f, box.Width, 28f), bsf);
                    using (SolidBrush t2 = new SolidBrush(Color.FromArgb(232, 201, 106))) g.DrawString(liveBannerSub, bf2, t2, new RectangleF(box.X, box.Y + 29f, box.Width, 20f), bsf);
                }
            }
            else if (n >= LiveIconOnlyFrom && hover >= 0 && hover < n)
            {
                string nm = items[hover].Label; if (nm.Length > 24) nm = nm.Substring(0, 23) + "...";
                using (Font nf = new Font("Segoe UI Semibold", 12f))
                using (StringFormat nsf = new StringFormat())
                {
                    nsf.Alignment = StringAlignment.Center; nsf.LineAlignment = StringAlignment.Center;
                    SizeF sz = g.MeasureString(nm, nf);
                    float pw = Math.Min(sz.Width + 24f, 2f * (LiveInner - 6f)), ph = sz.Height + 10f;
                    RectangleF pill = new RectangleF(C - pw / 2f, C - ph / 2f, pw, ph);
                    using (GraphicsPath pp = new GraphicsPath())
                    {
                        float r = ph / 2f; pp.AddArc(pill.X, pill.Y, ph, ph, 90, 180); pp.AddArc(pill.Right - ph, pill.Y, ph, ph, 270, 180); pp.CloseFigure();
                        using (SolidBrush pb = new SolidBrush(Color.FromArgb(245, 14, 16, 24))) g.FillPath(pb, pp);
                        using (Pen pe = new Pen(Color.FromArgb(235, 212, 175, 55), 2f)) g.DrawPath(pe, pp);
                    }
                    using (SolidBrush tb = new SolidBrush(Color.FromArgb(245, 240, 232))) g.DrawString(nm, nf, tb, pill, nsf);
                }
            }
        }
        if (premultiply) Premultiply(bmp);
        return bmp;
    }

    static void PaintLayered(IntPtr hwnd, Bitmap bmp, int left, int top)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr hBmp = IntPtr.Zero, old = IntPtr.Zero;
        try
        {
            hBmp = bmp.GetHbitmap(Color.FromArgb(0));
            old = SelectObject(memDc, hBmp);
            SIZE sz = new SIZE(); sz.cx = bmp.Width; sz.cy = bmp.Height;
            POINT src = new POINT();
            POINT dst = new POINT(); dst.x = left; dst.y = top;
            BLENDFUNCTION bf = new BLENDFUNCTION(); bf.BlendOp = 0; bf.BlendFlags = 0; bf.SourceConstantAlpha = 255; bf.AlphaFormat = 1;
            UpdateLayeredWindow(hwnd, screenDc, ref dst, ref sz, memDc, ref src, 0, ref bf, 2);
        }
        finally
        {
            if (old != IntPtr.Zero) SelectObject(memDc, old);
            if (hBmp != IntPtr.Zero) DeleteObject(hBmp);
            DeleteDC(memDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    // draw the ring (with this choice lit) at its place; called whenever it opens or the pointer crosses into another choice
    static void ShowLive(int hover)
    {
        LiveForm f = liveForm;
        if (f == null || !f.IsHandleCreated) return;
        List<LiveItem> items = liveItems;
        int cx = menuCx, cy = menuCy;
        f.BeginInvoke(new Action(delegate
        {
            if (!liveOpen) return;
            Bitmap b = RenderLive(items, hover, true);
            try
            {
                IntPtr h = f.Handle;
                if (!IsWindowVisible(h)) ShowWindow(h, 4);   // SW_SHOWNOACTIVATE
                PaintLayered(h, b, cx - LiveHalf, cy - LiveHalf);
                SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // topmost, no move, no resize, no activation
            }
            finally { b.Dispose(); }
        }));
    }

    static void PostKbd(bool on)
    {
        try { if (hookThreadId != 0) PostThreadMessage(hookThreadId, on ? 0x8001u : 0x8002u, IntPtr.Zero, IntPtr.Zero); } catch { }
    }

    static void InstallKbd()
    {
        if (kbdHandle != IntPtr.Zero) return;
        kbdProc = new LowLevelProc(KbdCb);
        kbdHandle = SetWindowsHookEx(13, kbdProc, GetModuleHandle(null), 0);
        if (kbdHandle == IntPtr.Zero) Log("Amit Live: could not watch for Esc (error " + Marshal.GetLastWin32Error() + "); Esc will still close it but the program underneath will see it too");
    }
    static void RemoveKbd()
    {
        if (kbdHandle != IntPtr.Zero) { try { UnhookWindowsHookEx(kbdHandle); } catch { } kbdHandle = IntPtr.Zero; }
    }
    static LowLevelProc kbdProc;

    // Watches ONLY for the Esc key, and ONLY while Amit Live is open: it closes the ring and keeps that Esc from the program underneath
    // (so closing the ring never cancels whatever you were doing in it). Nothing else typed is looked at, kept or sent anywhere.
    // v1.76: while words are being typed into a text box it also notes THAT the Enter key was pressed by the person (a yes/no, nothing is recorded):
    // the phrase typed so far is then left alone, so it is never rewritten into the emptied box.
    static IntPtr KbdCb(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0 && dictKbd && Marshal.ReadInt32(lParam, 0) == 0x0D && (Marshal.ReadInt32(lParam, 8) & 0x10) == 0)   // Enter, not sent by a program
            {
                int m0 = wParam.ToInt32();
                if (m0 == 0x100 || m0 == 0x104) dictTouched = true;
            }
            if (nCode >= 0 && Marshal.ReadInt32(lParam, 0) == 0x1B)
            {
                int msg = wParam.ToInt32();
                bool down = msg == 0x100 || msg == 0x104;
                if (down && state == ST_MENU)
                {
                    escSwallowUp = true;
                    ThreadPool.QueueUserWorkItem(delegate { CloseMenu("Esc pressed"); });
                    return (IntPtr)1;
                }
                if (down && vmOpen)   // v1.64: Esc closes the Voice menu (Voice keeps listening) and is kept from the program underneath
                {
                    escSwallowUp = true;
                    ThreadPool.QueueUserWorkItem(delegate { VoiceMenuDismiss(); });
                    return (IntPtr)1;
                }
                if (escSwallowUp) { if (!down) escSwallowUp = false; return (IntPtr)1; }   // the key coming back up, or held down and repeating
            }
        }
        catch { }
        return CallNextHookEx(kbdHandle, nCode, wParam, lParam);
    }

    // 2.58 (Ryan, 2026-12-01): turning the wheel while the ring is open changes to the next saved Aurora (Aurora editor sets). Wheel down = next, wheel up = back.
    // The one shown last stays the active one. A set with nothing in it is skipped.
    static volatile bool liveCycled = false;
    static string liveBanner = null, liveBannerSub = "";
    static int ringWheelSum = 0, ringWheelTick = 0;
    static readonly object ringCycleLock = new object();
    static System.Threading.Timer ringBannerTimer;
    static void RingWheel(int delta)   // called on the mouse hook: only counts, the work happens elsewhere
    {
        int now = Environment.TickCount;
        if (unchecked(now - ringWheelTick) > 400 || (ringWheelSum > 0) != (delta > 0)) ringWheelSum = 0;
        ringWheelTick = now; ringWheelSum += delta;
        if (Math.Abs(ringWheelSum) < 120) return;   // one notch of an ordinary wheel
        int step = ringWheelSum < 0 ? 1 : -1;
        ringWheelSum = 0;
        ThreadPool.QueueUserWorkItem(delegate { RingCycle(step); });
    }
    static void RingCycle(int step)
    {
        try
        {
            lock (ringCycleLock)
            {
                if (state != ST_MENU || !menuReady) return;
                string file = RingSetsFile();
                bool legacy = LegacyRing();
                RingSetFile rs = legacy ? ReadRingSets(file) : null;
                List<string> names = new List<string>();
                if (legacy) { foreach (string nm in rs.Names) if (ExpandProfiles(rs.Sets[nm]).Count > 0) names.Add(nm); }
                else names = RingProfileNames();
                if (names.Count == 0) return;
                string active = legacy ? rs.Active : CurrentRingProfile(names);
                int at = -1;
                for (int k = 0; k < names.Count; k++) if (names[k].Equals(active, StringComparison.OrdinalIgnoreCase)) at = k;
                int next = at < 0 ? 0 : ((at + step) % names.Count + names.Count) % names.Count;
                liveCycled = true;
                if (names.Count > 1)
                {
                    if (legacy) { rs.Active = names[next]; WriteRingSets(file, rs); liveItems = LoadLiveItemsFrom(file, names[next]); }
                    else { File.WriteAllText(RingProfileFile(), names[next], new UTF8Encoding(false)); liveItems = ProfileRing(names[next]); }
                }
                liveBanner = names[next]; liveBannerSub = names.Count > 1 ? (next + 1) + " of " + names.Count : "your only ring profile";
                POINT p; if (GetCursorPos(out p)) liveHover = LiveHit(p.x, p.y);
                ShowLive(liveHover);
                if (ringBannerTimer != null) ringBannerTimer.Dispose();
                ringBannerTimer = new System.Threading.Timer(delegate { liveBanner = null; if (liveOpen) ShowLive(liveHover); }, null, 1400, Timeout.Infinite);
                Log("Aurora wheel: " + names[next] + " (" + liveBannerSub + ")");
            }
        }
        catch (Exception ex) { Log("RingCycle: " + ex.Message); }
    }

    // 3.34 DEFAULT CHOICE (Ryan, 2026-12-31): one button of the Aurora profile can be marked Default in the Hub. The Hub sends it with the bar and the bridge keeps it in
    // ring_default.txt (button name<TAB>menu id). The ring is then placed so the pointer already rests on that choice; letting go without moving chooses it.
    // No file, or the ring being shown does not hold that button = the pointer rests on the Amit icon in the middle, as before.
    static volatile int liveRest = -1;       // the choice the pointer was put on when the ring opened (-1 = the middle)
    static int ringRestX, ringRestY;         // where the pointer rests when the ring opens
    static int RingDefaultIndex(List<LiveItem> items)
    {
        try
        {
            string f = Path.Combine(Path.GetDirectoryName(RingSetsFile()), "ring_default.txt");
            if (!File.Exists(f)) return -1;
            string[] p = File.ReadAllText(f, Encoding.UTF8).TrimEnd('\r', '\n').Split('\t');
            string name = p[0].Trim(), menu = p.Length > 1 ? p[1].Trim() : "";
            for (int i = 0; i < items.Count; i++)
            {
                LiveItem it = items[i];
                if (it.Kind == "bar" && name.Length > 0 && it.Arg.Equals("Aurora\t" + name, StringComparison.OrdinalIgnoreCase)) return i;
                if (menu.Length == 0) continue;
                if (it.Kind == "menu" && it.Arg == menu) return i;
                if (it.Kind == "builtin" && menu == "ring-" + it.Id) return i;
            }
        }
        catch (Exception ex) { Log("Aurora default: " + ex.Message); }
        return -1;
    }

    // The ring is opened where the pointer was; near a screen edge it is moved inward so all of it shows.
    // AMIT-MENU: aurora-ring
    static void OpenMenu(int x, int y, long t)
    {
        try
        {
            EnsureLiveForm();
            LiveForm f = liveForm;
            if (f == null || !f.IsHandleCreated)
            {
                Log("Amit Live could not open its window");
                lock (sync) { if (token == t && state == ST_MENU) state = ST_IDLE; }
                return;
            }
            Rectangle wa = Screen.FromPoint(new Point(x, y)).WorkingArea;
            int R = LiveHalf - 14;
            lock (sync) { if (state != ST_MENU || token != t) return; }
            if (!welcomeRingActive) liveItems = LoadLiveItems();   // 2.18: the person's active Aurora set (the five built-ins when there is none)
            int def = welcomeRingActive ? -1 : RingDefaultIndex(liveItems);
            int ox = 0, oy = 0;      // from the middle of the ring to where the pointer should rest
            if (def >= 0)
            {
                double rad = (-90.0 + def * 360.0 / liveItems.Count) * Math.PI / 180.0, mr = (LiveInner + LiveOuter) / 2.0;
                ox = (int)Math.Round(Math.Cos(rad) * mr); oy = (int)Math.Round(Math.Sin(rad) * mr);
            }
            int cx = wa.Width < R * 2 ? wa.Left + wa.Width / 2 : Math.Max(wa.Left + R, Math.Min(wa.Right - R, x - ox));
            int cy = wa.Height < R * 2 ? wa.Top + wa.Height / 2 : Math.Max(wa.Top + R, Math.Min(wa.Bottom - R, y - oy));
            int px = def >= 0 ? cx + ox : x, py = def >= 0 ? cy + oy : y;
            ringRestX = px; ringRestY = py; liveRest = def;
            if (px != x || py != y) SetCursorPos(px, py);   // near a screen edge the ring cannot sit around the pointer, so the pointer is moved onto the default
            liveCycled = false; liveBanner = null; ringWheelSum = 0;
            menuCx = cx; menuCy = cy; liveOpen = true; menuReady = true;
            liveHover = LiveHit(px, py);
            PostKbd(true);
            ShowLive(liveHover);
            if (menuEscTimer != null) menuEscTimer.Dispose();
            menuEscTimer = new System.Threading.Timer(delegate { MenuTick(); }, null, 60, 60);
            if (menuFailTimer != null) menuFailTimer.Dispose();
            menuFailTimer = new System.Threading.Timer(delegate { CloseMenu("nobody chose in " + LiveFailSeconds + " seconds"); }, null, LiveFailSeconds * 1000, Timeout.Infinite);
            Log("Amit Live opened at " + cx + "," + cy + " (pointer was at " + x + "," + y + ")");
        }
        catch (Exception ex) { Log("OpenMenu: " + ex.Message); lock (sync) { if (state == ST_MENU) state = ST_IDLE; } HideMenuUi(); }
    }

    // a second way to notice Esc, in case the Esc watcher could not be installed
    static void MenuTick()
    {
        try
        {
            if (state != ST_MENU) return;
            if ((GetAsyncKeyState(0x1B) & 0x8000) != 0) CloseMenu("Esc pressed");
        }
        catch { }
    }

    static void MenuMove(int x, int y)
    {
        if (!menuReady) return;
        int h = LiveHit(x, y);
        if (h == liveHover) return;
        liveHover = h;
        ShowLive(h);
    }

    static void HideMenuUi()
    {
        liveOpen = false; menuReady = false; liveHover = -1;
        try { if (menuEscTimer != null) { menuEscTimer.Dispose(); menuEscTimer = null; } } catch { }
        try { if (menuFailTimer != null) { menuFailTimer.Dispose(); menuFailTimer = null; } } catch { }
        try
        {
            LiveForm f = liveForm;
            if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { ShowWindow(f.Handle, 0); }));
        }
        catch { }
        // the Esc watcher stays a moment longer so a held-down Esc (it repeats) does not reach the program underneath, then goes away
        try
        {
            if (hookThreadId != 0)
            {
                if (kbdOffTimer != null) kbdOffTimer.Dispose();
                kbdOffTimer = new System.Threading.Timer(delegate { PostKbd(false); }, null, 1000, Timeout.Infinite);
            }
        }
        catch { }
    }

    static void CloseMenu(string why)
    {
        lock (sync) { if (state != ST_MENU) return; state = ST_IDLE; token++; }
        HideMenuUi();
        Log("Amit Live closed: " + why);
    }

    // a click on a choice: the ring goes away, then that choice runs
    static void ChooseLive(int idx)
    {
        if (welcomeRingActive) return;   // the welcome's one-second ring: nothing can be chosen from it
        LiveItem it = null;
        List<LiveItem> items = liveItems;
        lock (sync)
        {
            if (state != ST_MENU) return;
            if (idx >= 0 && idx < items.Count) it = items[idx];
            if (it == null) return;
            state = ST_IDLE; token++;
        }
        HideMenuUi();
        Log("Amit Live: chose " + it.Id);
        if (it.Id == "dictate") StartDictationFromMenu(menuOpenX, menuOpenY);
        else if (it.Id == "showamit") StartShowAmit();
        else if (it.Id == "voice") StartVoiceListen(menuOpenX, menuOpenY, 1);
        else if (it.Id == "talk") StartTalk();
        else if (it.Id == "mobile") StartMobile();
        else if (it.Kind == "bar")
        {
            string[] a = it.Arg.Split('\t');
            VoiceCand c = new VoiceCand(); c.Phrase = NormPhrase(a[1]); c.Action = "barbutton"; c.Text = it.Arg; c.Label = it.Label;
            ThreadPool.QueueUserWorkItem(delegate { RunBarButton(c); });   // off this thread: starting the bar program can take a few seconds
        }
        else if (it.Kind == "menu")
        {
            string mid = it.Arg;
            ThreadPool.QueueUserWorkItem(delegate { OpenListedMenu(mid); });
        }
    }

    // =====================================================================================================
    //  Mobile (2026-11-05, stage 1, Ryan): a photo taken on the phone (Amit Mobile > Send to computer) is waiting in the database; pressing Mobile
    //  in the ring asks the shared helper (/api/mobile/pull) for whatever is new for this computer's owner. Each photo is saved in Pictures\Show Amit
    //  by the helper; the newest opens in the Show Amit editor in front, on the clipboard, with a note box that has dictation switched on, so the
    //  person can talk a note about the picture. The note is saved beside the photo and written back to the photo's row in the database.
    // =====================================================================================================
    static volatile bool mobileBusy = false;

    // posts to the helper on this computer (no Origin header: the helper only accepts these two routes from a program, never from a web page)
    static string MobileCall(string path, string body)
    {
        try
        {
            System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://localhost:" + bridgePort + path);
            rq.Method = "POST"; rq.ContentType = "text/plain; charset=utf-8"; rq.Timeout = 120000; rq.ReadWriteTimeout = 120000;
            byte[] b = Encoding.UTF8.GetBytes(body ?? "");
            rq.ContentLength = b.Length;
            using (Stream s = rq.GetRequestStream()) s.Write(b, 0, b.Length);
            using (System.Net.HttpWebResponse rs = (System.Net.HttpWebResponse)rq.GetResponse())
            using (StreamReader sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
        }
        catch (Exception ex) { Log("Mobile: the helper did not answer " + path + " (" + ex.Message + ")"); return null; }
    }

    // v1.60: the inside of a JSON string (between the quotes) turned back into plain text
    static string JsonUnquote(string s)
    {
        if (String.IsNullOrEmpty(s)) return "";
        StringBuilder b = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c != '\\' || i + 1 >= s.Length) { b.Append(c); continue; }
            char n = s[++i];
            if (n == 'n' || n == 'r' || n == 't') b.Append(' ');
            else if (n == 'u' && i + 4 < s.Length) { int v; if (int.TryParse(s.Substring(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out v)) { b.Append((char)v); i += 4; } }
            else b.Append(n);
        }
        return b.ToString();
    }

    static string JsonQuote(string s)
    {
        StringBuilder sb = new StringBuilder("\"");
        foreach (char c in s ?? "")
        {
            if (c == '\\') sb.Append("\\\\"); else if (c == '"') sb.Append("\\\"");
            else if (c == '\n') sb.Append("\\n"); else if (c == '\r') sb.Append("\\r"); else if (c == '\t') sb.Append("\\t");
            else if (c < ' ') sb.Append("\\u" + ((int)c).ToString("x4")); else sb.Append(c);
        }
        return sb.Append('"').ToString();
    }

    static void ParsePhonePhotos(string reply, List<long> ids, List<string> files, List<string> notes)
    {
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(reply, "\\{\"id\":(\\d+),\"file\":\"((?:[^\"\\\\]|\\\\.)*)\"(?:,\"note\":\"((?:[^\"\\\\]|\\\\.)*)\")?\\}"))
        {
            ids.Add(long.Parse(m.Groups[1].Value)); files.Add(m.Groups[2].Value.Replace("\\\\", "\u0001").Replace("\\\"", "\"").Replace("\u0001", "\\"));
            notes.Add(JsonUnquote(m.Groups[3].Success ? m.Groups[3].Value : ""));      // v1.60: the caption typed on the phone
        }
    }

    static void StartMobile()
    {
        if (mobileBusy) return;
        mobileBusy = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                ShowOverlay("Looking for photos from your phone...");
                string reply = MobileCall("/api/mobile/pull", "{}");
                if (reply == null) { ShowOverlay("Mobile\nThe Amit helper did not answer. Try Update and reload on the bar."); HideOverlayLater(5000); return; }
                if (reply.IndexOf("\"not_connected\"") >= 0) { ShowOverlay("Mobile\nThis computer is not connected to your phone yet."); HideOverlayLater(5000); return; }
                if (reply.IndexOf("\"ok\":true") < 0) { ShowOverlay("Mobile\nCould not look for photos just now. Try again in a moment."); HideOverlayLater(5000); return; }
                List<string> files = new List<string>(); List<long> ids = new List<long>(); List<string> notes = new List<string>();
                ParsePhonePhotos(reply, ids, files, notes);
                if (files.Count == 0) { ShowOverlay("No new photos from your phone.\nOn the phone: Amit Mobile, then Send to computer."); HideOverlayLater(5000); return; }
                int last = files.Count - 1;
                Log("Mobile: " + files.Count + " new photo(s); opening " + files[last]);
                Bitmap bmp;
                using (Bitmap raw = new Bitmap(files[last])) bmp = new Bitmap(raw);
                if (files.Count > 1) { ShowOverlay("Mobile\n" + files.Count + " new photos. The newest is open; the others are in the Show Amit folder."); HideOverlayLater(6000); }
                else HideOverlay();
                string file = files[last]; long rowId = ids[last]; string capNote = notes[last];
                Thread t = new Thread(delegate ()
                {
                    try
                    {
                        using (ShowAmitForm ef = new ShowAmitForm(bmp)) { ef.AttachPhoneNote(file, rowId); if (capNote.Length > 0) ef.PresetNote(capNote); Application.Run(ef); }
                    }
                    catch (Exception ex) { Log("Mobile: the editor: " + ex.Message); }
                });
                t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
            }
            catch (Exception ex) { Log("Mobile: " + ex.Message); ShowOverlay("Mobile\nSomething went wrong. Try again."); HideOverlayLater(4000); }
            finally { mobileBusy = false; }
        });
    }

    // v1.26: the Amit icon in the middle of the ring IS Ask Amit: a click on it closes the ring and opens the Amit Live window (Ask Amit tab first)
    static void ChooseCenter()
    {
        lock (sync)
        {
            if (state != ST_MENU) return;
            state = ST_IDLE; token++;
        }
        HideMenuUi();
        Log("Amit Live: chose the Amit icon (Ask Amit)");
        ShowOverlay("Opening Amit's chat"); HideOverlayLater(1500); OpenChatWindow();
    }

    // =====================================================================================================
    //  Talk (v1.33, Ryan's design): the "Talk" choice in the ring puts a small see-through speaker on the screen. It stays on top while the
    //  person goes wherever they like. They select words (or click where to start) in any program and press the speaker; Amit reads aloud from
    //  there in the person's own saved Amit voice. Press it again to pause or resume. Esc, or a right click on the speaker, takes it away.
    //  The speaking is done by amit_talk.html (served at /talk) in a hidden Edge window of its own, because Brian and the other natural voices
    //  exist only in the full Edge. The voice settings come from the person's login: the Amit pages copy them here (/api/talk/voice) when the
    //  person signs in or changes them. With none copied, Talk asks the person to open Amit and sign in.
    // =====================================================================================================
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();

    static TalkForm talkForm;
    static string talkState = "off";          // off | idle | loading | reading | paused
    static readonly object talkLock = new object();
    static long talkSeq = 0;
    static string talkCmd = "none", talkCmdText = "";
    static Process talkHost;
    static long talkHostGen = 0;
    static int talkWaiting = 0;
    static DateTime talkSeen = DateTime.MinValue, talkLastActive = DateTime.UtcNow;
    static string talkVoicePath, talkProfileDir, talkVoiceJson = "";
    static System.Threading.Timer talkTimer;
    static bool talkEscWas;
    static int talkBusy;
    static Rectangle talkBounds = Rectangle.Empty;
    static int talkDownX, talkDownY, talkUpX, talkUpY, talkDownTick, talkUpTick, talkClicks;
    static bool talkDragged, talkGestureKnown;
    static bool talkArmed;                    // v1.35: the speaker was pressed, so the very next click or selection is what gets read (one time only)
    static DateTime talkArmedAt = DateTime.MinValue;
    static System.Threading.Timer talkPendTimer;   // a short wait after the mouse is let go, so a double click or a drag is not read twice
    static TextPatternRange talkRange, talkRangeTmp;   // the words being read, when Windows accessibility gave them (drawn as a highlight)
    static TalkMark talkMark;
    static System.Threading.Timer talkMarkTimer;
    static int talkMarkBusy;

    // Is Amit's voice really playing right now? True for 4 seconds after the last sign of sound from the speaking page (it can never stay stuck on)
    static bool talkWasDictating, talkAutoPaused;   // v1.40: Read pauses by itself while dictation listens, and resumes after
    static DateTime talkSpeakUntil = DateTime.MinValue;   // only used by the watchdog below: 4 seconds after the last sign of sound
    // v1.41: true only when Read STARTED speaking while dictation was already listening (the microphone would hear Amit's own voice).
    // It is cleared the moment Read pauses, ends or stops, or the listening ends, and it is never set by a heartbeat, so it cannot be left on by a late message.
    static bool talkMuteDictation;

    static void TalkSetState(string s)
    {
        lock (talkLock) { talkState = s; if (s != "off") talkLastActive = DateTime.UtcNow; }
        TalkForm f = talkForm;
        try { if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { f.ApplyState(); })); } catch { }
    }

    static void StartTalk()
    {
        if (!TalkVoiceKnown())
        {
            ShowOverlay("Read needs to know your voice\nOpen Amit once while signed in (the Hub, or the Amit Helper window) and Read will use the voice you chose.");
            HideOverlayLater(7000);
            Log("Talk: no saved voice has been copied here yet");
            return;
        }
        if (talkForm != null && talkState != "off")
        {
            TalkForm tf0 = talkForm; int px = menuOpenX, py = menuOpenY;
            try { if (tf0.IsHandleCreated) tf0.BeginInvoke(new Action(delegate { tf0.MoveNear(px, py); })); } catch { }
            Log("Talk: the speaker was already on the screen; moved it to the pointer");
            return;
        }
        talkGestureKnown = false;          // the click that chose Talk on the ring is not "where to read from"
        talkArmed = false;
        TalkSetState("idle");
        int ox = menuOpenX, oy = menuOpenY;
        Thread t = new Thread(delegate ()
        {
            try { using (TalkForm f = new TalkForm(ox, oy)) { talkForm = f; Application.Run(f); } }
            catch (Exception ex) { Log("Talk: " + ex.Message); }
            finally { talkForm = null; TalkSetState("off"); }
        });
        t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        talkEscWas = (GetAsyncKeyState(0x1B) & 0x8000) != 0;
        if (talkTimer != null) talkTimer.Dispose();
        talkTimer = new System.Threading.Timer(delegate { TalkTick(); }, null, 80, 80);
        Log("Talk: the speaker is on the screen");
    }

    static void TalkClose(string why)
    {
        Log("Talk: closed (" + why + ")");
        talkArmed = false; TalkCancelPending();
        try { lock (talkLock) { if (talkClickTimer != null) { talkClickTimer.Dispose(); talkClickTimer = null; } } } catch { }
        if (talkSettingsOpen) TalkHideSettings();
        try { TalkCommand("stop", ""); } catch { }
        TalkSetState("off");
        TalkMarkClear();
        TalkMark mk = talkMark;
        try { if (mk != null && mk.IsHandleCreated) mk.BeginInvoke(new Action(delegate { mk.Close(); })); } catch { }
        TalkForm f = talkForm;
        try { if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { f.Close(); })); } catch { }
        try { if (talkTimer != null) { talkTimer.Dispose(); talkTimer = null; } } catch { }
        ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(700); TalkCloseHost(); });
    }

    // every 80 ms while the speaker is showing: Esc takes it away (Esc is not held back from the program underneath), and a hidden window
    // closed by hand or idle for 3 minutes is tidied up
    static void TalkTick()
    {
        try
        {
            if (talkState == "off") return;
            bool esc = (GetAsyncKeyState(0x1B) & 0x8000) != 0;
            if (esc && !talkEscWas && state != ST_MENU) { talkEscWas = true; TalkClose("Esc pressed"); return; }
            talkEscWas = esc;
            // dictation (or Voice) starts while Amit is reading: Amit pauses so the person can speak; when the listening ends, it carries on where it was
            bool dictating = state == ST_LISTEN || state == ST_FINISH || state == ST_STOPPEND;
            if (dictating && !talkWasDictating && talkState == "reading") { talkAutoPaused = true; TalkCommand("pause", ""); TalkMarkHide(); Log("Talk: reading paused while dictation listens (highlight hidden)"); }
            else if (!dictating && talkWasDictating && talkAutoPaused)
            {
                talkAutoPaused = false;
                if (talkState == "paused") { TalkCommand("resume", ""); TalkMarkShow(); Log("Talk: dictation finished; reading carries on (highlight back)"); }
            }
            talkWasDictating = dictating;
            if (talkMuteDictation && !dictating) talkMuteDictation = false;       // the listening ended: nothing is muted any more
            if (talkMuteDictation && talkState != "reading") talkMuteDictation = false;
            if (talkArmed && talkPendTimer == null && (DateTime.UtcNow - talkArmedAt).TotalSeconds > 90) TalkDisarm("no spot was chosen within 90 seconds");
            // watchdog: "reading" with no sign of sound for 9 seconds means the speaking page lost track of its own reading: back to waiting
            if (talkState == "reading" && DateTime.UtcNow > talkSpeakUntil.AddSeconds(5))
            {
                Log("Talk: no sound for a while, so the reading is treated as finished");
                talkMuteDictation = false;
                TalkMarkClear();
                TalkSetState(talkArmed ? "armed" : "idle");
            }
            if ((talkState == "reading" || talkState == "paused" || talkState == "loading") && talkHost != null)
            {
                bool dead = false;
                try { dead = talkHost.HasExited; } catch { dead = true; }
                if (dead) { lock (talkLock) { talkHost = null; talkHostGen++; talkWaiting = 0; talkSeen = DateTime.MinValue; } TalkSetState("idle"); }
            }
            // the hidden Edge window is the heavy part (about 270 MB private, 15 processes), so it only lives while it is needed: 30 seconds after the last reading, never while the voice window is open
            if (talkState == "idle" && talkHost != null && !talkSettingsOpen && (DateTime.UtcNow - talkLastActive).TotalSeconds > 30) TalkCloseHost();
        }
        catch { }
    }

    // ---------- one click presses the speaker; a double click opens the voice window (v1.36) ----------
    // A single click is held back for a short moment (the double-click time, at most 400 ms) to see whether a second click follows.
    static System.Threading.Timer talkClickTimer;
    static bool talkSettingsOpen;
    static void TalkClicked()
    {
        lock (talkLock)
        {
            if (talkClickTimer != null)
            {
                talkClickTimer.Dispose(); talkClickTimer = null;
                ThreadPool.QueueUserWorkItem(delegate { TalkOpenSettings(); });
                return;
            }
            int ms = Math.Min(SystemInformation.DoubleClickTime, 400);
            talkClickTimer = new System.Threading.Timer(delegate
            {
                lock (talkLock) { if (talkClickTimer != null) { talkClickTimer.Dispose(); talkClickTimer = null; } }
                TalkPressed();
            }, null, ms, Timeout.Infinite);
        }
    }

    static IntPtr TalkFindWindow()
    {
        IntPtr found = IntPtr.Zero;
        try
        {
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                StringBuilder sb = new StringBuilder(256);
                GetWindowText(h, sb, 256);
                if (sb.ToString().StartsWith("Amit Read (",StringComparison.OrdinalIgnoreCase)) { found = h; return false; }
                return true;
            }, IntPtr.Zero);
        }
        catch { }
        if (found != IntPtr.Zero && found != iconSetTalkWnd) { iconSetTalkWnd = found; SetWindowIconFromFile(found, iconReadPath, ref iconBigTalk, ref iconSmallTalk); }
        return found;
    }

    // the voice window is the same hidden Edge page, brought on screen next to the speaker
    static void TalkOpenSettings()
    {
        if (talkState == "off") return;
        if (!TalkEnsureHost())
        {
            ShowOverlay("Read could not open its voice window\nEdge was not found, or its window did not open.");
            HideOverlayLater(5000);
            return;
        }
        talkSettingsOpen = true;
        TalkCommand("settings", "");
        IntPtr h = IntPtr.Zero;
        for (int i = 0; i < 30 && h == IntPtr.Zero; i++) { h = TalkFindWindow(); if (h == IntPtr.Zero) Thread.Sleep(100); }
        if (h == IntPtr.Zero) { talkSettingsOpen = false; Log("Talk: the voice window could not be found"); return; }
        try
        {
            Rectangle b = talkBounds;
            Rectangle wa = Screen.FromPoint(new Point(b.X, b.Y)).WorkingArea;
            int w = 440, ht = 720;
            int x = b.Right + 12; if (x + w > wa.Right) x = b.Left - 12 - w; if (x < wa.Left) x = wa.Left + 20;
            int y = Math.Max(wa.Top + 10, Math.Min(wa.Bottom - ht - 10, b.Top - ht / 2));
            ShowWindow(h, 9);
            SetWindowPos(h, IntPtr.Zero, x, y, w, ht, 0x0044);
            SetForegroundWindow(h);
            Log("Talk: the voice window is open next to the speaker");
        }
        catch (Exception ex) { Log("Talk: voice window: " + ex.Message); }
    }

    static void TalkHideSettings()
    {
        talkSettingsOpen = false;
        try { IntPtr h = TalkFindWindow(); if (h != IntPtr.Zero) ShowWindow(h, 7); } catch { }
    }

    // ---------- the speaker was pressed (v1.35: one shot) ----------
    // Waiting: it becomes READY, and the very next click or selection is what gets read, one time; then it goes back to waiting and the person is free to
    // use the computer. Ready: pressing again cancels. Reading: pauses it, and the very next click or selection is read instead (pressing again with no new
    // spot resumes). Paused: pressing resumes.
    static void TalkPressed()
    {
        talkAutoPaused = false;     // the person took over: dictation ending no longer resumes the reading by itself
        string st; lock (talkLock) st = talkState;
        if (st == "loading") return;
        if (st == "idle") { TalkArm(); TalkSetState("armed"); TalkReadExistingSelection(); return; }
        if (st == "armed") { TalkDisarm("pressed again"); return; }
        if (st == "reading") { TalkCommand("pause", ""); TalkArm(); return; }
        if (st == "paused") { talkArmed = false; TalkCancelPending(); TalkCommand("resume", ""); TalkRefresh(); return; }
    }

    // 3.23: a selection that already exists is read the moment the speaker is pressed (clicking the words first would un-select them).
    // If nothing is selected, it simply stays ready for the next click or selection, as before.
    static bool talkSelOnly;
    static void TalkReadExistingSelection()
    {
        if (Interlocked.CompareExchange(ref talkBusy, 1, 0) != 0) return;
        Thread t = new Thread(delegate ()
        {
            try
            {
                string how = ""; string text = "";
                talkSelOnly = true;
                try { text = TalkCapture(out how); } finally { talkSelOnly = false; }
                if (String.IsNullOrEmpty(text) || text.Trim().Length == 0) return;   // nothing chosen yet: stay ready
                if (!talkArmed) return;                                               // pressed again or cancelled meanwhile
                talkArmed = false; TalkCancelPending();
                TalkSetState("loading");
                TalkMarkClear();
                if (text.Length > 100000) text = text.Substring(0, 100000);
                Log("Talk: " + text.Length + " characters to read (" + how + ", already selected when the speaker was pressed)");
                if (!TalkEnsureHost())
                {
                    TalkSetState("idle");
                    ShowOverlay("Read could not start\nEdge was not found, or its speaking window did not open.");
                    HideOverlayLater(5000);
                    return;
                }
                TalkCommand("speak", text);
                TalkMarkShow();
                TalkWaitStarted();
            }
            catch (Exception ex) { Log("Talk: " + ex.Message); }
            finally { Interlocked.Exchange(ref talkBusy, 0); }
        });
        t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
    }

    static void TalkArm()
    {
        talkArmed = true; talkArmedAt = DateTime.UtcNow;
        TalkCancelPending();
        TalkRefresh();
        Log("Talk: ready; the next click or selection will be read");
    }

    static void TalkDisarm(string why)
    {
        talkArmed = false;
        TalkCancelPending();
        if (talkState == "armed") TalkSetState("idle"); else TalkRefresh();
        Log("Talk: no longer ready (" + why + ")");
    }

    static void TalkRefresh()
    {
        TalkForm f = talkForm;
        try { if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { f.ApplyState(); })); } catch { }
    }

    static void TalkCancelPending()
    {
        try { if (talkPendTimer != null) { talkPendTimer.Dispose(); talkPendTimer = null; } } catch { }
    }

    // a short moment after the mouse was let go (so a double click, or a drag, is not read twice): read what was chosen
    static void TalkGestureFired()
    {
        TalkCancelPending();
        if (!talkArmed) return;
        if (Interlocked.CompareExchange(ref talkBusy, 1, 0) != 0) return;
        talkArmed = false;
        string prev; lock (talkLock) prev = talkState;
        Thread t = new Thread(delegate ()
        {
            try { TalkReadFromHere(prev); }
            catch (Exception ex) { Log("Talk: " + ex.Message); TalkSetState("idle"); }
            finally { Interlocked.Exchange(ref talkBusy, 0); }
        });
        t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
    }

    static void TalkReadFromHere(string prev)
    {
        TalkSetState("loading");
        TalkMarkClear();
        string how;
        string text = TalkCapture(out how);
        if (String.IsNullOrEmpty(text) || text.Trim().Length == 0)
        {
            bool chose = talkDragged || talkClicks >= 2;      // they highlighted something: always say so; a plain click on a button or menu is not a reading spot
            string what = chose ? "" : TalkControlUnder(talkUpX, talkUpY);
            Log("Talk: nothing found to read" + (what.Length > 0 ? " (that was a " + what + ")" : ""));
            if (what.Length > 0)
            {
                TalkSetState(prev == "paused" || prev == "reading" ? "paused" : "idle");
                ShowOverlay("That is a " + what + ", not text\nPress the speaker, then click the words you want read.");
                HideOverlayLater(4500);
                return;
            }
            TalkSorry();
            return;
        }
        if (text.Length > 100000) text = text.Substring(0, 100000);
        Log("Talk: " + text.Length + " characters to read (" + how + ")");
        if (!TalkEnsureHost())
        {
            TalkSetState("idle");
            ShowOverlay("Read could not start\nEdge was not found, or its speaking window did not open.");
            HideOverlayLater(5000);
            return;
        }
        TalkCommand("speak", text);
        TalkMarkShow();
        TalkWaitStarted();
    }

    // 1.58: Amit says something out loud with the Read voice (the person's own), no screen text: used for the greeting when a phone photo is sent to Amit
    public static void TalkSay(string msg)
    {
        try { if (TalkEnsureHost()) { TalkCommand("speak", msg); TalkWaitStarted(); } }
        catch (Exception ex) { Log("Talk: could not say the greeting (" + ex.Message + ")"); }
    }

    // 1.58: the Amit Live window has just put the cursor in its message box (x, y = where, on the screen): switch dictation on there so the person can just start talking.
    // If Amit is still saying his greeting it waits (up to 25 seconds) until he has finished, so the microphone never hears him; the words are then typed into the box.
    public static string ChatDictateReady(int x, int y)
    {
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                for (int i = 0; i < 125 && (talkState == "reading" || talkState == "loading"); i++) Thread.Sleep(200);
                Thread.Sleep(500);
                Log("Amit Live window: chat is ready, starting dictation at " + x + "," + y);
                StartDictationFromMenu(x, y);
            }
            catch (Exception ex) { Log("ChatDictateReady: " + ex.Message); }
        });
        return "{\"ok\":true}";
    }

    // Amit says it out loud, in the person's own voice, and the words also show on the screen: never a silent failure
    static void TalkSorry()
    {
        string msg = "Sorry, I'm not able to read this.";
        ShowOverlay(msg + "\nThat program does not share its words with Amit. Try highlighting the words first.");
        HideOverlayLater(6000);
        if (TalkEnsureHost()) { TalkCommand("speak", msg); TalkWaitStarted(); }
        else TalkSetState("idle");
    }

    static void TalkWaitStarted()
    {
        for (int i = 0; i < 150; i++) { Thread.Sleep(100); if (talkState != "loading") return; }
        if (talkState == "loading")
        {
            TalkSetState("idle");
            TalkMarkClear();
            ShowOverlay("Read did not start\nCheck the internet connection and try again.");
            HideOverlayLater(5000);
            Log("Talk: the speaking page did not start within 15 seconds");
        }
    }

    // what is under the pointer when it is clearly a control and not words: a button, a menu, a tab, a scroll bar...
    static string TalkControlUnder(int x, int y)
    {
        return TalkTimed(delegate ()
        {
            try
            {
                AutomationElement el = AutomationElement.FromPoint(new System.Windows.Point(x, y));
                if (el == null) return "";
                int id = el.Current.ControlType.Id;
                if (id == ControlType.Button.Id || id == ControlType.SplitButton.Id) return "button";
                if (id == ControlType.MenuItem.Id || id == ControlType.Menu.Id || id == ControlType.MenuBar.Id) return "menu";
                if (id == ControlType.ToolBar.Id) return "toolbar";
                if (id == ControlType.TabItem.Id) return "tab";
                if (id == ControlType.TitleBar.Id) return "title bar";
                if (id == ControlType.ScrollBar.Id || id == ControlType.Thumb.Id) return "scroll bar";
                if (id == ControlType.CheckBox.Id || id == ControlType.RadioButton.Id) return "choice box";
                if (id == ControlType.Slider.Id || id == ControlType.ProgressBar.Id) return "slider";
            }
            catch { }
            return "";
        }, 1500);
    }

    // ---------- finding the words: selection first, then "from the click to the end", then the clipboard ----------
    static string TalkClass(IntPtr h)
    {
        try { StringBuilder sb = new StringBuilder(128); GetClassName(h, sb, 128); return sb.ToString(); } catch { return ""; }
    }

    static string TalkCapture(out string how)
    {
        how = "";
        IntPtr fg = GetForegroundWindow();
        string cls = TalkClass(fg);
        // Ctrl+C in a console window stops the program running in it, so the copy is never tried there
        bool console = cls == "ConsoleWindowClass" || cls == "CASCADIA_HOSTING_WINDOW_CLASS" || cls == "mintty" || cls == "VirtualConsoleClass" || cls == "PuTTY";
        bool recent = talkGestureKnown && Environment.TickCount - talkUpTick < 600000;
        bool selected = !recent || talkDragged || talkClicks >= 2;
        talkRange = null; talkRangeTmp = null;
        string t = TalkTimed(delegate () { return TalkUiaSelection(); }, 2500);
        if (t.Trim().Length > 0) { how = "the selection, through Windows accessibility"; talkRange = talkRangeTmp; return t; }
        if (talkSelOnly)   // the speaker was just pressed: only a selection that already exists counts (never a copy of a line nobody chose)
        {
            if (recent && (talkDragged || talkClicks >= 2) && !console)
            {
                t = TalkClipboardCopy();
                if (t.Trim().Length > 0) { how = "the selection, copied"; return t; }
            }
            return "";
        }
        if (selected && !console)
        {
            t = TalkClipboardCopy();
            if (t.Trim().Length > 0) { how = "the selection, copied"; return t; }
        }
        if (recent)
        {
            int cx = talkUpX, cy = talkUpY;
            talkRangeTmp = null;
            t = TalkTimed(delegate () { return TalkUiaFromPoint(cx, cy); }, 3000);
            if (t.Trim().Length > 0) { how = "from the click to the end of its paragraph"; talkRange = talkRangeTmp; return t; }
        }
        if (!selected && !console)
        {
            t = TalkClipboardCopy();
            if (t.Trim().Length > 0) { how = "copied"; return t; }
        }
        return "";
    }

    // when Windows accessibility cannot say where the paragraph ends: stop at the first blank line, or at a sentence end before 2500 characters
    static string TalkTrimToParagraph(string s)
    {
        if (s == null) return "";
        int cut = s.IndexOf("\n\n", StringComparison.Ordinal);
        if (cut < 0) cut = s.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        if (cut > 0) s = s.Substring(0, cut);
        if (s.Length > 2500)
        {
            int e = s.LastIndexOfAny(new char[] { '.', '!', '?' }, 2499);
            s = e > 200 ? s.Substring(0, e + 1) : s.Substring(0, 2500);
        }
        return s;
    }

    static string TalkTimed(Func<string> f, int ms)
    {
        string r = "";
        Thread th = new Thread(delegate () { try { r = f(); } catch { } });
        th.IsBackground = true; th.SetApartmentState(ApartmentState.MTA); th.Start();
        if (!th.Join(ms)) { Log("Talk: Windows accessibility did not answer within " + ms + " ms"); return ""; }
        return r ?? "";
    }

    static string TalkUiaSelection()
    {
        try
        {
            AutomationElement el = AutomationElement.FocusedElement;
            for (int up = 0; el != null && up < 4; up++)
            {
                object po;
                if (el.TryGetCurrentPattern(TextPattern.Pattern, out po))
                {
                    TextPatternRange[] sel = ((TextPattern)po).GetSelection();
                    if (sel != null && sel.Length > 0)
                    {
                        string s = sel[0].GetText(300000);
                        if (!String.IsNullOrEmpty(s) && s.Trim().Length > 0) { talkRangeTmp = sel[0]; return s; }
                    }
                }
                el = TreeWalker.ControlViewWalker.GetParent(el);
            }
        }
        catch { }
        return "";
    }

    static string TalkUiaFromPoint(int x, int y)
    {
        try
        {
            System.Windows.Point pt = new System.Windows.Point(x, y);
            AutomationElement el = AutomationElement.FromPoint(pt);
            for (int up = 0; el != null && up < 6; up++)
            {
                object po;
                if (el.TryGetCurrentPattern(TextPattern.Pattern, out po))
                {
                    TextPattern tp = (TextPattern)po;
                    TextPatternRange r = tp.RangeFromPoint(pt);
                    if (r != null)
                    {
                        // from the clicked word to the end of its paragraph
                        r.ExpandToEnclosingUnit(TextUnit.Word);
                        bool paraOk = false;
                        try
                        {
                            TextPatternRange para = tp.RangeFromPoint(pt);
                            para.ExpandToEnclosingUnit(TextUnit.Paragraph);
                            r.MoveEndpointByRange(TextPatternRangeEndpoint.End, para, TextPatternRangeEndpoint.End);
                            paraOk = true;
                        }
                        catch { }
                        string s;
                        if (paraOk) s = r.GetText(30000);
                        else
                        {
                            r.MoveEndpointByRange(TextPatternRangeEndpoint.End, tp.DocumentRange, TextPatternRangeEndpoint.End);
                            s = TalkTrimToParagraph(r.GetText(30000));
                        }
                        if (!String.IsNullOrEmpty(s) && s.Trim().Length > 0) { talkRangeTmp = paraOk ? r : null; return s; }
                    }
                }
                el = TreeWalker.ControlViewWalker.GetParent(el);
            }
        }
        catch { }
        return "";
    }

    // Copies the selection with Ctrl+C and puts back whatever was on the clipboard before (needs a thread with its own message loop: STA)
    static string TalkClipboardCopy()
    {
        try
        {
            uint before = GetClipboardSequenceNumber();
            DataObject saved = TalkClipSave();
            bool wasEmpty = saved == null || saved.GetFormats().Length == 0;
            INPUT[] a = new INPUT[4];
            a[0] = TalkKey(0x11, false); a[1] = TalkKey(0x43, false); a[2] = TalkKey(0x43, true); a[3] = TalkKey(0x11, true);
            SendInput(4, a, Marshal.SizeOf(typeof(INPUT)));
            bool changed = false;
            for (int i = 0; i < 12; i++) { Thread.Sleep(50); if (GetClipboardSequenceNumber() != before) { changed = true; Thread.Sleep(60); break; } }
            if (!changed) return "";
            string got = "";
            for (int k = 0; k < 5 && got.Length == 0; k++)
            {
                try { if (Clipboard.ContainsText()) got = Clipboard.GetText(); } catch { }
                if (got.Length == 0) Thread.Sleep(40);
            }
            try
            {
                if (wasEmpty) Clipboard.Clear();
                else if (saved != null) Clipboard.SetDataObject(saved, true, 5, 40);
            }
            catch { }
            return got;
        }
        catch (Exception ex) { Log("Talk: the copy did not work (" + ex.Message + ")"); return ""; }
    }

    static INPUT TalkKey(ushort vk, bool up)
    {
        INPUT i = new INPUT();
        i.type = 1; i.u.ki.wVk = vk; i.u.ki.dwFlags = up ? 2u : 0u; i.u.ki.dwExtraInfo = MARK;
        return i;
    }

    static DataObject TalkClipSave()
    {
        try
        {
            IDataObject d = Clipboard.GetDataObject();
            if (d == null) return null;
            DataObject copy = new DataObject();
            foreach (string f in d.GetFormats(false))
            {
                try
                {
                    object o = d.GetData(f, false);
                    if (o == null) continue;
                    MemoryStream ms = o as MemoryStream;
                    if (ms != null) copy.SetData(f, false, new MemoryStream(ms.ToArray()));
                    else if (o is string || o is string[] || o is byte[]) copy.SetData(f, false, o);
                    else if (o is Image) copy.SetData(f, false, ((Image)o).Clone());
                }
                catch { }
            }
            return copy;
        }
        catch { return null; }
    }

    // called from the mouse hook for every left press and release that is not on the speaker itself
    static void TalkNoteMouse(int msg, int x, int y)
    {
        try
        {
            if (talkBounds.Contains(x, y)) return;
            if (msg == 0x201)
            {
                int now = Environment.TickCount;
                bool near = Math.Abs(x - talkDownX) < 8 && Math.Abs(y - talkDownY) < 8;
                talkClicks = (near && now - talkDownTick <= SystemInformation.DoubleClickTime) ? talkClicks + 1 : 1;
                talkDownX = x; talkDownY = y; talkDownTick = now;
                if (talkArmed) TalkCancelPending();        // another press right away: a double click or the start of a drag, not the end of the choice
            }
            else
            {
                talkUpX = x; talkUpY = y; talkUpTick = Environment.TickCount; talkGestureKnown = true;
                talkDragged = Math.Abs(x - talkDownX) > 6 || Math.Abs(y - talkDownY) > 6 || (GetAsyncKeyState(0x10) & 0x8000) != 0;
                if (talkArmed) { TalkCancelPending(); talkPendTimer = new System.Threading.Timer(delegate { TalkGestureFired(); }, null, 400, Timeout.Infinite); }
            }
        }
        catch { }
    }

    // ---------- the hidden Edge window that does the speaking (same idea as the listening window) ----------
    static void TalkCommand(string name, string text)
    {
        lock (talkLock) { talkSeq++; talkCmd = name; talkCmdText = text ?? ""; Monitor.PulseAll(talkLock); }
    }

    // the speaking page asks "any command for me?" and is held here (up to 20 s) until there is one (the bridge's /api/talk/wait calls this)
    public static string TalkWait(long since, int timeoutMs)
    {
        long myGen;
        lock (talkLock) { myGen = talkHostGen; talkWaiting++; talkSeen = DateTime.UtcNow; }
        try
        {
            lock (talkLock)
            {
                if (since < 0 || since > talkSeq) return "{\"seq\":" + talkSeq + ",\"cmd\":\"none\"}";
                if (talkSeq <= since) Monitor.Wait(talkLock, timeoutMs);
                if (talkSeq > since) return "{\"seq\":" + talkSeq + ",\"cmd\":\"" + talkCmd + "\",\"text\":\"" + JsonEsc(talkCmdText) + "\"}";
                return "{\"seq\":" + talkSeq + ",\"cmd\":\"none\"}";
            }
        }
        finally { lock (talkLock) { if (myGen == talkHostGen) { talkWaiting--; talkSeen = DateTime.UtcNow; } } }
    }

    static bool TalkPageAlive()
    {
        lock (talkLock)
        {
            if (talkHost != null)
            {
                bool dead = false;
                try { dead = talkHost.HasExited; } catch { dead = true; }
                if (dead) { talkHost = null; talkHostGen++; talkWaiting = 0; talkSeen = DateTime.MinValue; }
            }
            return talkWaiting > 0 || (DateTime.UtcNow - talkSeen).TotalSeconds < 4;
        }
    }

    static bool TalkEnsureHost()
    {
        if (TalkPageAlive()) return true;
        string exe = FindBrowser();
        if (exe == null) { Log("Talk: no Edge or Chrome found"); return false; }
        try
        {
            Directory.CreateDirectory(talkProfileDir);
            string args = "--user-data-dir=\"" + talkProfileDir + "\" --no-first-run --no-default-browser-check --disable-sync"
                + " --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --autoplay-policy=no-user-gesture-required"
                + " --disable-features=Translate,CalculateNativeWinOcclusion,IntensiveWakeUpThrottling,OptimizationHints,MediaRouter,IsolateOrigins,site-per-process"
                + " --disable-extensions --disable-background-networking --disable-component-update --disable-default-apps --disable-breakpad --disable-domain-reliability --no-pings"
                + " --disable-gpu --disable-software-rasterizer --renderer-process-limit=1 --disable-site-isolation-trials --disable-background-mode --disable-print-preview --disable-sync"
                + " --app=http://localhost:" + bridgePort + "/talk?host=1 --window-size=300,200 --window-position=-32000,-32000";
            IntPtr fg = GetForegroundWindow();
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = true;
            psi.WindowStyle = ProcessWindowStyle.Minimized;
            Process p = Process.Start(psi);
            lock (talkLock) { talkHost = p; talkHostGen++; talkWaiting = 0; talkSeen = DateTime.MinValue; }
            Log("Talk: started the speaking page in " + (exe.IndexOf("msedge", StringComparison.OrdinalIgnoreCase) >= 0 ? "Edge" : "Chrome") + " (off-screen, minimized)");
            ThreadPool.QueueUserWorkItem(delegate { TalkKeepHidden(fg); });
        }
        catch (Exception ex) { Log("Talk: could not start the browser (" + ex.Message + ")"); return false; }
        for (int i = 0; i < 120; i++) { if (TalkPageAlive()) return true; Thread.Sleep(100); }
        Log("Talk: the speaking page did not connect within 12 seconds");
        return false;
    }

    // for a few seconds after the speaking window starts: if it came up anyway, minimize it and give focus back to the window the person was using
    static void TalkKeepHidden(IntPtr previous)
    {
        try
        {
            bool refocused = false;
            for (int n = 0; n < 30; n++)
            {
                Thread.Sleep(150);
                IntPtr found = IntPtr.Zero;
                EnumWindows(delegate (IntPtr h, IntPtr l)
                {
                    if (!IsWindowVisible(h)) return true;
                    StringBuilder sb = new StringBuilder(256);
                    GetWindowText(h, sb, 256);
                    if (sb.ToString().StartsWith("Amit Read (",StringComparison.OrdinalIgnoreCase)) { found = h; return false; }
                    return true;
                }, IntPtr.Zero);
                if (found != IntPtr.Zero && found != iconSetTalkWnd) { iconSetTalkWnd = found; SetWindowIconFromFile(found, iconReadPath, ref iconBigTalk, ref iconSmallTalk); }
                if (found != IntPtr.Zero && !IsIconic(found) && !talkSettingsOpen)
                {
                    ShowWindow(found, 7);
                    if (!refocused) { refocused = true; if (previous != IntPtr.Zero && !IsIconic(previous)) SetForegroundWindow(previous); }
                }
                if (refocused && n > 12) break;
            }
        }
        catch { }
    }

    static void TalkCloseHost()
    {
        Process h;
        lock (talkLock) { h = talkHost; talkHost = null; talkHostGen++; talkWaiting = 0; talkSeen = DateTime.MinValue; }
        if (h == null) return;
        try { if (!h.HasExited) { h.CloseMainWindow(); if (!h.WaitForExit(1500)) h.Kill(); } } catch { }
    }

    // what the speaking page reports (the bridge's /api/talk/event calls this): body is {"e":"started","m":"..."}
    public static void TalkEvent(string body)
    {
        try
        {
            if (String.IsNullOrEmpty(body)) return;
            string e = TalkField(body, "e"), m = TalkField(body, "m");
            if (e != "speaking") Log("Talk page: " + e + (m.Length > 0 ? " (" + m + ")" : ""));
            if (e == "started") { talkSpeakUntil = DateTime.UtcNow.AddSeconds(4); TalkSetState("reading"); if (SessionActive()) { talkMuteDictation = true; try { HideOverlay(); } catch { } } }   // dictation was listening: its box goes away while Amit reads
            else if (e == "speaking")   // a heartbeat from the page every 1.5 s while sound is really playing: it only keeps the watchdog quiet
            {
                if (talkState == "reading") talkSpeakUntil = DateTime.UtcNow.AddSeconds(4);
            }
            else if (e == "paused") { talkSpeakUntil = DateTime.MinValue; talkMuteDictation = false; TalkSetState("paused"); }
            else if (e == "resumed") { talkSpeakUntil = DateTime.UtcNow.AddSeconds(4); talkMuteDictation = SessionActive(); TalkSetState("reading"); }
            else if (e == "ended" || e == "stopped") { talkSpeakUntil = DateTime.MinValue; talkMuteDictation = false; TalkMarkClear(); if (talkState != "off") TalkSetState(talkArmed ? "armed" : "idle"); }
            else if (e == "error") { TalkSetState("idle"); ShowOverlay("Read could not read that\n" + m); HideOverlayLater(5000); }
            else if (e == "novoice") { TalkSetState("idle"); ShowOverlay("Read needs to know your voice\nOpen Amit once while signed in, then try again."); HideOverlayLater(6000); }
            else if (e == "fallback") { /* the saved voice is not in this browser: Amit quietly uses the closest one (logged above); no box on the screen */ }
            else if (e == "settingsclosed") TalkHideSettings();
        }
        catch { }
    }

    static string TalkField(string json, string key)
    {
        string k = "\"" + key + "\":\"";
        int i = json.IndexOf(k, StringComparison.Ordinal);
        if (i < 0) return "";
        i += k.Length;
        int j = json.IndexOf('"', i);
        return j < 0 ? "" : json.Substring(i, j - i);
    }

    // ---------- the person's saved voice, copied here from their login ----------
    // A voice changed in the voice window (next to the speaker) is kept here at once and marked "waiting for the login" (talk_voice.json.pending).
    // The next Amit page that loads under the person's login is handed it back (TalkVoiceSet answers with "pending"), writes it into their saved
    // voice in the database, and confirms (TalkVoiceAck). Until then the copy from the database does not overwrite it, so a change is never lost.
    static bool talkVoiceDirty;
    static string talkDirtyPath;
    static void TalkVoiceLoad()
    {
        try
        {
            talkDirtyPath = talkVoicePath + ".pending";
            talkVoiceDirty = File.Exists(talkDirtyPath);
            if (talkVoicePath != null && File.Exists(talkVoicePath)) talkVoiceJson = File.ReadAllText(talkVoicePath, Encoding.UTF8);
        }
        catch { }
    }
    static bool TalkVoiceKnown() { return !String.IsNullOrEmpty(talkVoiceJson); }
    public static string TalkVoiceGet() { return TalkVoiceKnown() ? talkVoiceJson : "{}"; }
    static bool TalkVoiceLooksRight(string b)
    {
        return b.Length >= 2 && b.Length <= 4000 && b[0] == '{' && (b.IndexOf("voice_name", StringComparison.Ordinal) >= 0 || b.IndexOf("voice_rate", StringComparison.Ordinal) >= 0);
    }
    // from the Amit pages (they hold the login). force = the person just saved it in About Me, so it wins over a waiting change.
    public static string TalkVoiceSet(string body, string force)
    {
        try
        {
            string b = (body ?? "").Trim();
            if (!TalkVoiceLooksRight(b)) return "{\"ok\":false}";
            if (talkVoiceDirty && force != "1") return "{\"ok\":true,\"pending\":" + talkVoiceJson + "}";
            bool first = !TalkVoiceKnown();
            talkVoiceJson = b;
            File.WriteAllText(talkVoicePath, b, new UTF8Encoding(false));
            if (talkVoiceDirty) { talkVoiceDirty = false; try { File.Delete(talkDirtyPath); } catch { } }
            if (first) Log("Talk: the person's saved voice was copied here");
            return "{\"ok\":true}";
        }
        catch (Exception ex) { return "{\"ok\":false,\"error\":\"" + JsonEsc(ex.Message) + "\"}"; }
    }
    // from the voice window: kept here now, and waiting to be written to the login
    public static string TalkVoiceSave(string body)
    {
        try
        {
            string b = (body ?? "").Trim();
            if (!TalkVoiceLooksRight(b)) return "{\"ok\":false}";
            talkVoiceJson = b;
            File.WriteAllText(talkVoicePath, b, new UTF8Encoding(false));
            talkVoiceDirty = true;
            File.WriteAllText(talkDirtyPath, "1");
            Log("Talk: a new voice was saved from the voice window (waiting to be written to the login)");
            return "{\"ok\":true}";
        }
        catch (Exception ex) { return "{\"ok\":false,\"error\":\"" + JsonEsc(ex.Message) + "\"}"; }
    }
    // the Amit page wrote the waiting voice into the person's saved voice
    public static string TalkVoiceAck()
    {
        try
        {
            if (talkVoiceDirty) { talkVoiceDirty = false; try { File.Delete(talkDirtyPath); } catch { } Log("Talk: the new voice is now saved under the person's login"); }
            return "{\"ok\":true}";
        }
        catch { return "{\"ok\":false}"; }
    }

    // ---------- the highlight over the words being read (only where Windows accessibility says where the words are) ----------
    static void TalkMarkShow()
    {
        if (talkRange == null) return;
        try
        {
            if (talkMark == null)
            {
                Thread t = new Thread(delegate ()
                {
                    try { using (TalkMark m = new TalkMark()) { talkMark = m; Application.Run(m); } }
                    catch (Exception ex) { Log("Talk: highlight window: " + ex.Message); }
                    finally { talkMark = null; }
                });
                t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
            }
            if (talkMarkTimer == null) talkMarkTimer = new System.Threading.Timer(delegate { TalkMarkTick(); }, null, 150, 400);
        }
        catch (Exception ex) { Log("Talk: highlight: " + ex.Message); }
    }

    // hides the highlight for a while (dictation is listening) but remembers where the words are, so TalkMarkShow brings it back in the same place
    static void TalkMarkHide()
    {
        try { if (talkMarkTimer != null) { talkMarkTimer.Dispose(); talkMarkTimer = null; } } catch { }
        TalkMark m = talkMark;
        try { if (m != null && m.IsHandleCreated) m.BeginInvoke(new Action(delegate { m.SetRects(new List<Rectangle>()); })); } catch { }
    }

    // takes the highlight away (the window itself stays until the speaker is removed)
    static void TalkMarkClear()
    {
        try { if (talkMarkTimer != null) { talkMarkTimer.Dispose(); talkMarkTimer = null; } } catch { }
        talkRange = null;
        TalkMark m = talkMark;
        try { if (m != null && m.IsHandleCreated) m.BeginInvoke(new Action(delegate { m.SetRects(new List<Rectangle>()); })); } catch { }
    }

    // four times a second: where are the words now (the page may have been scrolled)?
    static void TalkMarkTick()
    {
        if (Interlocked.CompareExchange(ref talkMarkBusy, 1, 0) != 0) return;
        try
        {
            TextPatternRange r = talkRange; TalkMark m = talkMark;
            if (r == null || m == null || !m.IsHandleCreated) return;
            System.Windows.Rect[] rects = null;
            Thread th = new Thread(delegate () { try { rects = r.GetBoundingRectangles(); } catch { rects = null; } });
            th.IsBackground = true; th.SetApartmentState(ApartmentState.MTA); th.Start();
            if (!th.Join(800)) return;
            List<Rectangle> list = new List<Rectangle>();
            if (rects != null)
                foreach (System.Windows.Rect q in rects)
                    if (q.Width > 1 && q.Height > 1 && q.Width < 20000 && q.Height < 20000) list.Add(new Rectangle((int)q.X, (int)q.Y, (int)q.Width, (int)q.Height));
            m.BeginInvoke(new Action(delegate { m.SetRects(list); }));
        }
        catch { }
        finally { Interlocked.Exchange(ref talkMarkBusy, 0); }
    }

    // a see-through window over the whole desktop that lets every click through and never takes focus; it only paints soft gold boxes over the words
    class TalkMark : Form
    {
        List<Rectangle> rects = new List<Rectangle>();

        public TalkMark()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Bounds = SystemInformation.VirtualScreen;
            BackColor = Color.Magenta; TransparencyKey = Color.Magenta; Opacity = 0.35; DoubleBuffered = true;
            Text = "Amit Read highlight";
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008 | 0x00000020; return cp; }   // no focus, no taskbar button, on top, clicks go through
        }

        public void SetRects(List<Rectangle> r)
        {
            bool same = r.Count == rects.Count;
            if (same) for (int i = 0; i < r.Count; i++) if (r[i] != rects[i]) { same = false; break; }
            if (same) return;
            rects = r; Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(232, 190, 70)))
                foreach (Rectangle q in rects) e.Graphics.FillRectangle(b, q.X - vs.X - 2, q.Y - vs.Y - 1, q.Width + 4, q.Height + 2);
        }
    }

    // ---------- the speaker on the screen ----------
    class TalkForm : Form
    {
        bool down, dragged;
        Point downScreen, startLoc;

        public TalkForm(int x, int y)
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Width = 60; Height = 60; DoubleBuffered = true; BackColor = Color.FromArgb(16, 24, 36); Opacity = 0.6; Cursor = Cursors.Hand;
            Text = "Amit Read";
            using (GraphicsPath gp = new GraphicsPath()) { gp.AddEllipse(0, 0, 59, 59); Region = new Region(gp); }
            MoveNear(x, y);
            MouseDown += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) { down = true; dragged = false; downScreen = Cursor.Position; startLoc = Location; }
            };
            MouseMove += delegate (object s, MouseEventArgs e)
            {
                if (!down) return;
                Point c = Cursor.Position;
                if (Math.Abs(c.X - downScreen.X) > 4 || Math.Abs(c.Y - downScreen.Y) > 4) dragged = true;
                if (dragged) Location = new Point(startLoc.X + c.X - downScreen.X, startLoc.Y + c.Y - downScreen.Y);
            };
            MouseUp += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    bool was = down && !dragged; down = false;
                    if (was) TalkClicked();
                }
                else if (e.Button == MouseButtons.Right) ThreadPool.QueueUserWorkItem(delegate { TalkClose("right click on the speaker"); });
            };
            Move += delegate { talkBounds = Bounds; };
        }

        public void MoveNear(int x, int y)
        {
            Rectangle wa = Screen.FromPoint(new Point(x, y)).WorkingArea;
            Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - Width, x - Width / 2)), Math.Max(wa.Top, Math.Min(wa.Bottom - Height, y - Height / 2)));
            talkBounds = Bounds;
        }

        public void ApplyState()
        {
            string st = talkState;
            Opacity = (st == "reading" || talkArmed) ? 0.95 : (st == "paused" || st == "loading") ? 0.8 : 0.6;
            Invalidate();
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008; return cp; }   // never takes focus, no taskbar button, always on top
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            string st = talkState;
            Color ink = st == "loading" ? Color.FromArgb(70, 160, 255) : st == "paused" ? Color.FromArgb(200, 160, 60) : Color.FromArgb(232, 190, 70);
            using (SolidBrush bg = new SolidBrush(st == "reading" ? Color.FromArgb(70, 56, 20) : Color.FromArgb(16, 24, 36))) g.FillEllipse(bg, 1, 1, 57, 57);
            using (Pen rp = new Pen(ink, 2.4f)) g.DrawEllipse(rp, 2, 2, 55, 55);
            if (talkArmed)   // READY: a second, inner ring and a soft gold glow, so it is plain that the next click or selection will be read
            {
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(60, 232, 190, 70))) g.FillEllipse(glow, 6, 6, 47, 47);
                using (Pen rp2 = new Pen(Color.FromArgb(255, 236, 150), 2.0f)) g.DrawEllipse(rp2, 6, 6, 47, 47);
            }
            using (SolidBrush b = new SolidBrush(ink))
                g.FillPolygon(b, new PointF[] { new PointF(16, 25), new PointF(23, 25), new PointF(31, 18), new PointF(31, 42), new PointF(23, 35), new PointF(16, 35) });
            using (Pen p = new Pen(ink, 2.2f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                if (st == "paused") { g.DrawLine(p, 38, 24, 38, 36); g.DrawLine(p, 44, 24, 44, 36); }
                else { g.DrawArc(p, 29, 23, 11, 14, -55f, 110f); g.DrawArc(p, 29, 18, 20, 24, -55f, 110f); }
            }
        }
    }

    // =====================================================================================================
    //  DICTATE WINDOW (v1.56). "Dictate" in Amit Live (the ring, the word "dictate" in Voice, or a bar button) opens ONE window, always in
    //  the top right corner of the screen and always in front. The window (page amit_dictate.html, served by the bridge at /dictate, in an
    //  Edge/Chrome app window with its own profile dictate_profile) hears the person itself and keeps what is said in its own Subject and
    //  Message. Nothing is typed anywhere until the person presses Place and left-clicks a text box: the page asks /api/dictate/place, which
    //  waits here for that click, checks the place with the same text-box test the held-words placing uses, and types the message there
    //  (a new line is Shift+Enter, so a chat box does not send). Esc or /api/dictate/cancel cancels.
    // =====================================================================================================
    static volatile bool dPlacing = false;
    static string dText = "", dResult = null;
    static readonly ManualResetEvent dEvt = new ManualResetEvent(false);
    static DateTime dStart = DateTime.MinValue;
    const int DictatePlaceSeconds = 90;
    static IntPtr dictateWnd = IntPtr.Zero;
    static int dictateOpenedAt = 0;
    static readonly string helperStartId = ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds).ToString();
    public static string StartId() { return helperStartId; }

    static bool IsDictateTitle(string t)
    {
        if (String.IsNullOrEmpty(t)) return false;
        t = t.Trim();
        return t == "Amit Dictate" || t.StartsWith("Amit Dictate - ", StringComparison.Ordinal);
    }

    static IntPtr FindDictateWindowNow()
    {
        IntPtr found = IntPtr.Zero;
        try
        {
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                if (!IsDictateTitle(WindowTitle(h))) return true;
                try
                {
                    uint pid; GetWindowThreadProcessId(h, out pid);
                    string pn = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant();
                    if (pn == "msedge" || pn == "chrome") { found = h; return false; }
                }
                catch { }
                return true;
            }, IntPtr.Zero);
        }
        catch { }
        return found;
    }

    // is the point over the Dictate window itself? (a click there is never a place to put the message)
    static bool OverDictateWindow(int x, int y)
    {
        try
        {
            IntPtr w = dictateWnd;
            if (w == IntPtr.Zero) return false;
            POINT p = new POINT(); p.x = x; p.y = y;
            IntPtr h = WindowFromPoint(p);
            if (h == IntPtr.Zero) return false;
            IntPtr root = GetAncestor(h, 2);   // GA_ROOT
            if (root == IntPtr.Zero) root = h;
            return root == w;
        }
        catch { return false; }
    }

    // v1.65: is the pointer over an Amit preview window (its title ends with " Preview")? There the Voice button is left alone, so the preview can be
    // tried with the real mouse. Only asked when the Voice button is pressed.
    static bool OverPreviewWindow(int x, int y)
    {
        try
        {
            POINT p = new POINT(); p.x = x; p.y = y;
            IntPtr h = WindowFromPoint(p);
            if (h == IntPtr.Zero) return false;
            IntPtr root = GetAncestor(h, 2);   // GA_ROOT
            if (root == IntPtr.Zero) root = h;
            StringBuilder sb = new StringBuilder(256);
            GetWindowText(root, sb, 256);
            string t = sb.ToString();
            return t.StartsWith("Amit ", StringComparison.Ordinal) && t.EndsWith(" Preview", StringComparison.Ordinal);
        }
        catch { return false; }
    }

    // v1.89: the Amit welcome card (sign-in "Amit is waking up", and the one-time permission to watch the computer's health). The page is served by the bridge at /sensors-welcome.
    // ---- v1.90: the checks behind the welcome sequence. The card page asks again and again; each answer is quick and never waits:
    // {"state":"ok"|"fail"|"pending","detail":"words for the card"}. ----
    static bool BarWindowVisible()
    {
        bool found = false;
        try
        {
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                StringBuilder sb = new StringBuilder(64);
                GetWindowText(h, sb, 64);
                if (sb.ToString() == "Amit Helper") { found = true; return false; }
                return true;
            }, IntPtr.Zero);
        }
        catch { }
        return found;
    }
    // first: the first question of this sequence (this is when the bar is shown, once). show: false = only make sure the bar program is running.
    public static string WelcomeBar(bool first, bool show)
    {
        try
        {
            string exe = Path.Combine(barDir ?? "", "AmitBar.exe");
            bool running = Process.GetProcessesByName("AmitBar").Length > 0;
            if (!running && !File.Exists(exe)) return "{\"state\":\"fail\",\"detail\":\"The Helper bar program is not installed on this computer.\"}";
            if (first)
            {
                if (show)
                {
                    bool signaled = false;
                    try { EventWaitHandle h = EventWaitHandle.OpenExisting("Local\\AmitBarWelcome"); h.Set(); h.Close(); signaled = true; Log("Welcome: the Amit Helper bar was shown (30 seconds)"); } catch { }
                    if (!signaled)
                    {
                        ProcessStartInfo psi = new ProcessStartInfo(exe, "--show --welcome"); psi.UseShellExecute = false; Process.Start(psi);
                        Log("Welcome: the Amit Helper bar was started (30 seconds)");
                    }
                }
                else if (!running)
                {
                    ProcessStartInfo psi = new ProcessStartInfo(exe, ""); psi.UseShellExecute = false; Process.Start(psi);
                    Log("Welcome (quiet): the Amit Helper bar was started");
                }
            }
            if (show) return BarWindowVisible() ? "{\"state\":\"ok\",\"detail\":\"Helper ready on the right\"}" : "{\"state\":\"pending\",\"detail\":\"the Helper bar is opening\"}";
            return Process.GetProcessesByName("AmitBar").Length > 0 ? "{\"state\":\"ok\",\"detail\":\"Helper ready\"}" : "{\"state\":\"pending\",\"detail\":\"the Helper bar is starting\"}";
        }
        catch (Exception ex) { Log("WelcomeBar: " + ex.Message); return "{\"state\":\"fail\",\"detail\":\"The Helper bar could not be started.\"}"; }
    }
    public static string WelcomeLive(bool first, bool show)
    {
        try
        {
            if (!hookOk) return "{\"state\":\"fail\",\"detail\":\"The mouse watcher did not start.\"}";
            if (!liveMenu) return "{\"state\":\"ok\",\"detail\":\"Amit Helper is turned off (your choice)\"}";
            EnsureLiveForm();
            LiveForm f = liveForm;
            if (f == null || !f.IsHandleCreated) return "{\"state\":\"fail\",\"detail\":\"The Amit Helper ring could not be created.\"}";
            if (first && show) WelcomeRingOpen();
            return "{\"state\":\"ok\",\"detail\":\"Amit Helper ready\"}";
        }
        catch (Exception ex) { Log("WelcomeLive: " + ex.Message); return "{\"state\":\"fail\",\"detail\":\"Amit Helper could not be checked.\"}"; }
    }
    // The REAL Amit Live ring opens at the pointer through its own opening path (OpenMenu), stays about a second, and closes itself through its own
    // close path (CloseMenu, nothing chosen). Only when the ring is idle: never while the person is really using Amit (dictating, listening, a ring).
    // While this ring is open nothing can be chosen from it (ChooseLive stands still), so a click at sign-in cannot start anything.
    // 1.99: the Amit Pad's Aurora button. Opens the REAL ring at the pointer (same opening path as the welcome), pressed again it closes, and left alone
    // it closes by itself after 8 seconds. Only when nothing else is going on. Choosing from it with the pad: a pad left tap (see the pad "lc" message).
    static System.Threading.Timer padRingTimer;
    static void PadRingToggle()
    {
        try
        {
            if (liveOpen) { CloseMenu("closed from the pad"); return; }
            Point p = Cursor.Position;
            long t;
            lock (sync)
            {
                if (state != ST_IDLE) return;
                token++; t = token;
                state = ST_MENU;
                menuReady = false; liveHover = -1; menuOpenX = p.X; menuOpenY = p.Y; lastUse = DateTime.UtcNow;
            }
            int x = p.X, y = p.Y;
            ThreadPool.QueueUserWorkItem(delegate { OpenMenu(x, y, t); });
            Log("Amit Pad: the Aurora ring was asked to open at " + x + "," + y);
            long tt = t;
            if (padRingTimer != null) padRingTimer.Dispose();
            padRingTimer = new System.Threading.Timer(delegate { try { if (liveOpen && token == tt) CloseMenu("the pad's ring closed itself after 8 seconds"); } catch { } }, null, 8000, Timeout.Infinite);
        }
        catch (Exception ex) { Log("Amit Pad ring: " + ex.Message); }
    }
    static volatile bool welcomeRingActive = false;
    static void WelcomeRingOpen()
    {
        try
        {
            Point p = Cursor.Position;
            long t;
            lock (sync)
            {
                if (state != ST_IDLE || liveOpen) return;
                token++; t = token;
                state = ST_MENU;
                menuReady = false; liveHover = -1; menuOpenX = p.X; menuOpenY = p.Y; lastUse = DateTime.UtcNow;
                welcomeRingActive = true;
            }
            int x = p.X, y = p.Y;
            ThreadPool.QueueUserWorkItem(delegate { OpenMenu(x, y, t); });
            Log("Welcome: the real Amit Live ring was asked to open at " + x + "," + y);
            // The second counts from the moment the ring is really ON SCREEN, not from the request: at sign-in the computer is busy
            // and the ring's first picture can take a while to draw (2026-11-11: on the first real sign-in the ring came and went unseen).
            System.Threading.Thread hold = new System.Threading.Thread(delegate ()
            {
                try
                {
                    int waited = 0;
                    bool shown = false;
                    while (waited < 6000)
                    {
                        Thread.Sleep(50); waited += 50;
                        LiveForm lf = liveForm;
                        if (liveOpen && lf != null && lf.IsHandleCreated && IsWindowVisible(lf.Handle)) { shown = true; break; }
                    }
                    Log("Welcome: the ring was " + (shown ? "on screen after " + waited + " ms" : "NOT on screen after 6 seconds"));
                    Thread.Sleep(5000);   // Robin, 2026-11-11: "the Aurora should stay up for 5 seconds on initialization"
                    CloseMenu("the welcome finished (5 seconds on screen)");
                }
                catch { }
                welcomeRingActive = false;
            });
            hold.IsBackground = true;
            hold.Start();
        }
        catch (Exception ex) { welcomeRingActive = false; Log("WelcomeRingOpen: " + ex.Message); }
    }
    static int welcomeOpenedAt = 0;
    static IntPtr iconBigWelcome = IntPtr.Zero, iconSmallWelcome = IntPtr.Zero;
    // The card page measures what it shows and asks for that outer size (physical pixels): the window's bottom-right corner stays where it is,
    // so the card grows upward and to the left, and shrinks the same way.
    public static string WelcomeSize(int w, int h)
    {
        try
        {
            if (w < 100 || h < 60) return "{\"ok\":false}";
            IntPtr win = IntPtr.Zero;
            EnumWindows(delegate (IntPtr hh, IntPtr l)
            {
                if (!IsWindowVisible(hh)) return true;
                StringBuilder sb = new StringBuilder(256);
                GetWindowText(hh, sb, 256);
                if (sb.ToString().StartsWith("Amit initializing", StringComparison.OrdinalIgnoreCase)) { win = hh; return false; }
                return true;
            }, IntPtr.Zero);
            if (win == IntPtr.Zero) return "{\"ok\":false}";
            RECT r;
            if (!GetWindowRect(win, out r)) return "{\"ok\":false}";
            Rectangle wa = Screen.FromHandle(win).WorkingArea;
            w = Math.Max(240, Math.Min(w, wa.Width)); h = Math.Max(120, Math.Min(h, wa.Height));
            SetWindowPos(win, IntPtr.Zero, r.right - w, r.bottom - h, w, h, 0x0004 | 0x0010);   // no z-order change, no activation
            return "{\"ok\":true}";
        }
        catch (Exception ex) { Log("WelcomeSize: " + ex.Message); return "{\"ok\":false}"; }
    }
    // Keeps the card IN FRONT (2026-11-11: it came up hidden behind a maximized browser, the probe showed it NOT topmost for the first seconds, and
    // after a Helper restart for much longer). A request made to another program's window normally WAITS for that window's thread, and Edge's window
    // thread can be busy for a few seconds while it starts: that wait held the old code back when it shared a thread with the icon watcher. So this runs
    // in its own thread and keeps asking for "topmost" until the card is on top.
    static int welcomeFrontGen = 0;
    static void KeepWelcomeFront()
    {
        try
        {
            int myGen = ++welcomeFrontGen;
            bool focused = false, loggedFound = false;
            for (int i = 0; i < 1200 && myGen == welcomeFrontGen; i++)   // about 3 minutes, like the icon watcher
            {
                Thread.Sleep(150);
                IntPtr found = IntPtr.Zero;
                EnumWindows(delegate (IntPtr h, IntPtr l)
                {
                    if (!IsWindowVisible(h)) return true;
                    StringBuilder sb = new StringBuilder(256);
                    GetWindowText(h, sb, 256);
                    if (sb.ToString().StartsWith("Amit initializing", StringComparison.OrdinalIgnoreCase)) { found = h; return false; }
                    return true;
                }, IntPtr.Zero);
                if (found == IntPtr.Zero) continue;
                if (!loggedFound) { loggedFound = true; Log("Welcome front: the card window was found after " + (i * 150) + " ms; topmost = " + ((GetWindowLong(found, -20) & 0x8) != 0)); }
                // The plain request (no asynchronous flag: measured 2026-11-11, with that flag Windows never applied it on this computer). It may WAIT for
                // Edge's window thread while Edge starts, which is why it lives in this thread of its own. Topmost puts the card above every window without
                // taking the keyboard focus from what the person is doing.
                try
                {
                    if ((GetWindowLong(found, -20) & 0x8) == 0)
                    {
                        SetWindowPos(found, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
                        if (!focused && (GetWindowLong(found, -20) & 0x8) != 0) { focused = true; Log("Welcome front: the card is on top after " + (i * 150) + " ms of watching"); }
                    }
                }
                catch { }
            }
        }
        catch { }
    }
    static int welcomeIconGen = 0;
    static void KeepWelcomeIcon()
    {
        try
        {
            int gen = ++welcomeIconGen;   // a newer card takes over: an older watcher stops
            for (int i = 0; i < 900 && gen == welcomeIconGen; i++)   // about 3 minutes (a failure screen stays open): Edge puts its own icon back while the page loads
            {
                System.Threading.Thread.Sleep(200);
                IntPtr found = IntPtr.Zero;
                EnumWindows(delegate (IntPtr h, IntPtr l)
                {
                    if (!IsWindowVisible(h)) return true;
                    StringBuilder sb = new StringBuilder(256);
                    GetWindowText(h, sb, 256);
                    if (sb.ToString().StartsWith("Amit initializing", StringComparison.OrdinalIgnoreCase)) { found = h; return false; }
                    return true;
                }, IntPtr.Zero);
                if (found != IntPtr.Zero)
                {
                    // a window opened by a background program lands BEHIND the person's windows (Windows does not let it take the front): put it on top once, without taking the keyboard focus
                    KeepIcon(found, iconPath, ref iconBigWelcome, ref iconSmallWelcome);
                    // Edge also puts its globe back in the title bar (the SMALL icon) while the big one is still ours: check that one too
                    if (iconSmallWelcome != IntPtr.Zero && SendMessage(found, 0x7F, (IntPtr)0, IntPtr.Zero) != iconSmallWelcome) SetWindowIconFromFile(found, iconPath, ref iconBigWelcome, ref iconSmallWelcome);
                }
            }
        }
        catch { }
    }
    // AMIT-MENU: sensor-welcome
    public static string OpenSensorWelcomeWindow()
    {
        try
        {
            if (welcomeOpenedAt != 0 && Environment.TickCount - welcomeOpenedAt < 15000) { Log("Welcome card is still opening: no second one started"); return "{\"ok\":true,\"already\":true}"; }
            string exe = FindBrowser();
            if (exe == null) { Log("Welcome card: no Edge or Chrome was found"); return "{\"ok\":false}"; }
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = 360, ht = Math.Min(260, wa.Height - 40);   // a starting size only: the page then asks for exactly the size of what it shows (WelcomeSize)
            int x = wa.Right - w - 14, y = wa.Bottom - ht - 14;
            string prof = Path.Combine(Path.GetDirectoryName(settingsPath), "welcome_profile");
            Directory.CreateDirectory(prof);
            string args = "--user-data-dir=\"" + prof + "\" --no-first-run --no-default-browser-check --disable-sync --disable-extensions --disable-default-apps --disable-breakpad --no-pings"
                + " --app=http://localhost:" + bridgePort + "/sensors-welcome --window-size=" + w + "," + ht + " --window-position=" + x + "," + y;
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            welcomeOpenedAt = Environment.TickCount;
            Process.Start(psi);
            Log("Welcome card opened");
            // the card gets the Amit icon in the taskbar like Amit's other windows (Edge would draw a generic page icon)
            System.Threading.Thread iconThread = new System.Threading.Thread(delegate () { KeepWelcomeIcon(); });
            iconThread.IsBackground = true;
            iconThread.Start();
            System.Threading.Thread frontThread = new System.Threading.Thread(delegate () { KeepWelcomeFront(); });
            frontThread.IsBackground = true;
            frontThread.Start();
            return "{\"ok\":true}";
        }
        catch (Exception ex) { Log("OpenSensorWelcomeWindow: " + ex.Message); return "{\"ok\":false}"; }
    }

    // AMIT-MENU: dictate-window
    public static string OpenDictateWindow(int px, int py)
    {
        try
        {
            IntPtr already = FindDictateWindowNow();
            if (already != IntPtr.Zero)
            {
                dictateWnd = already;
                if (IsIconic(already)) ShowWindow(already, 9);
                SetWindowPos(already, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);   // topmost, no move, no resize, show
                FocusWindow(already);
                if (!dictateAuto) StartAutoPlaceWatch();   // v1.77: any open Dictate window moves its words into the next text box
                Log("Dictate window was already open: brought to the front");
                return "{\"ok\":true,\"already\":true}";
            }
            if (dictateOpenedAt != 0 && Environment.TickCount - dictateOpenedAt < 12000) { Log("Dictate window is still opening: no second one started"); return "{\"ok\":true,\"already\":true}"; }
            string exe = FindBrowser();
            if (exe == null) { ShowOverlay("Amit Dictate\nNo Edge or Chrome was found on this computer."); HideOverlayLater(4000); return "{\"ok\":false}"; }
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            try { wa = Screen.FromPoint(new Point(px, py)).WorkingArea; } catch { }
            int w = 580, ht = Math.Min(780, wa.Height - 40);
            int x = wa.Right - w - 12, y = wa.Top + 12;
            string prof = Path.Combine(Path.GetDirectoryName(settingsPath), "dictate_profile");
            Directory.CreateDirectory(prof);
            // the window's own profile starts with the microphone already allowed for this one page (a switch that allows it would make the browser show an "unsupported command-line flag" warning on every open)
            try
            {
                string pf = Path.Combine(prof, "Default", "Preferences");
                if (!File.Exists(pf))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(pf));
                    File.WriteAllText(pf, "{\"profile\":{\"content_settings\":{\"exceptions\":{\"media_stream_mic\":{\"http://localhost:" + bridgePort + ",*\":{\"setting\":1}}}}}}", new UTF8Encoding(false));
                }
            }
            catch (Exception ex) { Log("Dictate profile seed: " + ex.Message); }
            string args = "--user-data-dir=\"" + prof + "\" --no-first-run --no-default-browser-check --disable-sync"
                + " --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows"
                + " --disable-features=Translate,CalculateNativeWinOcclusion --disable-extensions --disable-default-apps --disable-breakpad --no-pings"
                + " --app=http://localhost:" + bridgePort + "/dictate --window-size=" + w + "," + ht + " --window-position=" + x + "," + y;
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            dictateOpenedAt = Environment.TickCount;
            Process.Start(psi);
            Log("Opened the Dictate window");
            ThreadPool.QueueUserWorkItem(delegate { PlaceDictateWindow(x, y, w, ht); });
            StartAutoPlaceWatch();   // v1.77: any open Dictate window moves its words into the next text box
            return "{\"ok\":true}";
        }
        catch (Exception ex) { Log("OpenDictateWindow: " + ex.Message); return "{\"ok\":false}"; }
    }

    // once the window exists: put it in the top right corner and keep it in front of other windows (the person works in the program behind it)
    static void PlaceDictateWindow(int x, int y, int w, int ht)
    {
        try
        {
            IntPtr found = IntPtr.Zero;
            for (int i = 0; i < 60 && found == IntPtr.Zero; i++) { Thread.Sleep(200); found = FindDictateWindowNow(); }   // up to about 12 seconds
            if (found == IntPtr.Zero) { Log("Dictate window: not found to place"); return; }
            dictateWnd = found;
            PlaceWindow(found, x, y, w, ht);
            SetWindowPos(found, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // HWND_TOPMOST, no move, no resize, no activation
        }
        catch (Exception ex) { Log("PlaceDictateWindow: " + ex.Message); }
    }

    // "Dictate" from the ring, the voice command or a bar button (x, y = where the pointer was). Where the person is decides what happens:
    //   in a text box  -> the original dictation: the words are typed there as they speak, and one plain press of the trigger button stops it;
    //   not in a text box -> the Dictate window opens (top right), and nothing is typed until they press Place.
    // Over the Dictate window itself it is never "a text box": the window is simply brought to the front.
    static void StartDictationFromMenu(int x, int y)
    {
        lastUse = DateTime.UtcNow;
        ThreadPool.QueueUserWorkItem(delegate
        {
            bool inBox = false;
            try
            {
                IntPtr f = FindDictateWindowNow(); if (f != IntPtr.Zero) dictateWnd = f;
                if (!OverDictateWindow(x, y))
                {
                    inBox = IsEditableAt(x, y);
                    if (!inBox) { string w; inBox = FocusedTextState(out w) == 1; }
                    if (!inBox)
                    {
                        // 2.82: the pointer is a little off the box (seen 2026-12-04: 13 pixels above a chat box): use the box that is close, click into it
                        Thread.Sleep(200);   // the ring that chose "dictate" may still be fading over the spot
                        int nx, ny;
                        if (FindEditableNear(x, y, out nx, out ny))
                        {
                            Log("Dictate: a text box is close to the pointer (" + (int)Math.Sqrt((nx - x) * (nx - x) + (ny - y) * (ny - y)) + " pixels away at " + nx + "," + ny + "), typing there");
                            ClickIntoBox(nx, ny);
                            x = nx; y = ny; inBox = true;
                        }
                    }
                }
            }
            catch { }
            if (!inBox && questionMic) { Log("Dictate: the question window is already listening, so the Dictate window is not opened"); return; }   // 2.49
            Log("Dictate: " + (inBox ? "in a text box, typing there" : "not in a text box, opening the Dictate window"));
            if (inBox && dictateAuto && FindDictateWindowNow() != IntPtr.Zero)
            {
                // v1.77: a Dictate window that opened by itself is still open: its words go into this box first
                RequestAutoPlace();
                if (!autoPlacedOk) StartDictationInBox(x, y);
                return;
            }
            if (inBox) StartDictationInBox(x, y); else OpenDictateWindow(x, y);
        });
    }

    // the original dictation, started already latched (the button is not being held any more), so it keeps listening until one plain press of
    // the trigger button, 120 seconds of silence, or the time limit
    static void StartDictationInBox(int x, int y)
    {
        long t;
        lock (sync)
        {
            if (state != ST_IDLE) return;
            state = ST_LISTEN; t = ++token;
            voiceMode = false;
            micOnlyMode = true; micAnchorX = x; micAnchorY = y;
            latched = true; placing = false; lastSpeech = DateTime.UtcNow;
            if (silenceTimer != null) { silenceTimer.Dispose(); silenceTimer = null; }
            lock (holdLock) { holdBuf.Length = 0; }
            startSent = false; typedAny = false; audioStarted = false; segTyped = 0; lastInterim = ""; endedEvt.Reset();
            correctionOk = false; curTyped = ""; phraseStarted = false; typingAborted = false; fgAtStart = IntPtr.Zero; lastTargetName = ""; modeReady.Reset(); typeModeDecided = false; typeMode = 0; targetChecked = false; abortMsg = "";
            if (capTimer != null) capTimer.Dispose();
            capTimer = new System.Threading.Timer(delegate { CapReached(t); }, null, LatchCapSeconds * 1000, Timeout.Infinite);
            silenceTimer = new System.Threading.Timer(delegate { SilenceCheck(); }, null, 10000, 10000);
        }
        lastUse = DateTime.UtcNow;
        ThreadPool.QueueUserWorkItem(delegate { BeginDictation(x, y, t, false); });
    }

    // The page asks to place a message: wait (up to DictatePlaceSeconds) for the next left click on a text box; answer what happened.
    public static string DictatePlace(string text)
    {
        try
        {
            if (String.IsNullOrEmpty(text) || text.Trim().Length == 0) return "{\"ok\":false,\"reason\":\"empty\"}";
            try { IntPtr f = FindDictateWindowNow(); if (f != IntPtr.Zero) dictateWnd = f; } catch { }
            dText = text; dResult = null; dEvt.Reset(); dStart = DateTime.UtcNow; dPlacing = true;
            while (dResult == null)
            {
                if (dEvt.WaitOne(60)) break;
                if ((GetAsyncKeyState(0x1B) & 0x8000) != 0) { dResult = "{\"ok\":false,\"reason\":\"cancel\"}"; break; }
                if ((DateTime.UtcNow - dStart).TotalSeconds > DictatePlaceSeconds) { dResult = "{\"ok\":false,\"reason\":\"timeout\"}"; break; }
            }
            dPlacing = false;
            return dResult == null ? "{\"ok\":false,\"reason\":\"cancel\"}" : dResult;
        }
        catch (Exception ex) { dPlacing = false; Log("DictatePlace: " + ex.Message); return "{\"ok\":false,\"reason\":\"error\"}"; }
    }

    public static string DictateCancel()
    {
        dResult = "{\"ok\":false,\"reason\":\"cancel\"}";
        dEvt.Set();
        return "{\"ok\":true}";
    }

    static void DictateAfterClick()
    {
        try
        {
            if (!dPlacing) return;
            Thread.Sleep(350);          // let the click land and give the field the focus
            if (!dPlacing) return;
            IntPtr fg = GetForegroundWindow();
            string what;
            int st = FocusedTextState(out what);
            // the Dictate window still having the focus means the click found nothing to put the cursor in; typing now would go into the Dictate window itself
            if (st == 0 || fg == IntPtr.Zero || fg == dictateWnd || IsDictateTitle(WindowTitle(fg)))
            {
                Log("Dictate place: not a text box (" + what + ")");
                dResult = "{\"ok\":false,\"reason\":\"nottext\"}"; dEvt.Set();
                return;
            }
            string text = dText;
            dPlacing = false;
            fgAtStart = IntPtr.Zero; typingAborted = false; typeModeDecided = false; typeMode = 0;
            TypeBlock(text);
            string prog = FriendlyProgram(ProcessNameOf(fg));
            Log("Dictate place: " + text.Length + " characters typed into " + prog + ": " + what);
            dictateAuto = false; autoGen++;   // they placed it by hand: the window must not move the same words a second time into this box
            dResult = "{\"ok\":true,\"into\":\"" + JsonEsc(prog) + "\"}"; dEvt.Set();
        }
        catch (Exception ex) { Log("DictateAfterClick: " + ex.Message); dResult = "{\"ok\":false,\"reason\":\"error\"}"; dEvt.Set(); }
    }

    // ---- Listening for the Dictate window: the original, tested listening page (amit_whisper.html, hidden, started and stopped with Command) does the
    // hearing; while the Dictate window is listening its events (audiostart, interim, final, ended, error) are handed to the window instead of being typed.
    static volatile bool dListen = false;
    static readonly object dwLock = new object();
    static long dwSeq = 0;
    static readonly List<long> dwSeqs = new List<long>();
    static readonly List<string> dwKinds = new List<string>();
    static readonly List<string> dwTexts = new List<string>();
    static readonly ManualResetEvent dEndedEvt = new ManualResetEvent(false);

    static void DictateEnqueue(string kind, string text)
    {
        lock (dwLock)
        {
            dwSeq++;
            dwSeqs.Add(dwSeq); dwKinds.Add(kind); dwTexts.Add(text);
            while (dwSeqs.Count > 300) { dwSeqs.RemoveAt(0); dwKinds.RemoveAt(0); dwTexts.RemoveAt(0); }
            Monitor.PulseAll(dwLock);
        }
    }

    // called first for every event the listening page posts; true = it was the Dictate window's and is handled
    static bool DictateEvent(string kind, string text)
    {
        if (!dListen) return false;
        if (kind != "audiostart" && kind != "interim" && kind != "final" && kind != "ended" && kind != "error") return false;
        lock (sync) { if (state != ST_IDLE) return false; }   // hold-to-talk is using the page: those words are not the Dictate window's
        if ((kind == "interim" || kind == "final") && talkMuteDictation) return true;   // Read is speaking: the microphone hears Amit's own voice
        if ((coderMic || questionMic) && (kind == "interim" || kind == "final"))   // 2.48: the question window never hears Amit reading aloud
        {
            if (talkState == "reading" || talkState == "loading") { coderDeafUntil = DateTime.UtcNow.AddSeconds(2); return true; }
            if (DateTime.UtcNow < coderDeafUntil) return true;
        }
        if (kind == "interim" || kind == "final") lastUse = DateTime.UtcNow;
        if (kind == "ended") dEndedEvt.Set();
        if (kind == "error") Log("Dictate window: the listening page reported " + text);
        DictateEnqueue(kind, text);
        return true;
    }

    static volatile bool dPausing = false;
    public static string DictateListen()
    {
        try
        {
            for (int i = 0; i < 80 && dPausing; i++) Thread.Sleep(50);
            lock (sync) { if (state != ST_IDLE) return "{\"ok\":false,\"reason\":\"busy\"}"; }
            lastUse = DateTime.UtcNow;
            if (!dListen)   // v2.12: a new listening (not a repeat call while already listening): check the internet, then start on a fresh page
            {
                if (!InternetOk())
                {
                    Log("Dictate window: no internet, not starting");
                    ShowOverlay("Internet error\nDictation needs the internet and cannot reach it.\nCheck the connection, then try again.");
                    HideOverlayLater(5000);
                    return "{\"ok\":false,\"reason\":\"nointernet\"}";
                }
                if (freshEachDictation) { Log("Dictate window: starting a fresh listening page"); CloseHost(); }
            }
            dListen = true;
            if (!PageAlive())
            {
                if (!EnsureHost()) { dListen = false; return "{\"ok\":false,\"reason\":\"nobrowser\"}"; }
                int waited = 0;
                while (!PageAlive() && waited < 15000) { Thread.Sleep(100); waited += 100; }
            }
            if (!PageAlive()) { dListen = false; return "{\"ok\":false,\"reason\":\"notready\"}"; }
            Command("start");
            Log("Dictate window: listening started");
            return "{\"ok\":true}";
        }
        catch (Exception ex) { dListen = false; Log("DictateListen: " + ex.Message); return "{\"ok\":false,\"reason\":\"error\"}"; }
    }

    public static string DictatePause()
    {
        try
        {
            if (!dListen) return "{\"ok\":true}";
            dPausing = true;
            dEndedEvt.Reset();
            Command("stop");
            if (!dEndedEvt.WaitOne(3000)) Log("Dictate pause: the listening page did not confirm the end within 3 s");   // the page hands over the last words, then says it ended
            dListen = false;
            if (!SessionActive()) HideOverlay();
            Log("Dictate window: listening paused");
            return "{\"ok\":true}";
        }
        catch (Exception ex) { dListen = false; Log("DictatePause: " + ex.Message); return "{\"ok\":false}"; }
        finally { dPausing = false; }
    }

    // the Dictate window asks "anything new?" and is held here (up to timeoutMs) until there is; since < 0 = just tell me where you are now
    public static string DictateWait(long since, int timeoutMs)
    {
        lock (dwLock)
        {
            if (since < 0 || since > dwSeq) return "{\"seq\":" + dwSeq + ",\"events\":[]}";
            if (dwSeq <= since) Monitor.Wait(dwLock, timeoutMs);
            StringBuilder sb = new StringBuilder("{\"seq\":" + dwSeq + ",\"events\":[");
            bool first = true;
            for (int i = 0; i < dwSeqs.Count; i++)
            {
                if (dwSeqs[i] <= since) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"k\":\"" + JsonEsc(dwKinds[i]) + "\",\"t\":\"" + JsonEsc(dwTexts[i]) + "\"}");
            }
            // 3.30: the list keeps only the newest 300 events; if the caller's last number is older than the oldest kept one, say so (the page shows a note)
            bool gap = dwSeqs.Count > 0 && since + 1 < dwSeqs[0];
            if (gap) Log("Microphone events: the caller missed some (it asked after " + since + ", the oldest kept is " + dwSeqs[0] + ")");
            sb.Append(gap ? "],\"gap\":true}" : "]}");
            return sb.ToString();
        }
    }

    // ---- Amit Coder (2.38): the Coding page's microphone and speaker. The microphone is the Dictate window's listening, kept on until the person
    // turns it off; the words go to the page, never typed. The speaker is Amit Read with the person's saved voice. While anything is being read,
    // the microphone's words are dropped so Amit never hears himself. If the page stops asking for words, the microphone is switched off.
    static volatile bool coderMic = false;
    static bool coderInterrupted = false;
    static DateTime coderSeen = DateTime.MinValue, coderDeafUntil = DateTime.MinValue;
    static System.Threading.Timer coderTimer = null;
    // 2.47: the Coder and the Question popup SHARE one physical listening session (DictateListen/DictateWait) - there is only one
    // microphone, so both used to get every word at once (found 2026-11-29: typed into both boxes together, jerky). micOwner decides
    // who actually SEES the words right now; the other side's cursor still moves (so it doesn't flood with backlog later) but gets
    // nothing delivered. The Question popup always wins while it is open; Coder reclaims automatically once the popup's mic turns off.
    static volatile string micOwner = "";

    public static string CoderMicOn()
    {
        string r = DictateListen();
        if (r.IndexOf("\"ok\":true", StringComparison.Ordinal) < 0) return r;
        coderMic = true; coderInterrupted = false; coderSeen = DateTime.UtcNow;
        if (coderTimer == null) coderTimer = new System.Threading.Timer(delegate
        {
            if (coderMic && (DateTime.UtcNow - coderSeen).TotalSeconds > 30) { Log("Coder microphone: the page stopped asking, switching off"); CoderMicOff(); DictateEnqueue("coderoff", ""); }
        }, null, 5000, 5000);
        return r;
    }

    public static string CoderMicOff()
    {
        coderMic = false;
        if (DateTime.UtcNow < questionPendingUntil) return "{\"ok\":true}";   // 2.53: a question window is opening and takes the microphone
        if (questionMic) return "{\"ok\":true}";   // 2.48: the question window is still using the one microphone
        return DictatePause();
    }

    // hand over the last words now and keep listening (used when the person sends)
    public static string CoderMicCut()
    {
        try
        {
            if (!coderMic || !dListen) return "{\"ok\":false}";
            micCutting = true;
            dEndedEvt.Reset();
            Command("stop");
            bool endedConfirmed = dEndedEvt.WaitOne(3000);
            if (!endedConfirmed) Log("Coder cut: the listening page did not confirm the end of the phrase within 3 s (listening is restarted anyway)");
            if (coderMic) Command("start");
            return "{\"ok\":true}";
        }
        catch (Exception ex) { Log("CoderMicCut: " + ex.Message); return "{\"ok\":false}"; }
        finally { micCutting = false; }
    }

    public static string CoderMicWait(long since, int timeoutMs)
    {
        coderSeen = DateTime.UtcNow;
        if (coderMic)
        {
            lastUse = DateTime.UtcNow;   // a quiet microphone must not have its listening page closed as unused
            bool other; lock (sync) { other = state != ST_IDLE; }
            if (other) coderInterrupted = true;                       // hold-to-talk is using the listening page for now
            else if (coderInterrupted || !dListen) { coderInterrupted = false; DictateListen(); }
        }
        string words = DictateWait(since, timeoutMs);
        coderSeen = DateTime.UtcNow;
        if (micOwner != "question")
        {
            micOwner = "coder";
            return words;
        }
        // the Question popup owns the microphone right now: keep Coder's own position moving (so it is never flooded with
        // backlog once the popup closes) but hand it nothing, so the words only appear in the popup, not here too.
        System.Text.RegularExpressions.Match mw = System.Text.RegularExpressions.Regex.Match(words, "\"seq\":(\\d+)");
        return "{\"seq\":" + (mw.Success ? mw.Groups[1].Value : since.ToString()) + ",\"events\":[]}";
    }

    public static string CoderSay(string text)
    {
        if (String.IsNullOrEmpty(text) || text.Trim().Length == 0) return "{\"ok\":false}";
        TalkSetState("loading");
        ThreadPool.QueueUserWorkItem(delegate { TalkSay(text); if (talkState == "loading") TalkSetState("idle"); });
        return "{\"ok\":true}";
    }

    public static string CoderSayStop() { TalkCommand("stop", ""); return "{\"ok\":true}"; }

    // ---- Amit Question popup (2.47): the SAME already-permissioned listening the Coder microphone uses (DictateListen/DictateWait), so the
    // question window never asks for its own microphone permission - it just works, the way Dictate already does. Mirrors CoderMicOn/Wait/Off exactly.
    static volatile bool questionMic = false;
    static DateTime questionPendingUntil = DateTime.MinValue;
    static IntPtr questionReturn = IntPtr.Zero;   // 2.49: the window the person was in when a question window opened
    static int questionOpened = 0;
    static bool IsQuestionWindow(IntPtr h)
    {
        StringBuilder sb = new StringBuilder(256); GetWindowText(h, sb, 256);
        return sb.ToString().StartsWith("Amit Question", StringComparison.Ordinal);
    }
    static bool IsListeningWindow(IntPtr h)
    {
        StringBuilder sb = new StringBuilder(256); GetWindowText(h, sb, 256);
        return sb.ToString().StartsWith("Amit Live (", StringComparison.OrdinalIgnoreCase);
    }
    // only when the question window itself is in front as it finishes: if the person has gone somewhere else, they are left there
    static int questionDressGen = 0;
    static IntPtr iconBigQuestion = IntPtr.Zero, iconSmallQuestion = IntPtr.Zero;
    // The icon travels inside the question page (the updater does not carry .ico files), so the Helper saves its own copy from it.
    // The plain Amit icon is used if that cannot be done.
    static string QuestionIcon()
    {
        try
        {
            string dir = Path.GetDirectoryName(iconPath), ico = Path.Combine(dir, "amit_icon_question.ico"), page = Path.Combine(dir, "AmitQuestionPopup.html");
            if (File.Exists(page) && (!File.Exists(ico) || File.GetLastWriteTimeUtc(ico) < File.GetLastWriteTimeUtc(page)))
            {
                string html = File.ReadAllText(page);
                const string mark = "href=\"data:image/x-icon;base64,";
                int from = html.IndexOf(mark, StringComparison.Ordinal);
                if (from >= 0)
                {
                    from += mark.Length;
                    int to = html.IndexOf('"', from);
                    if (to > from) File.WriteAllBytes(ico, Convert.FromBase64String(html.Substring(from, to - from)));
                }
            }
            return File.Exists(ico) ? ico : iconPath;
        }
        catch (Exception ex) { Log("QuestionIcon: " + ex.Message); return iconPath; }
    }
    static void DressQuestionWindow(int gen)
    {
        try
        {
            IntPtr raised = IntPtr.Zero; int missing = 0;
            DateTime started = DateTime.UtcNow, readyAt = DateTime.MinValue; bool focusSaid = false;
            while (gen == questionDressGen && missing < 75)   // stops about 15 seconds after the window has gone
            {
                Thread.Sleep(200);
                IntPtr found = IntPtr.Zero;
                EnumWindows(delegate (IntPtr h, IntPtr l)
                {
                    if (!IsWindowVisible(h) || !IsQuestionWindow(h)) return true;
                    found = h; return false;
                }, IntPtr.Zero);
                if (found == IntPtr.Zero) { missing++; continue; }
                missing = 0;
                if (found != raised) { raised = found; SetWindowPos(found, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0040); }
                if (questionMic && readyAt == DateTime.MinValue) readyAt = DateTime.UtcNow;
                bool starting = readyAt == DateTime.MinValue ? (DateTime.UtcNow - started).TotalSeconds < 8 : (DateTime.UtcNow - readyAt).TotalSeconds < 2.5;
                if (starting) { if (GetForegroundWindow() != found) FocusWindow(found); }
                else if (!focusSaid) { focusSaid = true; Log("Question window: keyboard focus after starting: " + (GetForegroundWindow() == found ? "yes" : "NO")); }
                KeepIcon(found, QuestionIcon(), ref iconBigQuestion, ref iconSmallQuestion);
                if (iconSmallQuestion != IntPtr.Zero && SendMessage(found, 0x7F, (IntPtr)0, IntPtr.Zero) != iconSmallQuestion) SetWindowIconFromFile(found, QuestionIcon(), ref iconBigQuestion, ref iconSmallQuestion);
            }
        }
        catch (Exception ex) { Log("DressQuestionWindow: " + ex.Message); }
    }
    static void ReturnFromQuestion()
    {
        IntPtr back = questionReturn; int mine = questionOpened;
        if (back == IntPtr.Zero || !IsQuestionWindow(GetForegroundWindow())) return;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                Thread.Sleep(750);   // the window closes itself after 400 ms
                if (mine == questionOpened && IsWindow(back) && !IsIconic(back)) { SetForegroundWindow(back); Log("Question window closed: back to the window you were in"); }
            }
            catch (Exception ex) { Log("ReturnFromQuestion: " + ex.Message); }
        });
    }
    static DateTime questionSeen = DateTime.MinValue;
    static System.Threading.Timer questionTimer = null;
    static volatile bool micCutting = false;
    static string questionHeard = "";
    // what happens in a question window goes into the log, so a window that "stops hearing" can be traced
    public static string QuestionNote(string json)
    {
        System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(json ?? "", "\"t\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        if (!m.Success) return "{\"ok\":false}";
        string t = m.Groups[1].Value.Replace("\\\"", "\"").Replace("\r", " ").Replace("\n", " ");
        Log("Question window: " + (t.Length > 200 ? t.Substring(0, 200) : t));
        return "{\"ok\":true}";
    }
    static void LogHeard(string words)
    {
        try
        {
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(words, "\\{\"k\":\"(interim|final|ended|error|audiostart)\",\"t\":\"((?:[^\"\\\\]|\\\\.)*)\"\\}"))
            {
                string kind = m.Groups[1].Value, text = m.Groups[2].Value;
                if (kind == "interim") { if (text.Length == 0 || text == questionHeard) continue; questionHeard = text; Log("Question window is given (still hearing): " + (text.Length > 120 ? text.Substring(0, 120) : text)); }
                else if (kind == "final") { questionHeard = ""; if (text.Length > 0) Log("Question window is given (finished): " + (text.Length > 120 ? text.Substring(0, 120) : text)); }
                else Log("Question window is given: " + kind + " " + text);
            }
        }
        catch (Exception ex) { Log("LogHeard: " + ex.Message); }
    }
    public static string QuestionMicOn()
    {
        for (int i = 0; i < 80 && micCutting; i++) Thread.Sleep(50);   // 2.52: let the last window's cut finish before looking
        bool free; lock (sync) { free = state == ST_IDLE; }
        if (free && dListen && PageAlive() && !coderInterrupted)
        {
            lastUse = DateTime.UtcNow;
            Log("Question window: already listening, speech recognition is left running");
        }
        else
        {
            string r = DictateListen();
            if (r.IndexOf("\"ok\":true", StringComparison.Ordinal) < 0) { Log("Question window: the microphone could not start: " + r); return r; }
        }
        questionHeard = "";
        questionPendingUntil = DateTime.MinValue;
        questionMic = true; questionSeen = DateTime.UtcNow;
        micOwner = "question";   // the popup always takes the microphone while it is open; Coder reclaims by itself once this turns off
        if (questionTimer == null) questionTimer = new System.Threading.Timer(delegate
        {
            if (questionMic && (DateTime.UtcNow - questionSeen).TotalSeconds > 30) { Log("Question microphone: the page stopped asking, switching off"); QuestionMicOff(); }
        }, null, 5000, 5000);
        return "{\"ok\":true}";
    }
    public static string QuestionMicOff()
    {
        ReturnFromQuestion();
        if (!questionMic) return "{\"ok\":true}";   // 2.48: the window says "off" twice as it closes
        questionMic = false;
        if (micOwner == "question") micOwner = "";
        if (coderMic)
        {
            coderDeafUntil = DateTime.UtcNow.AddMilliseconds(1500);   // the tail of the spoken answer must not land in the Coder's box
            ThreadPool.QueueUserWorkItem(delegate { CoderMicCut(); });   // 2.50: finish the phrase now, while it is ignored, so it cannot answer the next question
            return "{\"ok\":true}";                                    // the Coder microphone stays on
        }
        return DictatePause();
    }
    public static string QuestionMicWait(long since, int timeoutMs)
    {
        questionSeen = DateTime.UtcNow;
        if (questionMic)
        {
            lastUse = DateTime.UtcNow;
            bool other; lock (sync) { other = state != ST_IDLE; }
            if (!other && !dListen) DictateListen();
            micOwner = "question";
        }
        string words = DictateWait(since, timeoutMs);
        questionSeen = DateTime.UtcNow;
        if (since >= 0) LogHeard(words);
        return words;
    }

    public static string CoderSayState() { return "{\"speaking\":" + ((talkState == "reading" || talkState == "loading") ? "true" : "false") + "}"; }

    // the message, line by line; a new line is Shift+Enter so a chat box makes a new line instead of sending
    static void TypeBlock(string s)
    {
        string[] lines = s.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) PressShiftEnter();
            if (lines[i].Length > 0) TypeText(lines[i]);
        }
    }

    static void PressShiftEnter()
    {
        if (TestSink != null) { TestSink("\n"); return; }
        INPUT[] a = new INPUT[4];
        a[0].type = 1; a[0].u.ki.wVk = 0x10; a[0].u.ki.dwExtraInfo = MARK;
        a[1].type = 1; a[1].u.ki.wVk = 0x0D; a[1].u.ki.dwExtraInfo = MARK;
        a[2].type = 1; a[2].u.ki.wVk = 0x0D; a[2].u.ki.dwFlags = 0x0002; a[2].u.ki.dwExtraInfo = MARK;
        a[3].type = 1; a[3].u.ki.wVk = 0x10; a[3].u.ki.dwFlags = 0x0002; a[3].u.ki.dwExtraInfo = MARK;
        SendInput(4, a, Marshal.SizeOf(typeof(INPUT)));
        Thread.Sleep(15);
    }

    // =====================================================================================================
    //  Show Amit (v1.07): the person drags an area of the screen, then a small editor opens with that picture:
    //  a title (it becomes the file name), text written on the picture, Save, Save As and Open folder.
    //  Nothing here uses a Windows program (no Snipping Tool): it is plain drawing code.
    // =====================================================================================================
    static volatile bool showAmitBusy = false;
    // Live Shots lists only the Show Amit windows open right now (Ryan, 2026-10-29); the saved files are reached with Open folder. Set true to list the saved shots again.
    static bool liveShotsShowSaved = false;
    // every Show Amit editor window that is open right now (each runs on its own thread), so any of them can list and switch to the others
    static readonly List<ShowAmitForm> openEditors = new List<ShowAmitForm>();
    static readonly object editorsLock = new object();
    static int editorSeq = 0;
    static event Action EditorsChanged;
    static void RaiseEditorsChanged() { Action a = EditorsChanged; if (a != null) { try { a(); } catch { } } }
    static string showAmitFolderOverride = null;     // tests only

    // where pictures are saved unless the person chooses otherwise: Pictures\Show Amit
    static string ShowAmitFolder()
    {
        if (showAmitFolderOverride != null) return showAmitFolderOverride;
        string pics = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        if (string.IsNullOrEmpty(pics)) pics = Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE") ?? Path.GetTempPath(), "Pictures");
        return Path.Combine(pics, "Show Amit");
    }

    // the title the person typed, made safe to use as a file name (no \ / : * ? " < > |, no dots or spaces at the end);
    // with no title it is "Show Amit" and the date and time
    static string SafeFileBase(string title)
    {
        string t = (title ?? "").Trim();
        StringBuilder sb = new StringBuilder();
        char[] bad = Path.GetInvalidFileNameChars();
        foreach (char c in t) sb.Append((c < ' ' || Array.IndexOf(bad, c) >= 0) ? '_' : c);
        t = sb.ToString().Trim().TrimEnd('.', ' ');
        if (t.Length > 80) t = t.Substring(0, 80).TrimEnd('.', ' ');
        if (t.Length == 0) return "Show Amit " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss");
        string up = t.ToUpperInvariant();
        string[] reserved = new string[] { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
        if (Array.IndexOf(reserved, up) >= 0) t = t + "_";
        return t;
    }

    static string UniqueFilePath(string dir, string baseName, string ext)
    {
        string p = Path.Combine(dir, baseName + ext);
        int n = 2;
        while (File.Exists(p)) { p = Path.Combine(dir, baseName + " (" + n + ")" + ext); n++; }
        return p;
    }

    // opens a ".amitshot" file (a shot saved with its layers) in a new editor window
    static void OpenLayeredShot(string file) { OpenLayeredShot(file, ""); }
    static void OpenLayeredShot(string file, string origin)
    {
        Thread t = new Thread(delegate ()
        {
            try
            {
                Bitmap b; List<ShotLayer> ls; string creator; DateTime at;
                if (!ShowAmitForm.ReadShotFile(file, out b, out ls, out creator, out at)) { Log("Show Amit: not a shot file: " + file); return; }
                string png = Path.ChangeExtension(file, ".png");
                if (!File.Exists(png)) { string jpg = Path.ChangeExtension(file, ".jpg"); if (File.Exists(jpg)) png = jpg; }
                Log("Show Amit: opened shot with " + ls.Count + " layer(s): " + file);
                using (ShowAmitForm ef = new ShowAmitForm(b, ls, creator, at, png)) { ef.Origin = origin ?? ""; Application.Run(ef); }
            }
            catch (Exception ex) { Log("Show Amit: could not open the shot (" + ex.Message + ")"); }
        });
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    // File Explorer: any picture or shot file opens in a NEW editor window. A picture Show Amit saved has a ".amitshot" beside it with its
    // layers; that is opened instead when it is there, so the layers come back.
    static void OpenAnyFile(string path) { OpenAnyFile(path, ""); }
    static void OpenAnyFile(string path, string origin) { OpenAnyFile(path, origin, false); }
    static void OpenAnyFile(string path, string origin, bool readReceipts)
    {
        try
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".amitshot") { OpenLayeredShot(path, origin); return; }
            string sib = Path.ChangeExtension(path, ".amitshot");
            if (File.Exists(sib)) { OpenLayeredShot(sib, origin); return; }
        }
        catch { }
        Thread t = new Thread(delegate ()
        {
            try
            {
                Bitmap b;
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image src = Image.FromStream(fs)) { b = new Bitmap(src); }
                Log("Show Amit: opened a picture from a file: " + path);
                using (ShowAmitForm ef = new ShowAmitForm(b)) { ef.Origin = origin ?? ""; ef.AutoReceipts = readReceipts; ef.SetTitleFromFile(path); Application.Run(ef); }
            }
            catch (Exception ex) { Log("Show Amit: could not open the picture (" + ex.Message + ")"); }
        });
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    // takes the screen, lets the person drag an area on any screen, and returns that area (null if cancelled); runs on its own STA thread
    static Bitmap PickAreaBitmap()
    {
        Thread.Sleep(220);   // whatever was in front is hidden before this runs; this gives Windows time to take it off the screen
        Rectangle vs = SystemInformation.VirtualScreen;
        Bitmap shot = new Bitmap(vs.Width, vs.Height, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(shot)) { g.CopyFromScreen(vs.Left, vs.Top, 0, 0, vs.Size, CopyPixelOperation.SourceCopy); }
        // one picker window for each screen (a single window stretched over two screens of different size and scaling
        // did not take the mouse everywhere)
        PickGroup grp = new PickGroup();
        Screen[] scr = Screen.AllScreens;
        Log("Show Amit: " + scr.Length + " screen(s), whole area " + vs.X + "," + vs.Y + " " + vs.Width + "x" + vs.Height);
        foreach (Screen sc in scr)
        {
            grp.Forms.Add(new PickForm(shot, vs, sc.Bounds, grp));
            Log("Show Amit: picker for " + sc.DeviceName + " at " + sc.Bounds.X + "," + sc.Bounds.Y + " " + sc.Bounds.Width + "x" + sc.Bounds.Height);
        }
        foreach (PickForm pf in grp.Forms) pf.Show();
        Application.Run(grp.Context);
        Bitmap crop = grp.Result;
        foreach (PickForm pf in grp.Forms) { try { pf.Dispose(); } catch { } }
        shot.Dispose();
        return crop;
    }

    // v1.45 Capture from inside an editor: a small bar waits while the person arranges the screen (the editor is minimized), then
    // "Capture now" takes the screen and lets them drag an area. Returns null if cancelled.
    static Bitmap WaitThenPickBitmap()
    {
        bool go = false;
        using (Form f = new Form())
        {
            f.FormBorderStyle = FormBorderStyle.None; f.StartPosition = FormStartPosition.Manual; f.ShowInTaskbar = false; f.TopMost = true; f.KeyPreview = true;
            f.BackColor = Color.FromArgb(18, 20, 26);
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            f.Size = new Size(640, 60);
            f.Location = new Point(wa.X + (wa.Width - f.Width) / 2, wa.Y + 12);
            f.Paint += delegate (object s, PaintEventArgs pe) { using (Pen p = new Pen(Color.FromArgb(212, 175, 55), 2f)) pe.Graphics.DrawRectangle(p, 1, 1, f.Width - 3, f.Height - 3); };
            Label lb = new Label(); lb.Text = "Show the screen you want, then press Capture now."; lb.ForeColor = Color.FromArgb(212, 175, 55);
            lb.Font = new Font("Segoe UI", 10f, FontStyle.Bold); lb.Location = new Point(14, 0); lb.Size = new Size(330, 60); lb.TextAlign = ContentAlignment.MiddleLeft;
            Button bGo = new Button(); bGo.Text = "Capture now"; bGo.Location = new Point(350, 14); bGo.Size = new Size(160, 32);
            bGo.FlatStyle = FlatStyle.Flat; bGo.FlatAppearance.BorderColor = Color.FromArgb(212, 175, 55); bGo.BackColor = Color.FromArgb(212, 175, 55); bGo.ForeColor = Color.FromArgb(18, 20, 26);
            bGo.Font = new Font("Segoe UI", 10f, FontStyle.Bold); bGo.Cursor = Cursors.Hand;
            Button bNo = new Button(); bNo.Text = "Cancel"; bNo.Location = new Point(520, 14); bNo.Size = new Size(104, 32);
            bNo.FlatStyle = FlatStyle.Flat; bNo.FlatAppearance.BorderColor = Color.FromArgb(212, 175, 55); bNo.BackColor = Color.FromArgb(40, 43, 52); bNo.ForeColor = Color.White;
            bNo.Font = new Font("Segoe UI", 10f, FontStyle.Bold); bNo.Cursor = Cursors.Hand;
            bGo.Click += delegate { go = true; f.Close(); };
            bNo.Click += delegate { f.Close(); };
            f.KeyDown += delegate (object s, KeyEventArgs k) { if (k.KeyCode == Keys.Escape) f.Close(); else if (k.KeyCode == Keys.Enter) { go = true; f.Close(); } };
            f.Controls.Add(lb); f.Controls.Add(bGo); f.Controls.Add(bNo);
            f.Shown += delegate { f.Activate(); };
            Application.Run(f);
        }
        if (!go) return null;
        return PickAreaBitmap();
    }

    // AMIT-MENU: show-amit
    // a click on Show Amit in the ring: take the screen, let the person drag an area, then open the editor
    // 2.11: the picture button of a page opens Show Amit EMPTY (nothing is captured until the person presses Capture, or chooses a file with Open...).
    // origin = the page's tag; it follows the shot so the picture goes back to that page's chat.
    static void OpenShowAmitEmpty(string origin) { OpenShowAmitEmpty(origin, false); }

    static void OpenShowAmitEmpty(string origin, bool keepReturn)
    {
        // 3.05: a tag ending in |scan or |photo (AmitBooks Scan bill / Photo bill) brings the page in and reads the receipts with no further press
        string step = ""; int bar = (origin ?? "").LastIndexOf('|');
        if (bar > 0) { step = origin.Substring(bar + 1); origin = origin.Substring(0, bar); if (step != "scan" && step != "photo") step = ""; }
        Thread t = new Thread(delegate ()
        {
            try
            {
                Bitmap b = new Bitmap(1100, 560, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.FromArgb(24, 26, 34));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (Font f1 = new Font("Segoe UI Semibold", 26f)) using (Font f2 = new Font("Segoe UI", 15f))
                    using (Brush gold = new SolidBrush(Color.FromArgb(212, 175, 55))) using (Brush dim = new SolidBrush(Color.FromArgb(190, 194, 206)))
                    {
                        StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                        g.DrawString("Show Amit", f1, gold, new RectangleF(0, 150, 1100, 60), sf);
                        g.DrawString("Press Screenshot to take the screen,\nor Open file to choose a picture.\nMobile and Scanner bring one in too.\nThen mark it up and press Ask Amit.", f2, dim, new RectangleF(0, 230, 1100, 130), sf);
                    }
                }
                Log("Show Amit: opened empty from a button" + ((origin ?? "").Length > 0 ? " (for " + origin + ")" : ""));
                // 2.91: remember the window the person pressed the page's icon in (the browser), so a send can bring exactly that window back
                if (!keepReturn && (origin ?? "").Length > 0) showAmitReturnHwnd = GetForegroundWindow();
                using (ShowAmitForm ef = new ShowAmitForm(b)) { ef.Origin = origin ?? ""; ef.BlankStart = true; ef.AutoStep = step; Application.Run(ef); }
            }
            catch (Exception ex) { Log("Show Amit empty editor: " + ex.Message); }
        });
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    // 3.19: editors now stay open, so they are minimized before the screen is taken (and brought back if nothing is chosen)
    static List<ShowAmitForm> StepEditorsAside()
    {
        List<ShowAmitForm> all, moved = new List<ShowAmitForm>();
        lock (editorsLock) { all = new List<ShowAmitForm>(openEditors); }
        foreach (ShowAmitForm f in all)
        {
            try
            {
                ShowAmitForm ed = f;
                if (!ed.IsHandleCreated || ed.IsDisposed) continue;
                ed.Invoke((MethodInvoker)delegate { if (ed.Visible && ed.WindowState != FormWindowState.Minimized) { ed.WindowState = FormWindowState.Minimized; moved.Add(ed); } });
            }
            catch (Exception ex) { Log("Show Amit: could not move an open editor aside (" + ex.Message + ")"); }
        }
        if (moved.Count > 0) Thread.Sleep(350);      // the minimize animation must be gone before the screen is taken
        return moved;
    }

    static void BringEditorsBack(List<ShowAmitForm> moved)
    {
        foreach (ShowAmitForm f in moved)
        {
            try { ShowAmitForm ed = f; ed.BeginInvoke((MethodInvoker)delegate { ed.WindowState = FormWindowState.Normal; }); }
            catch { }
        }
    }

    static void StartShowAmit() { StartShowAmit(""); }
    static void StartShowAmit(string origin)
    {
        if (showAmitBusy) return;
        showAmitBusy = true;
        Thread t = new Thread(delegate ()
        {
            Bitmap crop = null;
            List<ShowAmitForm> aside = new List<ShowAmitForm>();
            try { aside = StepEditorsAside(); crop = PickAreaBitmap(); }
            catch (Exception ex) { Log("Show Amit: could not take the screen (" + ex.Message + ")"); }
            finally { showAmitBusy = false; }
            if (crop == null) { BringEditorsBack(aside); Log("Show Amit: nothing chosen"); return; }
            try
            {
                Log("Show Amit: area " + crop.Width + "x" + crop.Height + ", opening the editor");
                using (ShowAmitForm ef = new ShowAmitForm(crop)) { ef.Origin = origin ?? ""; ef.QuickMode = true; Application.Run(ef); }
            }
            catch (Exception ex) { Log("Show Amit editor: " + ex.Message); }
        });
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    // the pickers of all screens belong to one group: the first one to finish (an area dragged, Esc, right-click, time up) closes the rest
    class PickGroup
    {
        public List<PickForm> Forms = new List<PickForm>();
        public ApplicationContext Context = new ApplicationContext();
        public Bitmap Result;
        bool done;
        public void Finish(Bitmap r, string why)
        {
            if (done) { if (r != null) r.Dispose(); return; }
            done = true;
            Result = r;
            Log("Show Amit: picker closed (" + why + ")");
            foreach (PickForm f in Forms) { try { f.Close(); } catch { } }
            Context.ExitThread();
        }
    }

    // covers one screen, showing the picture of it taken a moment ago, dimmed; the dragged area is shown bright
    class PickForm : Form
    {
        readonly Bitmap shot;
        readonly Rectangle vs, area;
        readonly int ox, oy;          // where this screen's part starts inside the picture of all screens
        readonly PickGroup group;
        Point a, b;
        bool drag;
        System.Windows.Forms.Timer limit;

        public PickForm(Bitmap s, Rectangle v, Rectangle ar, PickGroup grp)
        {
            shot = s; vs = v; area = ar; group = grp;
            ox = ar.X - v.X; oy = ar.Y - v.Y;
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false;
            Bounds = ar; TopMost = true; Cursor = Cursors.Cross; DoubleBuffered = true; KeyPreview = true; Text = "Show Amit";
            limit = new System.Windows.Forms.Timer();
            limit.Interval = 120000;   // safety: never leave windows over the screens
            limit.Tick += delegate { limit.Stop(); group.Finish(null, "time up"); };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            limit.Start();
            Log("Show Amit: picker shown, window " + Bounds.X + "," + Bounds.Y + " " + Bounds.Width + "x" + Bounds.Height);
            if (area.Contains(Control.MousePosition))
            {
                // 2.66: a full-screen Edge window on one computer kept the picker out of sight until it was minimized (Ryan, 2026-12-01).
                // The picker now forces itself to the very top, keeps trying for about 2 seconds, and the Helper record says what was in front and whether it worked.
                string before = DescribeWindow(GetForegroundWindow());
                bool got = LiftToFront(Handle);
                Log("Show Amit: picker lift: in front before = " + before + "; picker took the front = " + got);
                if (!got)
                {
                    liftTicks = 0;
                    lift = new System.Windows.Forms.Timer(); lift.Interval = 120;
                    lift.Tick += delegate
                    {
                        liftTicks++;
                        if (IsDisposed) { lift.Stop(); return; }
                        bool mine = GetForegroundWindow() == Handle;
                        if (!mine && liftTicks < 6) mine = LiftToFront(Handle);
                        if (mine || liftTicks >= 6)
                        {
                            lift.Stop();
                            Log("Show Amit: picker lift, try " + liftTicks + ": picker in front = " + mine + "; in front now = " + DescribeWindow(GetForegroundWindow()));
                        }
                    };
                    lift.Start();
                }
            }
        }
        System.Windows.Forms.Timer lift; int liftTicks;

        Rectangle Sel()
        {
            Rectangle r = new Rectangle(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
            r.Intersect(new Rectangle(0, 0, area.Width, area.Height));
            return r;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.DrawImage(shot, new Rectangle(0, 0, area.Width, area.Height), new Rectangle(ox, oy, area.Width, area.Height), GraphicsUnit.Pixel);
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillRectangle(dim, new Rectangle(0, 0, area.Width, area.Height));
            string label;
            Rectangle lr;
            if (drag)
            {
                Rectangle r = Sel();
                if (r.Width < 1 || r.Height < 1) return;
                g.DrawImage(shot, r, new Rectangle(r.X + ox, r.Y + oy, r.Width, r.Height), GraphicsUnit.Pixel);
                using (Pen p = new Pen(Color.FromArgb(212, 175, 55), 2f)) g.DrawRectangle(p, r);
                label = r.Width + " x " + r.Height;
                lr = new Rectangle(r.X, r.Y > 30 ? r.Y - 28 : r.Bottom + 4, 110, 24);
            }
            else
            {
                label = "Drag the area to show Amit.   Esc or right-click: cancel";
                lr = new Rectangle((area.Width - 470) / 2, 24, 470, 30);
            }
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(230, 18, 20, 26))) g.FillRectangle(bg, lr);
            using (Font f = new Font("Segoe UI", 10f, FontStyle.Bold))
            using (SolidBrush fg = new SolidBrush(Color.FromArgb(212, 175, 55)))
            {
                StringFormat sf = new StringFormat(); sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                g.DrawString(label, f, fg, lr, sf);
                sf.Dispose();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { group.Finish(null, "right-click"); return; }
            if (e.Button != MouseButtons.Left) return;
            Log("Show Amit: drag started at " + e.X + "," + e.Y + " on the screen at " + area.X + "," + area.Y);
            a = e.Location; b = e.Location; drag = true;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!drag) return;
            Rectangle old = Sel();
            b = e.Location;
            Rectangle now = Sel();
            Rectangle u = Rectangle.Union(old, now);
            u.Inflate(60, 60);
            Invalidate(u);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!drag || e.Button != MouseButtons.Left) return;
            drag = false;
            b = e.Location;
            Rectangle r = Sel();
            if (r.Width >= 6 && r.Height >= 6)
            {
                group.Finish(shot.Clone(new Rectangle(r.X + ox, r.Y + oy, r.Width, r.Height), shot.PixelFormat), "area chosen");
            }
            else Invalidate();   // a plain click, not a drag: keep waiting
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) group.Finish(null, "Esc");
            base.OnKeyDown(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { limit.Stop(); limit.Dispose(); } catch { }
            base.OnFormClosed(e);
        }
    }

    // The picture area of the editor: the mouse wheel zooms in or out around the pointer, and holding the left button and dragging
    // moves the picture (left, right, up, down). A plain click (no drag) is passed on as a click, so the Text tool still works.
    class ZoomCanvas : Control
    {
        public Bitmap Img;
        public float Zoom = 1f;
        float offX = 0f, offY = 0f;
        bool pressed, panning;
        Point down, last;
        public Cursor BaseCursor = Cursors.Default;
        public event Action<Point> ClickedAt;
        public event Action ViewChanging;     // just before the view moves or zooms (the editor commits any words being typed)
        public event Action ViewChanged;
        // the layers: painted in the picture's own pixel space (so marks stay sharp when zoomed), set by the editor window
        public Action<Graphics> LayerPainter;
        // the active tool: "move" (the left button drags the picture), "text" and "image" (a click places something), or a drawing
        // tool ("pen", "marker", "line", "arrow", "box", "oval") where the left button draws; Ctrl + drag moves the picture in any tool
        public string Mode = "move";
        bool toolDrag;
        public event Action<PointF> ToolDown;
        public event Action<PointF> ToolMove;
        public event Action<PointF> ToolUp;
        public event Action<Point> DoubleClickedAt;
        public bool Exporting;                    // true while a picture is being made for saving: the selection outline is then left out

        public Point ToScreen(PointF p) { return new Point((int)Math.Round(p.X * Zoom + offX), (int)Math.Round(p.Y * Zoom + offY)); }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && DoubleClickedAt != null) DoubleClickedAt(e.Location);
            base.OnMouseDoubleClick(e);
        }

        public bool IsDrawTool()
        {
            return Mode == "pen" || Mode == "marker" || Mode == "line" || Mode == "arrow" || Mode == "box" || Mode == "oval" || Mode == "select";
        }

        public ZoomCanvas(Bitmap b)
        {
            Img = b;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(44, 46, 54);
        }

        public PointF ToImage(Point p) { return new PointF((p.X - offX) / Zoom, (p.Y - offY) / Zoom); }

        void ClampView()
        {
            float keep = 60f;     // never let the picture be dragged completely out of sight
            float w = Img.Width * Zoom, h = Img.Height * Zoom;
            offX = Math.Max(keep - w, Math.Min(Width - keep, offX));
            offY = Math.Max(keep - h, Math.Min(Height - keep, offY));
        }

        public void ZoomAt(Point p, int wheelDelta)
        {
            float nz = Zoom * (float)Math.Pow(1.2, wheelDelta / 120.0);
            nz = Math.Max(0.1f, Math.Min(16f, nz));
            if (Math.Abs(nz - Zoom) < 0.0001f) return;
            if (ViewChanging != null) ViewChanging();
            // keep the point under the pointer where it is
            offX = p.X - (p.X - offX) * nz / Zoom;
            offY = p.Y - (p.Y - offY) * nz / Zoom;
            Zoom = nz;
            ClampView(); Invalidate();
            if (ViewChanged != null) ViewChanged();
        }

        public void PanBy(int dx, int dy)
        {
            if (ViewChanging != null) ViewChanging();
            offX += dx; offY += dy;
            ClampView(); Invalidate();
            if (ViewChanged != null) ViewChanged();
        }

        public bool Overflows() { return Img.Width > Width || Img.Height > Height; }

        // the whole picture in view, centered; it is only ever made smaller, never blown up
        public void FitView() { FitView(false); }

        // grow = a small picture is also enlarged to fill the view (the full-screen button)
        public void FitView(bool grow)
        {
            if (ViewChanging != null) ViewChanging();
            float z = 1f;
            if (Width > 20 && Height > 20) z = Math.Min(grow ? 8f : 1f, Math.Min((Width - 12f) / Img.Width, (Height - 12f) / Img.Height));
            Zoom = Math.Max(0.05f, z);
            offX = Math.Max(0f, (Width - Img.Width * Zoom) / 2f);
            offY = Math.Max(0f, (Height - Img.Height * Zoom) / 2f);
            Invalidate();
            if (ViewChanged != null) ViewChanged();
        }

        public void ResetView()
        {
            if (ViewChanging != null) ViewChanging();
            Zoom = 1f; offX = 0f; offY = 0f;
            Invalidate();
            if (ViewChanged != null) ViewChanged();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            DrawPicture(g, offX, offY);
            RectangleF dest = new RectangleF(offX, offY, Img.Width * Zoom, Img.Height * Zoom);
            using (Pen p = new Pen(Color.FromArgb(90, 212, 175, 55), 1f)) g.DrawRectangle(p, dest.X - 1, dest.Y - 1, dest.Width + 1, dest.Height + 1);
        }

        // draws the picture at the current zoom with its top-left corner at (x, y)
        void DrawPicture(Graphics g, float x, float y)
        {
            // Smooth enlarging reads far better than blocky pixels (text stays legible); only at extreme zoom, where each screen pixel
            // is a big square anyway, are the exact pixels shown.
            g.InterpolationMode = Zoom >= 8f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            RectangleF dest = new RectangleF(x, y, Img.Width * Zoom, Img.Height * Zoom);
            PointF[] corners = new PointF[] { new PointF(dest.Left, dest.Top), new PointF(dest.Right, dest.Top), new PointF(dest.Left, dest.Bottom) };
            using (ImageAttributes ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);   // no faint edge line around the picture while it is smoothed
                g.DrawImage(Img, corners, new RectangleF(0, 0, Img.Width, Img.Height), GraphicsUnit.Pixel, ia);
            }
            if (LayerPainter != null)
            {
                GraphicsState st = g.Save();
                g.TranslateTransform(x, y);
                g.ScaleTransform(Zoom, Zoom);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                try { LayerPainter(g); } catch { }
                g.Restore(st);
            }
        }

        // the part of the picture that is on screen right now, drawn exactly as it looks (same zoom, same place); null if none of it shows
        public Bitmap RenderView()
        {
            RectangleF dest = new RectangleF(offX, offY, Img.Width * Zoom, Img.Height * Zoom);
            RectangleF vis = RectangleF.Intersect(dest, new RectangleF(0, 0, Width, Height));
            int w = (int)Math.Round(vis.Width), h = (int)Math.Round(vis.Height);
            if (w < 1 || h < 1) return null;
            Bitmap bm = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            Exporting = true;
            try { using (Graphics g = Graphics.FromImage(bm)) { DrawPicture(g, offX - vis.X, offY - vis.Y); } }
            finally { Exporting = false; }
            return bm;
        }

        // With a drawing tool on: a DRAG draws (the mark starts once the pointer has moved a few pixels), a plain CLICK is passed on as a
        // click, which selects the mark under it. Otherwise a drag moves the picture and a click is a click.
        bool toolPending;
        Point toolDownPt;
        // v1.45: with Move on, pressing on the selected image and dragging moves that image (the editor decides whether the press is on it)
        public Func<PointF, bool> ItemDragBegin;
        public Action<PointF> ItemDragMove;
        public Action ItemDragEnd;
        public Func<PointF, Cursor> HoverCursor;
        bool itemDrag;
        // 3.19: a SHORT right-click on the picture (a held right button belongs to the Aurora ring)
        public Action RightClicked;
        bool rightPending; Point rightDownPt; DateTime rightDownAt;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();     // so keys such as Delete and Esc go to the picture, not to a box the cursor was left in
            rightPending = e.Button == MouseButtons.Right && !pressed && !toolPending && !itemDrag;
            if (rightPending) { rightDownPt = e.Location; rightDownAt = DateTime.UtcNow; }
            if (e.Button != MouseButtons.Left) return;
            if (Mode == "move" && ItemDragBegin != null && ItemDragBegin(ToImage(e.Location))) { itemDrag = true; Cursor = Cursors.SizeAll; return; }
            if (IsDrawTool() && (Control.ModifierKeys & Keys.Control) == 0)
            {
                toolPending = true; toolDrag = false; toolDownPt = e.Location;
                return;
            }
            pressed = true; panning = false; down = e.Location; last = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (itemDrag) { if (ItemDragMove != null) ItemDragMove(ToImage(e.Location)); return; }
            if (!pressed && !toolPending && HoverCursor != null) { Cursor hc = HoverCursor(ToImage(e.Location)); Cursor = hc ?? BaseCursor; }
            if (toolPending)
            {
                if (!toolDrag)
                {
                    if (Math.Abs(e.X - toolDownPt.X) + Math.Abs(e.Y - toolDownPt.Y) < 5) return;   // still a click
                    toolDrag = true;
                    if (ToolDown != null) ToolDown(ToImage(toolDownPt));
                }
                if (ToolMove != null) ToolMove(ToImage(e.Location));
                return;
            }
            if (!pressed) return;
            if (!panning)
            {
                if (Math.Abs(e.X - down.X) + Math.Abs(e.Y - down.Y) < 5) return;   // still a click
                panning = true; Cursor = Cursors.SizeAll;
            }
            PanBy(e.X - last.X, e.Y - last.Y);
            last = e.Location;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (rightPending && e.Button == MouseButtons.Right)
            {
                rightPending = false;
                bool still = Math.Abs(e.X - rightDownPt.X) + Math.Abs(e.Y - rightDownPt.Y) < 8;
                if (still && (DateTime.UtcNow - rightDownAt).TotalMilliseconds < 600 && RightClicked != null) RightClicked();
                return;
            }
            if (itemDrag && e.Button == MouseButtons.Left) { itemDrag = false; Cursor = BaseCursor; if (ItemDragEnd != null) ItemDragEnd(); return; }
            if (toolPending && e.Button == MouseButtons.Left)
            {
                bool drew = toolDrag;
                toolPending = false; toolDrag = false;
                if (drew) { if (ToolUp != null) ToolUp(ToImage(e.Location)); }
                else if (ClickedAt != null) ClickedAt(e.Location);
                return;
            }
            if (!pressed || e.Button != MouseButtons.Left) return;
            bool wasPan = panning;
            pressed = false; panning = false; Cursor = BaseCursor;
            if (!wasPan && ClickedAt != null) ClickedAt(e.Location);
        }
    }

    // Sends the mouse wheel to the picture whenever the pointer is over it, whichever box has the keyboard (so the wheel works
    // even while the cursor is in the Title box).
    // ---- the new Show Amit look (2026-11-16): soft rounded buttons, the "On this picture" cards, the strip of the other open shots ----
    class PillButton : Button
    {
        public int Radius = 15;
        bool hot, down;
        public PillButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        public static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            float d = Math.Max(1f, rad * 2f);
            d = Math.Min(d, Math.Min(r.Width, r.Height));
            GraphicsPath gp = new GraphicsPath();
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }
        static Color Shift(Color c, int d)
        {
            return Color.FromArgb(c.A, Math.Max(0, Math.Min(255, c.R + d)), Math.Max(0, Math.Min(255, c.G + d)), Math.Max(0, Math.Min(255, c.B + d)));
        }
        protected override void OnPaint(PaintEventArgs pe)
        {
            Graphics g = pe.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.Black);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            Color fill = BackColor;
            if (!Enabled) fill = Shift(fill, -10); else if (down) fill = Shift(fill, -14); else if (hot) fill = Shift(fill, 20);
            bool gold = BackColor.R > 190 && BackColor.G > 150 && BackColor.B < 110;
            using (GraphicsPath gp = RoundRect(r, Math.Min(Radius, Height / 2f)))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
                Color edge = FlatAppearance.BorderColor.IsEmpty ? Color.FromArgb(150, 154, 168) : FlatAppearance.BorderColor;
                Color bc = gold ? fill : Color.FromArgb(hot ? 200 : 70, edge);
                using (Pen p = new Pen(bc, 1f)) g.DrawPath(p, gp);
            }
            Rectangle tr = new Rectangle(0, 0, Width, Height);
            if (Image != null)
            {
                int ix = Padding.Left > 0 ? Padding.Left + 4 : 10;
                g.DrawImage(Image, ix, (Height - Image.Height) / 2);
                tr = new Rectangle(ix + Image.Width, 0, Width - ix - Image.Width - 6, Height);
            }
            Color fc = Enabled ? ForeColor : Color.FromArgb(120, 124, 134);
            TextRenderer.DrawText(g, Text, Font, tr, fc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    // the list "On this picture": one soft card per layer, front first, the original picture last
    class LayerCards : Control
    {
        public List<ShotLayer> Layers = new List<ShotLayer>();
        public ShotLayer Active;
        public event Action<ShotLayer> Picked;
        public event Action<ShotLayer> EyeClicked;
        public event Action<ShotLayer> Opened;     // double-click
        public string BaseName = "Original picture";   // the first picture; a null layer in the events means this card
        public bool BaseSelected, BaseOff, BaseTicked;
        public List<ShotLayer> Ticked = new List<ShotLayer>();   // several picked at once
        int scroll;
        const int CardH = 46, Gap = 6;
        Font fName = new Font("Segoe UI", 10f), fSmall = new Font("Segoe UI", 8f), fGlyph = new Font("Segoe UI Symbol", 11f);
        public LayerCards()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(23, 26, 34);
        }
        int TotalHeight() { return (Layers.Count + 1) * (CardH + Gap); }
        void ClampScroll()
        {
            int max = Math.Max(0, TotalHeight() - Height);
            if (scroll > max) scroll = max;
            if (scroll < 0) scroll = 0;
        }
        public void Rebuild() { ClampScroll(); Invalidate(); }
        Rectangle CardRect(int i) { return new Rectangle(0, i * (CardH + Gap) - scroll, Width - 2, CardH); }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            scroll -= Math.Sign(e.Delta) * 40; ClampScroll(); Invalidate();
            base.OnMouseWheel(e);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            for (int i = 0; i <= Layers.Count; i++)
            {
                Rectangle r = CardRect(i);
                if (!r.Contains(e.Location)) continue;
                ShotLayer L = i == Layers.Count ? null : Layers[Layers.Count - 1 - i];
                if (e.X >= r.Right - 40) { if (EyeClicked != null) EyeClicked(L); }
                else { if (Picked != null) Picked(L); if (e.Clicks > 1 && Opened != null) Opened(L); }
                return;
            }
        }
        static void DrawEye(Graphics g, Rectangle r, bool vis)
        {
            Color c = vis ? Color.FromArgb(230, 232, 240) : Color.FromArgb(110, 114, 126);
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            using (Pen p = new Pen(c, 1.6f))
            {
                g.DrawEllipse(p, cx - 10f, cy - 6f, 20f, 12f);
                if (!vis) g.DrawLine(p, cx - 9f, cy + 8f, cx + 9f, cy - 8f);
            }
            if (vis) using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, cx - 3f, cy - 3f, 6f, 6f);
        }
        protected override void OnPaint(PaintEventArgs pe)
        {
            Graphics g = pe.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            for (int i = 0; i <= Layers.Count; i++)
            {
                Rectangle r = CardRect(i);
                if (r.Bottom < 0 || r.Top > Height) continue;
                bool orig = i == Layers.Count;
                ShotLayer L = orig ? null : Layers[Layers.Count - 1 - i];
                bool sel = (BaseTicked || Ticked.Count > 0) ? (orig ? BaseTicked : Ticked.Contains(L)) : (orig ? BaseSelected : L == Active);
                bool vis = orig ? !BaseOff : L.Visible;
                using (GraphicsPath gp = PillButton.RoundRect(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 13f))
                {
                    using (SolidBrush b = new SolidBrush(sel ? Color.FromArgb(48, 43, 26) : Color.FromArgb(32, 36, 45))) g.FillPath(b, gp);
                    using (Pen p = new Pen(sel ? Color.FromArgb(212, 175, 55) : Color.FromArgb(56, 60, 72), sel ? 1.6f : 1f)) g.DrawPath(p, gp);
                }
                Rectangle tile = new Rectangle(r.X + 8, r.Y + 8, 30, 30);
                using (GraphicsPath tg = PillButton.RoundRect(tile, 10f))
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(60, 65, 80))) g.FillPath(tb, tg);
                string glyph = orig ? "\u25A3" : (L.Type == "text" ? "T" : L.Type == "draw" ? "\u270E" : "\u25A3");
                Color tc = vis ? Color.White : Color.FromArgb(120, 124, 134);
                TextRenderer.DrawText(g, glyph, fGlyph, tile, tc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                string name = orig ? BaseName : L.Name;
                string kind = orig ? (BaseOff ? "removed  (the eye brings it back)" : "your first picture") : ((L.Type == "text" ? "words" : L.Type == "draw" ? "drawing" : "picture") + (vis ? "" : "  (hidden)"));
                // a receipt title too long for one line keeps its amount in sight on the second line
                if (ShowAmitForm.IsReceiptItem(name) && name.LastIndexOf(' ') > 0 && TextRenderer.MeasureText(g, name, fName, Size.Empty, TextFormatFlags.NoPadding).Width > r.Width - 46 - 44)
                { kind = name.Substring(name.LastIndexOf(' ') + 1) + "   " + kind; name = name.Substring(0, name.LastIndexOf(' ')); }
                bool red = L != null && L.Rec != null && L.Rec.Bad;     // a receipt someone needs to look at
                if (red) { using (GraphicsPath rp = PillButton.RoundRect(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 13f)) using (Pen p = new Pen(Color.FromArgb(235, 70, 70), 2f)) g.DrawPath(p, rp); kind = "CHECK - double-click"; }
                TextRenderer.DrawText(g, name, fName, new Rectangle(r.X + 46, r.Y + 5, r.Width - 46 - 44, 20), red ? Color.FromArgb(255, 105, 105) : vis ? Color.White : Color.FromArgb(130, 134, 144), TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, kind, fSmall, new Rectangle(r.X + 46, r.Y + 25, r.Width - 46 - 44, 16), Color.FromArgb(150, 154, 168), TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                DrawEye(g, new Rectangle(r.Right - 38, r.Y + 11, 28, 24), vis);
            }
        }
    }

    // the other Show Amit windows open right now, as soft tabs: a click brings that window to the front
    class ShotTabs : Control
    {
        List<string> names = new List<string>();
        List<object> tags = new List<object>();
        List<Rectangle> rects = new List<Rectangle>();
        public event Action<object> Clicked;
        Font f = new Font("Segoe UI", 9.5f);
        public ShotTabs()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(18, 20, 26);
        }
        public void SetItems(List<string> n, List<object> t) { names = n; tags = t; Invalidate(); }
        protected override void OnPaint(PaintEventArgs pe)
        {
            Graphics g = pe.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            rects.Clear();
            int x = 0;
            for (int i = 0; i < names.Count; i++)
            {
                Size sz = TextRenderer.MeasureText(names[i], f);
                int w = Math.Min(190, sz.Width + 28);
                Rectangle r = new Rectangle(x, 4, w, Height - 8);
                if (r.Right > Width) break;
                rects.Add(r);
                using (GraphicsPath gp = PillButton.RoundRect(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 14f))
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(34, 38, 48))) g.FillPath(b, gp);
                    using (Pen p = new Pen(Color.FromArgb(64, 68, 82))) g.DrawPath(p, gp);
                }
                TextRenderer.DrawText(g, names[i], f, r, Color.FromArgb(214, 216, 224), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                x += w + 6;
            }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool over = false;
            foreach (Rectangle r in rects) if (r.Contains(e.Location)) { over = true; break; }
            Cursor = over ? Cursors.Hand : Cursors.Default;
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            for (int i = 0; i < rects.Count && i < tags.Count; i++)
                if (rects[i].Contains(e.Location)) { if (Clicked != null) Clicked(tags[i]); return; }
        }
    }

    class DarkMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(30, 33, 42); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(74, 66, 32); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(74, 66, 32); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(74, 66, 32); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(212, 175, 55); } }
        public override Color MenuBorder { get { return Color.FromArgb(70, 74, 86); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(30, 33, 42); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(30, 33, 42); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(30, 33, 42); } }
        public override Color SeparatorDark { get { return Color.FromArgb(70, 74, 86); } }
        public override Color SeparatorLight { get { return Color.FromArgb(30, 33, 42); } }
    }

    class WheelFilter : IMessageFilter
    {
        readonly ZoomCanvas canvas;
        readonly Form form;
        public Func<bool> Suppress;                          // true while the wheel belongs to something else (the open font list, the format bar)
        public Func<Point, int, bool> Hook;                  // v1.47: the editor takes the wheel when the pointer is over the selected image
        public WheelFilter(ZoomCanvas c, Form f) { canvas = c; form = f; }
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != 0x020A) return false;               // WM_MOUSEWHEEL
            if (Form.ActiveForm != form) return false;
            if (Suppress != null && Suppress()) return false;
            Point p = Control.MousePosition;
            if (!canvas.RectangleToScreen(canvas.ClientRectangle).Contains(p)) return false;
            int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
            if (Hook != null && Hook(canvas.PointToClient(p), delta)) return true;
            canvas.ZoomAt(canvas.PointToClient(p), delta);
            return true;
        }
    }

    // ---- layers: the picture stays as it was captured; everything added to it lives in layers on top ----
    // A mark on a layer (a drawn stroke or shape, a piece of text, or an image), in the picture's own pixel space.
    class LayerItem
    {
        public string Kind;                       // pen, marker, line, arrow, box, oval, text, image
        public List<PointF> Pts = new List<PointF>();
        public PointF A, B;
        public Color Col;
        public float W = 4f;
        public string Text;
        public float Size = 18f;                  // text size, in points
        public string FontName = "Segoe UI";      // text look (v1.21)
        public bool Bold = true, Italic, Underline;
        public Bitmap Img;                        // image marks
        public float Scale = 1f;
    }

    // what is known about one receipt on the page (R is its row of the year's list, see TakeReceipts)
    class ReceiptInfo
    {
        public string[] R;
        public string Problem = "";               // "" = verified
        public Bitmap Shot;                       // the piece as it was cut, before any number
        public int Place;                         // which piece of the page
        public string Done = "";                  // already processed: why (nothing is sent again)
        public string Twin = "";                  // held: the filed receipt it may be a second copy of
        public bool Bad { get { return Problem.Length > 0; } }
    }

    // One layer: a name the person chooses ("Is there plumbing here?"), an on/off switch, who made it and who last changed it.
    class ShotLayer
    {
        public string Name, Type;                 // Type: text, draw, image
        public bool Visible = true;
        public string Author, LastBy;
        public DateTime Created, LastAt;
        public List<LayerItem> Items = new List<LayerItem>();
        public ReceiptInfo Rec;                   // set on the items Receipts makes
    }

    // the small window that opens with the picture: Title, Text, Save, Save As, Open folder
    // Show Amit's tips: ONE per button (the last words set win), large, and always clear of the pointer
    class ShotTip
    {
        static readonly Dictionary<Control, string> words = new Dictionary<Control, string>();
        static readonly Font big = new Font("Segoe UI", 12.5f);
        static ToolTip box;
        static System.Windows.Forms.Timer wait;
        static Control over;
        const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.NoPrefix;

        public void SetToolTip(Control c, string text)
        {
            if (!words.ContainsKey(c))
            {
                c.MouseEnter += delegate { Arm(c); };
                c.MouseLeave += delegate { Drop(); };
                c.MouseDown += delegate { Drop(); };
                c.Disposed += delegate { words.Remove(c); if (over == c) over = null; };
            }
            words[c] = text;
        }

        static Size SizeFor(string text)
        {
            Size t = TextRenderer.MeasureText(text, big, new Size(big.Height * 20, 4000), Flags);
            return new Size(t.Width + 24, t.Height + 18);
        }

        static void Make()
        {
            box = new ToolTip(); box.OwnerDraw = true; box.ShowAlways = true; box.UseAnimation = false; box.UseFading = false;
            box.Popup += delegate (object s, PopupEventArgs e) { string w; if (e.AssociatedControl != null && words.TryGetValue(e.AssociatedControl, out w)) e.ToolTipSize = SizeFor(w); };
            box.Draw += delegate (object s, DrawToolTipEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 250, 225))) e.Graphics.FillRectangle(b, e.Bounds);
                using (Pen pen = new Pen(Color.FromArgb(120, 95, 20))) e.Graphics.DrawRectangle(pen, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
                TextRenderer.DrawText(e.Graphics, e.ToolTipText, big, new Rectangle(12, 9, e.Bounds.Width - 24, e.Bounds.Height - 18), Color.FromArgb(20, 20, 20), Flags);
            };
            wait = new System.Windows.Forms.Timer(); wait.Interval = 450;
            wait.Tick += delegate
            {
                wait.Stop();
                Control c = over; string w;
                if (c == null || c.IsDisposed || !c.Visible || !words.TryGetValue(c, out w) || string.IsNullOrEmpty(w)) return;
                Size size = SizeFor(w);
                // below the pointer's arrow; above the button when there is no room below
                int below = Math.Max(c.Height, c.PointToClient(Cursor.Position).Y + 34) + 6;
                if (c.PointToScreen(new Point(0, below)).Y + size.Height > Screen.FromControl(c).WorkingArea.Bottom) below = -size.Height - 10;
                box.Show(w, c, 0, below, 15000);
            };
        }

        static void Arm(Control c)
        {
            if (box == null) Make();
            Drop(); over = c; wait.Start();
        }

        static void Drop()
        {
            if (box == null) return;
            wait.Stop();
            if (over != null && !over.IsDisposed) box.Hide(over);
            over = null;
        }
    }

    class ShowAmitForm : Form
    {
        Bitmap img;
        ZoomCanvas canvas;
        WheelFilter wheel;
        Panel top;
        TextBox title, editor;
        PointF editorImg;         // where, in the picture's own pixels, the words being typed will be drawn
        Label status;
        Button bText, bSave, bSaveView, bSaveAs, bFolder, bZoomOut, bZoomIn, bZoom100;
        Label zoomLbl;
        // layers
        List<ShotLayer> layers = new List<ShotLayer>();
        ShotLayer active;
        Color penColor = Color.FromArgb(229, 57, 53);
        LayerItem draft;                       // the mark being drawn right now
        Bitmap pendingImage;                   // an image waiting to be placed with a click
        string curTool = "move";
        string creator = WhoAmI();             // who made this shot, and when
        DateTime createdAt = DateTime.Now;
        Panel lpanel;
        Label layerInfo;
        Button bCapture, bRecap, bLayers, bOpenShot, bAmit, bUndo, bColor;
        Button bSendForm;      // 2.87: "Send to form": only when a page's button opened Show Amit; sends (or re-sends) this picture back to that page
        Dictionary<string, Button> toolBtns = new Dictionary<string, Button>();
        bool lopen;
        int lwidened;
        Panel side;
        ListView list;
        ImageList thumbs;
        Button bPics;
        bool sideOpen, widened, suppressPick;
        public string Origin = "";            // 2.11: the page (chat) that opened Show Amit from its picture button; empty = opened any other way
        public bool BlankStart;               // 2.11: opened empty from a button: nothing to save or send until Capture or Open... fills it
        public string AutoStep = "";          // 3.05: on the empty start, "scan" or "photo": bring the page in at once, then read its receipts
        public bool AutoReceipts;             // 3.05: this window holds that page: read its receipts as soon as it is up
        public int Seq;                       // which capture this window is (the number in its title bar)
        volatile string displayName = "";     // its name in the "Open now" list (read by the other windows)
        Bitmap thumbCache;                    // a small picture of it for the other windows' lists
        readonly object thumbLock = new object();
        ListViewGroup gOpen, gSaved;
        int loadGen;
        bool textMode, dirty;     // dirty: the picture was changed (words written) since it was last saved
        string lastPath, lastBase, lastViewPath;      // lastViewPath: the file Save View last wrote (the Show Amit button sends it)
        static readonly Font TextFont = new Font("Segoe UI", 18f, FontStyle.Bold);
        static readonly Color Gold = Color.FromArgb(212, 175, 55);
        static readonly Color Dark = Color.FromArgb(18, 20, 26);

        public ShowAmitForm(Bitmap image)
        {
            img = image;
            lock (editorsLock) { Seq = ++editorSeq; }
            Text = "Show Amit #" + Seq + "  (Helper " + AmitWhisper.Version + ")"; StartPosition = FormStartPosition.CenterScreen; KeyPreview = true; BackColor = Dark;
            try { Icon = new Icon((iconShowPath != null && File.Exists(iconShowPath)) ? iconShowPath : iconPath); } catch { }

            top = new Panel(); top.Dock = DockStyle.Top; top.Height = 48; top.BackColor = Dark;
            Label lt = new Label(); lt.Text = "Title"; lt.ForeColor = Gold; lt.AutoSize = true; lt.Location = new Point(12, 15); lt.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            title = new TextBox(); title.Location = new Point(54, 11); title.Width = 214; title.Font = new Font("Segoe UI", 10f);
            bText = MakeButton("Text", 280, 58, false);
            bSave = MakeButton("Save", 344, 58, true);
            bSaveView = MakeButton("Save View", 408, 96, false);
            bSaveAs = MakeButton("Save As...", 510, 88, false);
            bFolder = MakeButton("Open folder", 604, 104, false);
            bPics = MakeButton("Live Shots", 718, 96, false);
            bLayers = MakeButton("Layers", 822, 80, false);
            bOpenShot = MakeButton("Open...", 906, 80, false);
            bAmit = MakeButton("Show Amit", 990, 100, true);
            bCapture = MakeButton("Capture", 1096, 124, false);
            bRecap = MakeButton("Clear && Recapture", 1224, 150, false);
            ShotTip tip = new ShotTip();
            tip.SetToolTip(bCapture, "Take another screen capture and add it to this picture as a new layer. The editor steps aside so you can show the screen you want.");
            tip.SetToolTip(bRecap, "Throw this picture away and choose a new area of the screen");
            tip.SetToolTip(bLayers, "Layers: text, drawings and images on top of the picture, each one can be switched on and off");
            tip.SetToolTip(bOpenShot, "Open a shot you saved earlier, with all its layers");
            tip.SetToolTip(bAmit, "Send this shot to Amit: it is saved, then posted in your own Ask Amit chat for today, and the Amit Helper window opens on it. It goes to Amit's team in your chat.");
            tip.SetToolTip(bSaveView, "Save exactly what you see now: the zoomed part, as its own picture");
            tip.SetToolTip(bSave, "Save the whole picture (with any words written on it)");
            top.Controls.Add(lt); top.Controls.Add(title); top.Controls.Add(bText); top.Controls.Add(bSave); top.Controls.Add(bSaveView); top.Controls.Add(bSaveAs); top.Controls.Add(bFolder); top.Controls.Add(bPics); top.Controls.Add(bLayers); top.Controls.Add(bOpenShot); top.Controls.Add(bAmit); top.Controls.Add(bCapture); top.Controls.Add(bRecap);

            status = new Label(); status.Dock = DockStyle.Bottom; status.Height = 28; status.ForeColor = Color.FromArgb(220, 220, 220); status.BackColor = Dark;
            status.Font = new Font("Segoe UI", 9.5f); status.TextAlign = ContentAlignment.MiddleLeft; status.AutoEllipsis = true; status.Padding = new Padding(10, 0, 0, 0);
            status.Text = "Title = file name. Mouse wheel zooms, hold the left button and drag to move the picture, Ctrl+0 resets. Text: click it, then click the picture.";

            canvas = new ZoomCanvas(img); canvas.Dock = DockStyle.Fill;
            wheel = new WheelFilter(canvas, this);
            wheel.Suppress = delegate { return (fFont != null && fFont.DroppedDown) || (fbar != null && fbar.Visible && fbar.RectangleToScreen(fbar.ClientRectangle).Contains(Control.MousePosition)); };
            Application.AddMessageFilter(wheel);

            BuildSidePanel();
            BuildLayerPanel();
            BuildFormatBar();
            BuildShellPanels();
            Controls.Add(canvas); Controls.Add(side); Controls.Add(lpanel); Controls.Add(askpanel); Controls.Add(status); Controls.Add(addbar); Controls.Add(top);   // the one that fills is added first
            canvas.Controls.Add(fbar);     // the format bar floats over the top (or bottom) of the picture only while a mark is selected, so nothing shifts

            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int w = Math.Max(1180, Math.Min(img.Width + 4 + 300, wa.Width * 90 / 100)); if (w > wa.Width - 20) w = wa.Width - 20;
            int h = Math.Max(700, Math.Min(img.Height + 4 + 48 + 50 + 56 + 28, wa.Height * 90 / 100)); if (h > wa.Height - 20) h = wa.Height - 20;
            ClientSize = new Size(w, h);
            MinimumSize = new Size(Math.Min(1160, w), 560);

            // zoom controls at the right end of the bar: the same zoom the wheel does, for anyone without a wheel or who prefers buttons
            bZoomOut = MakeButton("-", w - 262, 34, false);
            zoomLbl = new Label(); zoomLbl.Text = "100%"; zoomLbl.ForeColor = Gold; zoomLbl.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            zoomLbl.TextAlign = ContentAlignment.MiddleCenter; zoomLbl.Location = new Point(w - 224, 9); zoomLbl.Size = new Size(58, 30);
            bZoomIn = MakeButton("+", w - 162, 34, false);
            bZoom100 = MakeButton("100%", w - 122, 54, false);
            bZoomOut.Anchor = bZoomIn.Anchor = bZoom100.Anchor = zoomLbl.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            top.Controls.Add(bZoomOut); top.Controls.Add(zoomLbl); top.Controls.Add(bZoomIn); top.Controls.Add(bZoom100);
            ShotTip ztip = new ShotTip();
            ztip.SetToolTip(bZoomOut, "Zoom out (or turn the mouse wheel back)");
            ztip.SetToolTip(bZoomIn, "Zoom in (or turn the mouse wheel forward)");
            ztip.SetToolTip(bZoom100, "Back to 100% (Ctrl+0)");
            bZoomOut.Click += delegate { canvas.ZoomAt(new Point(canvas.Width / 2, canvas.Height / 2), -120); };
            bZoomIn.Click += delegate { canvas.ZoomAt(new Point(canvas.Width / 2, canvas.Height / 2), 120); };
            bZoom100.Click += delegate { canvas.ResetView(); };
            BuildShell(w);

            bText.Click += delegate { SetTool(curTool == "text" ? "move" : "text"); };
            bLayers.Click += delegate { ToggleLayers(); };
            bOpenShot.Click += delegate { DoOpenShot(); };
            canvas.LayerPainter = PaintLayers;
            canvas.DoubleClickedAt += OnCanvasDoubleClick;
            canvas.ToolDown += OnToolDown; canvas.ToolMove += OnToolMove; canvas.ToolUp += OnToolUp;
            bSave.Click += delegate { DoSave(); };
            bAmit.Click += delegate { DoSendToAmit(); };
            bRecap.Click += delegate { DoRecapture(); };
            bCapture.Click += delegate { DoCapture(); };
            canvas.ItemDragBegin = BeginImageDrag; canvas.ItemDragMove = MoveImageDrag; canvas.ItemDragEnd = EndImageDrag;
            canvas.HoverCursor = ImageHoverCursor; wheel.Hook = WheelOverImage;
            bSaveAs.Click += delegate { DoSaveAs(); };
            bFolder.Click += delegate { DoOpenFolder(); };
            bSaveView.Click += delegate { DoSaveView(); };
            canvas.ClickedAt += PicClick;
            canvas.ViewChanging += CommitEditor;       // words being typed are placed before the picture moves or zooms
            canvas.ViewChanged += delegate { int pct = (int)Math.Round(canvas.Zoom * 100); Text = "Show Amit #" + Seq + "  (Helper " + AmitWhisper.Version + ") - " + pct + "%"; zoomLbl.Text = pct + "%"; PlaceFormatBar(); };
            KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.Control && e.KeyCode == Keys.S) { e.SuppressKeyPress = true; DoSave(); }
                else if (e.Control && e.KeyCode == Keys.P) { e.SuppressKeyPress = true; DoPrint(); }
                else if (e.Control && (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0)) { e.SuppressKeyPress = true; canvas.ResetView(); }
                else if (e.KeyCode == Keys.Delete && selItem != null && !(ActiveControl is TextBox)) { e.SuppressKeyPress = true; DeleteSelected(); }
                else if (e.KeyCode == Keys.Escape && selItem != null && !(ActiveControl is TextBox)) { e.SuppressKeyPress = true; ClearSelection(); }
                else if (e.Control && e.KeyCode == Keys.Z && !(ActiveControl is TextBox)) { e.SuppressKeyPress = true; UndoLast(); }
                else if (e.Control && e.KeyCode == Keys.V && !(ActiveControl is TextBox)) { e.SuppressKeyPress = true; PasteImageLayer(); }
            };

            // join the list of open windows so every other window can show this one and switch to it
            title.TextChanged += delegate { UpdateName(); };
            UpdateName(); UpdateThumb();
            lock (editorsLock) { openEditors.Add(this); }
            EditorsChanged += OnEditorsChanged;
            RaiseEditorsChanged();
        }

        // a shot opened from a ".amitshot" file: the original picture with its layers
        public ShowAmitForm(Bitmap image, List<ShotLayer> preLayers, string preCreator, DateTime preCreatedAt, string pngPath) : this(image)
        {
            creator = preCreator; createdAt = preCreatedAt;
            layers.AddRange(preLayers);
            active = layers.Count > 0 ? layers[layers.Count - 1] : null;
            title.Text = Path.GetFileNameWithoutExtension(pngPath);
            lastPath = pngPath; lastBase = BaseName(); dirty = false;
            RefreshLayerList(); UpdateThumb(); RaiseEditorsChanged();
            status.Text = "Opened with " + layers.Count + " layer(s). Shot made by " + creator + " on " + createdAt.ToString("g") + ".";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                EditorsChanged -= OnEditorsChanged;
                bool was;
                lock (editorsLock) { was = openEditors.Remove(this); }
                if (was) RaiseEditorsChanged();
                lock (thumbLock) { if (thumbCache != null) { thumbCache.Dispose(); thumbCache = null; } }
                if (wheel != null) { try { Application.RemoveMessageFilter(wheel); } catch { } wheel = null; }
            }
            base.Dispose(disposing);
        }

        void UpdateName()
        {
            string t = title.Text.Trim();
            displayName = t.Length > 0 ? t : "Capture " + Seq;
        }

        // a small picture of this window's picture, kept ready for the other windows' lists (made here, on this window's own thread)
        void UpdateThumb()
        {
            Bitmap t;
            using (Bitmap cmp = RenderComposite()) { t = ThumbFrom(cmp); }
            Bitmap old;
            lock (thumbLock) { old = thumbCache; thumbCache = t; }
            if (old != null) old.Dispose();
        }

        public Bitmap ThumbClone()
        {
            lock (thumbLock) { return thumbCache == null ? null : new Bitmap(thumbCache); }
        }

        // another window opened or closed: the list of open windows in this one's panel is rebuilt
        void OnEditorsChanged()
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(delegate { RefreshList(); RefreshTabs(); })); } catch { }
        }

        // brings this window to the front (called from another window's thread)
        public void BringFront()
        {
            try
            {
                BeginInvoke(new Action(delegate
                {
                    if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                    TopMost = true;
                    Activate();
                    FocusWindow(Handle);
                    System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer();
                    tm.Interval = 400;
                    tm.Tick += delegate { tm.Stop(); tm.Dispose(); TopMost = false; };
                    tm.Start();
                }));
            }
            catch { }
        }

        // A fresh capture (3.19, Ryan 2026-12-08): the picture is saved and put on the clipboard at once, and the editor STAYS OPEN in
        // front. The person finishes with "Copy & Close" or a right-click on the picture. (Before 3.19 it minimized and closed itself.)
        public bool QuickMode;      // true = a fresh screen capture

        void StartQuick()
        {
            // Ryan, 2026-11-08: every capture is saved to Pictures\Show Amit the moment it is taken, so "look" always finds it
            DoSave();
            if (lastPath == null || !File.Exists(lastPath)) CopyToClipboard(img);     // if the save failed, the clipboard copy still happens
            Log("Show Amit: fresh capture saved and on the clipboard, editor stays open");
            // 2.85 (Ryan, 2026-12-04): opened from a page's button (AmitFill): hand the picture back to that page by itself, so the person does not have to open the editor and press Send.
            if (Origin.Length > 0 && !ForBooks && lastPath != null && File.Exists(lastPath)) { string sres = SendShotToAmit(lastPath, "", "", false, null, Origin); Log("Show Amit: quick capture handed to the page that opened it (" + Origin + "): " + sres); if (status != null) status.Text = "SENT to the form that asked for it. Go back to the page: Amit is reading it. Press Return to form to send it again."; }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            RefreshTabs();
            if (BlankStart && AutoStep == "scan") BeginInvoke((MethodInvoker)delegate { DoScanPage(); });
            if (BlankStart && AutoStep == "photo") BeginInvoke((MethodInvoker)delegate { DoMobilePhoto(); });
            if (AutoReceipts) { AutoReceipts = false; BeginInvoke((MethodInvoker)delegate { DoReceipts(null); }); }
            if (bSendForm != null && Origin.Length > 0 && !bSendForm.Visible) { bSendForm.Visible = true; if (askBox != null) askBox.Width = Math.Max(120, askBox.Width - 165); }
            if (QuickMode) StartQuick();
            // it must come up IN FRONT of the program the person was in (measured: it opened behind VS Code). Being topmost for a
            // moment puts it above every other window; then it is let down to a normal window that stays in front because it is active.
            TopMost = true;
            Activate();
            FocusWindow(Handle);
            title.Focus();
            System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer();
            tm.Interval = 600;
            tm.Tick += delegate
            {
                tm.Stop(); tm.Dispose();
                if (GetForegroundWindow() != Handle) FocusWindow(Handle);
                TopMost = false;
                Log("Show Amit: editor in front = " + (GetForegroundWindow() == Handle));
            };
            tm.Start();
            if (noteBox != null)      // a phone photo: the note box takes the keyboard and dictation is switched on, so the person can just talk
            {
                System.Windows.Forms.Timer dt = new System.Windows.Forms.Timer();
                dt.Interval = 1200;
                dt.Tick += delegate
                {
                    dt.Stop(); dt.Dispose();
                    try
                    {
                        noteBox.Focus();
                        Point c = noteBox.PointToScreen(new Point(noteBox.Width / 2, noteBox.Height / 2));
                        Log("Mobile: note box ready, starting dictation in it");
                        StartDictationFromMenu(c.X, c.Y);
                    }
                    catch (Exception ex) { Log("Mobile: could not start dictation in the note box (" + ex.Message + ")"); }
                };
                dt.Start();
            }
        }

        // ---- a photo from the phone (2026-11-05): a note box under the picture, dictation on, saved beside the photo and back onto its row ----
        TextBox noteBox; Panel notePanel; Label noteStatus;
        long phoneRow; string phonePhoto, lastNoteSaved = "";
        bool keepOriginal;
        public void AttachPhoneNote(string photoPath, long rowId)
        {
            phonePhoto = photoPath; phoneRow = rowId;
            title.Text = Path.GetFileNameWithoutExtension(photoPath);
            keepOriginal = true; lastBase = BaseName(); dirty = false;
            CopyToClipboard(img);
            notePanel = new Panel(); notePanel.Dock = DockStyle.Bottom; notePanel.Height = 132; notePanel.BackColor = Dark;
            Label nl = new Label(); nl.Text = "Note about this photo"; nl.ForeColor = Gold; nl.Font = new Font("Segoe UI", 10f, FontStyle.Bold); nl.AutoSize = true; nl.Location = new Point(12, 6);
            noteStatus = new Label(); noteStatus.ForeColor = Color.FromArgb(180, 186, 200); noteStatus.Font = new Font("Segoe UI", 9f); noteStatus.AutoSize = true; noteStatus.Location = new Point(170, 8);
            noteStatus.Text = "Dictation is on: just talk. It is saved with the photo and on your phone's list.";
            noteBox = new TextBox(); noteBox.Multiline = true; noteBox.ScrollBars = ScrollBars.Vertical; noteBox.Font = new Font("Segoe UI", 11f);
            noteBox.SetBounds(12, 30, ClientSize.Width - 24 - 120, 92); noteBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            Button bn = MakeButton("Save note", ClientSize.Width - 12 - 104, 104, true); bn.Location = new Point(ClientSize.Width - 12 - 104, 30); bn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            bn.Click += delegate { SaveNote(); };
            noteBox.Leave += delegate { SaveNote(); };
            notePanel.Controls.Add(nl); notePanel.Controls.Add(noteStatus); notePanel.Controls.Add(noteBox); notePanel.Controls.Add(bn);
            Controls.Add(notePanel);
            bAmit.Text = "Ask Amit";      // for a phone photo this button starts a new Mobile chat with Amit about it
            if (askBox != null) askBox.Visible = false;
            if (askIcon != null) { askIcon.AutoSize = true; askIcon.Font = new Font("Segoe UI", 10f); askIcon.Text = "Your note about this photo is in the box below. Press Ask Amit when it is ready."; askIcon.Location = new Point(14, 18); }
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + notePanel.Height);
            status.Text = "A photo from your phone, saved in the Show Amit folder. Mouse wheel zooms. Anything you draw or write on it is saved as a new picture; the original stays.";
        }

        // v1.60: a caption typed on the phone is put in the note box when the photo opens (the person can add to it by voice)
        public void PresetNote(string text)
        {
            if (noteBox == null || String.IsNullOrEmpty(text)) return;
            noteBox.Text = text; noteBox.SelectionStart = text.Length;
            noteStatus.Text = "Your note from the phone is here. Add to it by voice if you like, then press Ask Amit.";
            lastNoteSaved = text;
        }

        void SaveNote()
        {
            if (noteBox == null || phonePhoto == null) return;
            string txt = noteBox.Text.Trim();
            if (txt == lastNoteSaved) return;
            lastNoteSaved = txt;
            try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(phonePhoto), Path.GetFileNameWithoutExtension(phonePhoto) + " note.txt"), txt, new UTF8Encoding(true)); }
            catch (Exception ex) { Log("Mobile: could not save the note file (" + ex.Message + ")"); }
            long row = phoneRow; string body = "{\"id\":" + row + ",\"note\":" + JsonQuote(txt) + "}";
            ThreadPool.QueueUserWorkItem(delegate
            {
                string r = MobileCall("/api/mobile/note", body);
                Log("Mobile: note " + (r != null && r.IndexOf("\"ok\":true") >= 0 ? "saved to your phone's list" : "saved here only (the database did not take it)"));
            });
            try { noteStatus.Text = "Note saved."; } catch { }
        }

        // tests set this so a test run never touches the person's clipboard
        public static bool SkipClipboard;

        // puts a copy of the picture on the clipboard (stays after this window is gone); false if it could not
        bool CopyToClipboard(Bitmap src)
        {
            if (SkipClipboard) return false;
            try
            {
                using (Bitmap copy = new Bitmap(src))
                    Clipboard.SetDataObject(new DataObject(DataFormats.Bitmap, copy), true, 5, 100);
                return true;
            }
            catch (Exception ex) { Log("Show Amit: could not put the picture on the clipboard (" + ex.Message + ")"); return false; }
        }

        // 3.19 Copy & Close: what is on screen (zoom, place, marks, every capture on it) goes to the clipboard, the whole shot is
        // saved, and the window closes. It closes ONLY after the copy succeeded; otherwise it stays open and says why.
        bool copiedAndClosing;
        public void DoCopyAndClose()
        {
            if (copiedAndClosing) return;
            if (BlankStart) { status.Text = "Nothing to copy yet: press Screenshot, Open file, Mobile or Scanner first."; return; }
            if (capturing) { status.Text = "A capture is waiting. Finish or cancel it first."; return; }
            Bitmap view = null;
            try
            {
                CommitEditor();
                view = canvas.RenderView();
                if (view == null) { status.Text = "NOT copied: none of the picture is showing. Bring it into view and try again."; return; }
                if (NeedsSave()) DoSave();      // DoSave also copies the whole picture, so the view is copied after it
                if (NeedsSave()) { status.Text = "NOT closed: the picture could not be saved. " + status.Text; return; }
                if (!SkipClipboard && !(CopyToClipboard(view) && Clipboard.ContainsImage()))
                {
                    status.Text = "NOT copied: the clipboard did not take the picture (another program may be holding it). The window stays open; try again.";
                    Log("Show Amit: Copy & Close could not copy; window kept open");
                    return;
                }
                copiedAndClosing = true;
                Log("Show Amit: Copy & Close, view " + view.Width + "x" + view.Height);
                Close();
            }
            catch (Exception ex) { status.Text = "NOT copied: " + ex.Message; Log("Show Amit: Copy & Close failed (" + ex.Message + ")"); }
            finally { if (view != null) view.Dispose(); }
        }

        // Closing is an auto-save: the picture is saved if it is not already saved as it stands now, and it is put on the clipboard
        // so Ctrl+V pastes it anywhere.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { if (noteBox != null) SaveNote(); } catch { }
            if (copiedAndClosing) { base.OnFormClosing(e); return; }     // 3.19: saved and copied already; leave the clipboard alone
            if (BlankStart) discardOnClose = true;     // 2.11: the empty start page is never saved or put on the clipboard
            if (discardOnClose) { base.OnFormClosing(e); return; }     // Clear & Recapture: nothing is saved or put on the clipboard
            try
            {
                CommitEditor();
                if (NeedsSave()) { DoSave(); Log("Show Amit: saved on close"); }
                using (Bitmap cb = RenderComposite())
                    Clipboard.SetDataObject(new DataObject(DataFormats.Bitmap, cb), true);   // true: stays on the clipboard after this window is gone
                Log("Show Amit: picture put on the clipboard");
            }
            catch (Exception ex) { Log("Show Amit: close save/clipboard problem (" + ex.Message + ")"); }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (img != null) img.Dispose(); } catch { }
            base.OnFormClosed(e);
        }

        // v1.45 Capture: another screen capture, taken while this editor steps aside, comes back as a new image layer. The person clicks
        // where its top-left corner goes; the layer can then be switched on/off, resized (the % box) and dragged like any image layer.
        string pendingLayerName;
        bool capturing;
        void DoCapture()
        {
            if (capturing || showAmitBusy) { status.Text = "A capture is already waiting."; return; }
            if (BlankStart)      // 2.11: nothing is loaded yet: Capture takes the screen into a new editor that replaces this empty one (same chat tag)
            {
                Log("Show Amit: Capture from the empty start #" + Seq);
                discardOnClose = true; Close(); StartShowAmit(Origin); return;
            }
            CommitEditor();
            capturing = true; showAmitBusy = true;
            Log("Show Amit: Capture (extra layer) from #" + Seq);
            WindowState = FormWindowState.Minimized;
            Thread t = new Thread(delegate ()
            {
                Bitmap b = null;
                try { b = WaitThenPickBitmap(); }
                catch (Exception ex) { Log("Show Amit: capture for a layer failed (" + ex.Message + ")"); }
                finally { showAmitBusy = false; }
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        capturing = false;
                        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                        BringFront();
                        if (b == null) { status.Text = "Capture cancelled. Nothing was added."; return; }
                        int n = 1;
                        foreach (ShotLayer o in layers) if (o.Name != null && o.Name.StartsWith("Capture ")) n++;
                        try
                        {
                            BeginPlaceImage(b);
                            pendingLayerName = "Capture " + n;
                            Log("Show Amit: capture " + b.Width + "x" + b.Height + " becomes layer \"" + pendingLayerName + "\"");
                            PlacePendingImage(new Point(40, 40));    // placed at once near the top-left of what is on screen; the person drags it where they want
                            FitPicture();
                        }
                        catch (Exception ex) { Log("Show Amit: could not place the capture (" + ex.ToString().Replace("\r\n", " | ") + ")"); status.Text = "Could not add the capture: " + ex.Message; }
                    }));
                }
                catch { capturing = false; if (b != null) b.Dispose(); }   // the editor was closed meanwhile
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        // dragging the selected image moves it (Move tool only)
        // v1.47: the selected image has four corner handles (drag one to resize, the opposite corner stays put), its body moves it,
        // and the mouse wheel over it resizes it (the wheel anywhere else still zooms the whole picture)
        // v1.48: the corners change the WINDOW only (any shape, the image inside does not change size or place); the body moves the window;
        // Ctrl + drag moves the image inside the window; the wheel over it zooms the image inside, like the main picture
        PointF imgDragStart, imgDragOrig, resAnchor, resImgPos;
        bool imgResize, imgPan;

        bool SelImageActive() { return selItem != null && selItem.Kind == "image" && selItem.Img != null && selLayer != null && selLayer.Visible && curTool == "move"; }

        // which corner of the selected image is at p: 0 none, 1 top-left, 2 top-right, 3 bottom-right, 4 bottom-left
        int CornerAt(PointF p)
        {
            RectangleF b = ItemBounds(selItem);
            float r = 11f / canvas.Zoom;
            if (Math.Abs(p.X - b.Left) <= r && Math.Abs(p.Y - b.Top) <= r) return 1;
            if (Math.Abs(p.X - b.Right) <= r && Math.Abs(p.Y - b.Top) <= r) return 2;
            if (Math.Abs(p.X - b.Right) <= r && Math.Abs(p.Y - b.Bottom) <= r) return 3;
            if (Math.Abs(p.X - b.Left) <= r && Math.Abs(p.Y - b.Bottom) <= r) return 4;
            return 0;
        }

        Cursor ImageHoverCursor(PointF p)
        {
            if (!SelImageActive()) return null;
            int c = CornerAt(p);
            if (c == 1 || c == 3) return Cursors.SizeNWSE;
            if (c == 2 || c == 4) return Cursors.SizeNESW;
            return HitItem(selItem, p, 0f) ? Cursors.SizeAll : null;
        }

        bool BeginImageDrag(PointF p)
        {
            if (!SelImageActive()) return false;
            int c = CornerAt(p);
            if (c != 0)
            {
                RectangleF b = ItemBounds(selItem);
                bool right = (c == 2 || c == 3), bottom = (c == 3 || c == 4);
                resAnchor = new PointF(right ? b.Left : b.Right, bottom ? b.Top : b.Bottom);   // the opposite corner stays where it is
                resImgPos = new PointF(selItem.A.X + selItem.Pts[0].X, selItem.A.Y + selItem.Pts[0].Y);   // where the image sits on the picture: it stays there
                imgResize = true; imgPan = false;
                return true;
            }
            if (!HitItem(selItem, p, 0f)) return false;
            imgResize = false;
            imgPan = (Control.ModifierKeys & Keys.Control) != 0;
            imgDragStart = p; imgDragOrig = imgPan ? selItem.Pts[0] : selItem.A;
            return true;
        }
        void MoveImageDrag(PointF p)
        {
            if (selItem == null) return;
            if (imgResize)
            {
                RectangleF r = NormRect(resAnchor, p);
                if (r.Width < 12f) r.Width = 12f;
                if (r.Height < 12f) r.Height = 12f;
                selItem.A = new PointF(r.X, r.Y); selItem.B = new PointF(r.Width, r.Height);
                selItem.Pts[0] = new PointF(resImgPos.X - r.X, resImgPos.Y - r.Y);
            }
            else if (imgPan) selItem.Pts[0] = new PointF(imgDragOrig.X + (p.X - imgDragStart.X), imgDragOrig.Y + (p.Y - imgDragStart.Y));
            else selItem.A = new PointF(imgDragOrig.X + (p.X - imgDragStart.X), imgDragOrig.Y + (p.Y - imgDragStart.Y));
            canvas.Invalidate();
        }

        // zooms the image inside its window, keeping the point `focus` (on the picture) where it is
        static void SetContentScale(LayerItem it, float ns, PointF focus)
        {
            EnsureBox(it);
            ns = Math.Max(0.05f, Math.Min(16f, ns));
            float os = it.Scale;
            if (Math.Abs(ns - os) < 0.0001f) return;
            PointF c = new PointF(it.A.X + it.Pts[0].X, it.A.Y + it.Pts[0].Y);
            c = new PointF(focus.X - (focus.X - c.X) * ns / os, focus.Y - (focus.Y - c.Y) * ns / os);
            it.Pts[0] = new PointF(c.X - it.A.X, c.Y - it.A.Y);
            it.Scale = ns;
        }
        void EndImageDrag()
        {
            if (selItem == null || selLayer == null) return;
            Touch(selLayer);
            SyncFormat();       // the size % box shows the new size
            UpdateThumb(); RaiseEditorsChanged();
        }

        // the wheel with the pointer over the selected image resizes that image around the pointer; false = not over it, the whole picture zooms
        bool WheelOverImage(Point clientPt, int delta)
        {
            if (!SelImageActive()) return false;
            PointF p = canvas.ToImage(clientPt);
            if (!HitItem(selItem, p, 0f)) return false;
            float os = selItem.Scale, ns = Math.Max(0.05f, Math.Min(16f, os * (float)Math.Pow(1.2, delta / 120.0)));
            if (Math.Abs(ns - os) < 0.0001f) return true;
            SetContentScale(selItem, ns, p);
            Touch(selLayer);
            canvas.Invalidate(); SyncFormat();
            UpdateThumb(); RaiseEditorsChanged();
            status.Text = "Zoom inside \"" + selLayer.Name + "\": " + Math.Round(selItem.Scale * 100) + "%. Ctrl + drag moves the image inside its box; the corners change the box; the wheel off the box zooms the whole picture.";
            return true;
        }

        // The Amit icon file holds one 256 x 256 picture stored as PNG, which Icon.ToBitmap cannot read in .NET Framework, so the biggest picture in the .ico is read
        // directly (a PNG is opened as it is; an old-style bitmap entry falls back to Icon). Null if the file cannot be read.
        static Bitmap LoadIconBitmap(string path)
        {
            try
            {
                byte[] d = File.ReadAllBytes(path);
                int n = BitConverter.ToUInt16(d, 4), best = -1, bestSize = 0;
                for (int k = 0; k < n; k++)
                {
                    int o = 6 + 16 * k, sz = d[o + 8] | (d[o + 9] << 8) | (d[o + 10] << 16) | (d[o + 11] << 24);
                    if (sz > bestSize) { bestSize = sz; best = k; }
                }
                if (best < 0) return null;
                int off = BitConverter.ToInt32(d, 6 + 16 * best + 12);
                if (d.Length > off + 4 && d[off] == 0x89 && d[off + 1] == 0x50 && d[off + 2] == 0x4E && d[off + 3] == 0x47)
                {
                    using (MemoryStream ms = new MemoryStream(d, off, bestSize))
                    using (Image im = Image.FromStream(ms)) return new Bitmap(im);
                }
                using (Icon ic = new Icon(path, new Size(48, 48))) return ic.ToBitmap();
            }
            catch { return null; }
        }

        // a small printer, drawn here (paper going in, the body, paper coming out)
        static Bitmap PrinterGlyph()
        {
            Bitmap b = new Bitmap(22, 22);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color ink = Color.FromArgb(235, 236, 242);
                using (Pen p = new Pen(ink, 1.8f))
                using (SolidBrush w = new SolidBrush(ink))
                using (SolidBrush d = new SolidBrush(Color.FromArgb(40, 43, 52)))
                {
                    g.DrawRectangle(p, 6, 2, 10, 6);
                    g.DrawRectangle(p, 2, 8, 18, 8);
                    g.FillRectangle(w, 5, 13, 12, 7);
                    g.FillRectangle(d, 7, 15, 8, 1);
                    g.FillRectangle(d, 7, 17, 6, 1);
                }
            }
            return b;
        }

        // v1.44 Clear & Recapture: this picture and its layers are dropped (after asking if there is anything unsaved) and the
        // person drags a new area, which opens in a new editor
        bool discardOnClose;
        void DoRecapture()
        {
            CommitEditor();
            if (NeedsSave() && (layers.Count > 0 || dirty))
            {
                DialogResult r = MessageBox.Show(this, "This picture has changes that are not saved. Throw it away and choose a new area?", "Clear & Recapture", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
            }
            Log("Show Amit: Clear & Recapture on #" + Seq);
            discardOnClose = true;
            Close();
            StartShowAmit(Origin);
        }

        Button MakeButton(string text, int x, int w, bool main)
        {
            Button b = new PillButton();
            b.Text = text; b.Location = new Point(x, 9); b.Size = new Size(w, 30);
            b.FlatStyle = FlatStyle.Flat; b.Font = new Font("Segoe UI Semibold", 9.5f); b.Cursor = Cursors.Hand;
            b.FlatAppearance.BorderColor = Gold;
            b.BackColor = main ? Gold : Color.FromArgb(40, 43, 52);
            b.ForeColor = main ? Dark : Color.White;
            return b;
        }

        // ---- selecting marks after the fact (v1.19): one click selects, Delete removes, a double-click edits / adds to it ----
        LayerItem editingItem;
        LayerItem selItemField;
        // the selected mark; whenever it changes, the format bar shows (and can change) that mark's look
        LayerItem selItem { get { return selItemField; } set { selItemField = value; SyncFormat(); } }
        string defFont = "Segoe UI"; float defSize = 18f; bool defBold = true, defItalic, defUnderline;   // the look of the next new words
        ShotLayer selLayer;
        LayerItem delItem; ShotLayer delLayer; int delIndex;     // the last mark deleted, so Ctrl+Z can bring it back

        static float DistToSeg(PointF p, PointF a, PointF b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float l2 = dx * dx + dy * dy;
            float t = l2 < 0.0001f ? 0f : ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / l2;
            t = Math.Max(0f, Math.Min(1f, t));
            float ex = p.X - (a.X + t * dx), ey = p.Y - (a.Y + t * dy);
            return (float)Math.Sqrt(ex * ex + ey * ey);
        }

        // the rectangle around a mark (where the selection outline is drawn and where a text or image mark is hit)
        static RectangleF ItemBounds(LayerItem it)
        {
            float inf = Math.Max(2f, it.W);
            switch (it.Kind)
            {
                case "pen":
                case "marker":
                    {
                        if (it.Pts.Count == 0) return new RectangleF(it.A.X, it.A.Y, 1f, 1f);
                        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                        foreach (PointF p in it.Pts) { x0 = Math.Min(x0, p.X); y0 = Math.Min(y0, p.Y); x1 = Math.Max(x1, p.X); y1 = Math.Max(y1, p.Y); }
                        float pad = (it.Kind == "marker" ? Math.Max(it.W * 4f, 16f) : it.W) / 2f;
                        return new RectangleF(x0 - pad, y0 - pad, x1 - x0 + 2f * pad, y1 - y0 + 2f * pad);
                    }
                case "line":
                case "arrow":
                    { RectangleF r = NormRect(it.A, it.B); r.Inflate(inf, inf); return r; }
                case "box":
                case "oval":
                    { RectangleF r = NormRect(it.A, it.B); r.Inflate(inf / 2f, inf / 2f); return r; }
                case "text":
                    using (Bitmap bm = new Bitmap(1, 1))
                    using (Graphics g = Graphics.FromImage(bm))
                    using (Font f = MakeTextFont(it, 1f))
                    {
                        SizeF s = g.MeasureString(it.Text ?? "", f, 100000, StringFormat.GenericTypographic);
                        return new RectangleF(it.A.X, it.A.Y, Math.Max(s.Width, 8f), Math.Max(s.Height, 8f));
                    }
                case "image":
                    if (it.Img != null) { EnsureBox(it); return new RectangleF(it.A.X, it.A.Y, it.B.X, it.B.Y); }
                    break;
            }
            return new RectangleF(it.A.X, it.A.Y, 1f, 1f);
        }

        // is this point on the mark (lines and outlines are hit near the line, so a big box does not hide what is inside it)
        static bool HitItem(LayerItem it, PointF p, float tol)
        {
            float half = (it.Kind == "marker" ? Math.Max(it.W * 4f, 16f) : it.W) / 2f;
            float lim = tol + half;
            switch (it.Kind)
            {
                case "pen":
                case "marker":
                    if (it.Pts.Count == 1) return DistToSeg(p, it.Pts[0], it.Pts[0]) <= lim;
                    for (int i = 1; i < it.Pts.Count; i++) if (DistToSeg(p, it.Pts[i - 1], it.Pts[i]) <= lim) return true;
                    return false;
                case "line":
                case "arrow":
                    return DistToSeg(p, it.A, it.B) <= lim;
                case "box":
                    {
                        RectangleF r = NormRect(it.A, it.B);
                        PointF a = new PointF(r.Left, r.Top), b = new PointF(r.Right, r.Top), c = new PointF(r.Right, r.Bottom), d = new PointF(r.Left, r.Bottom);
                        return DistToSeg(p, a, b) <= lim || DistToSeg(p, b, c) <= lim || DistToSeg(p, c, d) <= lim || DistToSeg(p, d, a) <= lim;
                    }
                case "oval":
                    {
                        RectangleF r = NormRect(it.A, it.B);
                        float rx = r.Width / 2f, ry = r.Height / 2f;
                        if (rx < 1f || ry < 1f) return false;
                        float nx = (p.X - (r.Left + rx)) / rx, ny = (p.Y - (r.Top + ry)) / ry;
                        float dist = (float)Math.Sqrt(nx * nx + ny * ny);
                        return Math.Abs(dist - 1f) * Math.Min(rx, ry) <= lim;
                    }
                default:
                    {
                        RectangleF r = ItemBounds(it);
                        r.Inflate(tol, tol);
                        return r.Contains(p);
                    }
            }
        }

        // the top-most visible mark at this point of the picture
        LayerItem FindMarkAt(PointF p, out ShotLayer layer)
        {
            float tol = 7f / canvas.Zoom;
            for (int i = layers.Count - 1; i >= 0; i--)
            {
                ShotLayer L = layers[i];
                if (!L.Visible) continue;
                for (int j = L.Items.Count - 1; j >= 0; j--)
                    if (HitItem(L.Items[j], p, tol)) { layer = L; return L.Items[j]; }
            }
            layer = null;
            return null;
        }

        ShotLayer LayerOf(LayerItem it)
        {
            foreach (ShotLayer L in layers) if (L.Items.Contains(it)) return L;
            return null;
        }

        static string KindWord(LayerItem it)
        {
            switch (it.Kind)
            {
                case "text": return "text";
                case "image": return "image";
                case "pen": return "pen stroke";
                case "marker": return "marker stroke";
                default: return it.Kind;
            }
        }

        void SetSelection(LayerItem it, ShotLayer L)
        {
            selItem = it; selLayer = L;
            if (L != null && active != L) { active = L; RefreshLayerList(); }
            canvas.Invalidate();
            if (it != null) status.Text = "Selected a " + KindWord(it) + " on \"" + L.Name + "\". Delete removes it. Double-click to edit or add to it. Esc unselects.";
        }

        void ClearSelection()
        {
            if (selItem == null) return;
            selItem = null; selLayer = null;
            canvas.Invalidate();
        }

        void SelectAtImage(PointF p)
        {
            ShotLayer L; LayerItem it = FindMarkAt(p, out L);
            if (it == null) { ClearSelection(); return; }
            SetSelection(it, L);
        }

        void DeleteSelected()
        {
            if (selItem == null || selLayer == null) return;
            ShotLayer L = selLayer;
            delItem = selItem; delLayer = L; delIndex = L.Items.IndexOf(selItem);
            L.Items.Remove(selItem);
            delLayerGone = false;
            if (L.Items.Count == 0) { delLayerIdx = layers.IndexOf(L); layers.Remove(L); delLayerGone = true; if (active == L) active = layers.Count > 0 ? layers[layers.Count - 1] : null; }
            selItem = null; selLayer = null;
            Touch(L);
            canvas.Invalidate(); ShowLayerInfo();
            UpdateThumb(); RaiseEditorsChanged();
            status.Text = "Deleted the mark from \"" + L.Name + "\". Ctrl+Z brings it back.";
        }

        // double-click a mark: words are edited in place; a drawing makes its layer and tool active so more can be added; an image just stays selected
        void OnCanvasDoubleClick(Point at)
        {
            if (curTool == "image") return;
            ShotLayer L; LayerItem it = FindMarkAt(canvas.ToImage(at), out L);
            if (it == null) return;
            SetSelection(it, L);
            if (it.Kind == "text") { StartEditText(it); return; }
            if (it.Kind == "image") { status.Text = "Image selected. Delete removes it. Use + Image to add another."; return; }
            SetTool(it.Kind);
            status.Text = "Adding to \"" + L.Name + "\": drag on the picture to add another " + it.Kind + ". The Move tool goes back to selecting.";
        }

        void StartEditText(LayerItem it)
        {
            CommitEditor();
            Point scr = canvas.ToScreen(it.A);
            OpenTextEditor(new Point(scr.X - 3, scr.Y - 3), it.Text, it);
        }

        // a plain click on the picture (a drag moves the picture instead): with Move on, it selects the mark under the pointer; with Text on, a
        // box for the words opens there; with an image waiting, the image is placed there
        void PicClick(Point at)
        {
            if (curTool == "image") { PlacePendingImage(at); return; }
            if (curTool == "move" || canvas.IsDrawTool()) { SelectAtImage(canvas.ToImage(at)); return; }   // a click selects, in every tool (a drag draws or moves)
            if (!textMode) return;
            // with Text on, a click ON existing words (or any other mark) selects it instead of opening a new box; a click on empty space starts new words
            { ShotLayer hl; LayerItem hit = FindMarkAt(canvas.ToImage(at), out hl); if (hit != null) { CommitEditor(); SetSelection(hit, hl); return; } }
            CommitEditor();
            OpenTextEditor(at, "", null);
        }

        // the box the words are typed in: as big as the words will be on screen at the current zoom, so what is typed looks like what is drawn
        void OpenTextEditor(Point at, string prefill, LayerItem editing)
        {
            TextBox tb = new TextBox();
            // the box looks like the words will: the mark's own font (or the look of the next new words), as big as it will be on screen at this zoom
            LayerItem proto = editing;
            if (proto == null) { proto = new LayerItem(); proto.FontName = defFont; proto.Size = defSize; proto.Bold = defBold; proto.Italic = defItalic; proto.Underline = defUnderline; proto.Col = penColor; }
            float escale = Math.Max(6f / proto.Size, Math.Min(120f / proto.Size, canvas.Zoom));
            tb.Font = MakeTextFont(proto, escale);
            tb.ForeColor = proto.Col; tb.BackColor = Color.FromArgb(255, 255, 238);
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Width = Math.Max(140, Math.Min(460, canvas.Width - at.X - 2));
            tb.Location = at;
            tb.Text = prefill ?? "";
            editingItem = editing;
            editorImg = canvas.ToImage(at);
            tb.KeyDown += delegate (object s2, KeyEventArgs k)
            {
                if (k.KeyCode == Keys.Enter) { k.SuppressKeyPress = true; CommitEditor(); }
                else if (k.KeyCode == Keys.Escape) { k.SuppressKeyPress = true; DiscardEditor(); }
            };
            tb.Leave += delegate { CommitEditor(); };
            editor = tb;
            canvas.Controls.Add(tb);
            tb.Focus();
            if (editing != null) tb.SelectAll();
        }

        void DiscardEditor()
        {
            TextBox tb = editor;
            if (tb == null) return;
            editor = null; editingItem = null;
            canvas.Controls.Remove(tb); tb.Dispose();
        }

        void CommitEditor()
        {
            TextBox tb = editor;
            if (tb == null) return;
            editor = null;
            LayerItem ed = editingItem; editingItem = null;
            string t = tb.Text;
            canvas.Controls.Remove(tb); tb.Dispose();
            if (ed != null)
            {
                // an existing text mark was edited: its words change in place (empty words remove the mark)
                ShotLayer L = LayerOf(ed);
                if (L == null) return;
                if (t.Trim().Length == 0) { L.Items.Remove(ed); if (selItem == ed) { selItem = null; selLayer = null; } }
                else ed.Text = t;
                Touch(L);
                canvas.Invalidate(); ShowLayerInfo();
                UpdateThumb(); RaiseEditorsChanged();
                return;
            }
            if (t.Trim().Length == 0) return;
            DrawText(t, editorImg.X + 3f / canvas.Zoom, editorImg.Y + 3f / canvas.Zoom);   // the box's own 3-pixel margin, in picture pixels
            canvas.Invalidate();
        }

        // words typed on the picture go on the active TEXT layer (a new text layer is made if there is none), not into the picture itself
        public void DrawText(string t, float x, float y)
        {
            NewMarkLayer("text", "text");
            LayerItem it = new LayerItem();
            it.Kind = "text"; it.Text = t; it.A = new PointF(x, y); it.Col = penColor; it.Size = defSize; it.FontName = defFont; it.Bold = defBold; it.Italic = defItalic; it.Underline = defUnderline;
            AddItem(it);
        }

        string BaseName() { return SafeFileBase(title.Text); }

        // the picture file holds the picture WITH the layers that are switched on; the ".amitshot" file next to it keeps the original
        // picture and every layer, so the shot can be opened again with all its layers
        void SaveImage(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            using (Bitmap c = RenderComposite())
            {
                if (ext == ".jpg" || ext == ".jpeg") c.Save(path, ImageFormat.Jpeg);
                else c.Save(path, ImageFormat.Png);
            }
            string side2 = Path.ChangeExtension(path, ".amitshot");
            if (layers.Count > 0) WriteShotFile(side2, img, layers, creator, createdAt);
            else { try { if (File.Exists(side2)) File.Delete(side2); } catch { } }
        }

        public void SetTitle(string t) { title.Text = t; }
        public void TestView(Point zoomAt, int wheelClicks, int panX, int panY)    // tests only
        {
            canvas.ZoomAt(zoomAt, wheelClicks * 120);
            if (panX != 0 || panY != 0) canvas.PanBy(panX, panY);
        }
        public float ZoomNow { get { return canvas.Zoom; } }
        public string StatusText { get { return status.Text; } }

        // Save: into Pictures\Show Amit, named after the title; saving again with the same title replaces that file
        public void DoSave()
        {
            CommitEditor();
            try
            {
                string dir = ShowAmitFolder();
                Directory.CreateDirectory(dir);
                string b = BaseName();
                string path = (lastPath != null && lastBase == b) ? lastPath : UniqueFilePath(dir, b, ".png");
                SaveImage(path);
                lastPath = path; lastBase = b; dirty = false; RefreshListSoon();
                bool onClip;
                using (Bitmap cb = RenderComposite()) onClip = CopyToClipboard(cb);
                status.Text = "Saved: " + path + (onClip ? "  |  on the clipboard (Ctrl+V)" : "");
                Log("Show Amit: saved " + path);
            }
            catch (Exception ex) { status.Text = "Could not save: " + ex.Message; Log("Show Amit: could not save (" + ex.Message + ")"); }
        }

        // ================================================================================================
        //  Layers (v1.18)
        // ================================================================================================
        // v1.32: the Show Amit button: save the shot, hand it to the Amit Live window (which posts it into the person's Ask Amit chat for today), and say so
        void DoSendToAmit()
        {
            try
            {
                if (BlankStart) { status.Text = "Nothing to send yet: press Screenshot, Open file, Mobile or Scanner first."; return; }
                if (ForBooks) { ReturnToBooks(); return; }
                lastViewPath = null;
                DoSaveView();     // the same save as the Save View button: exactly what is on screen, named after the title; the whole shot with its layers is saved too
                if (lastViewPath == null || !File.Exists(lastViewPath)) { status.Text = "Could not save the picture to send. Look at the message above, then try again."; return; }
                StringBuilder tx = new StringBuilder();
                foreach (ShotLayer L in layers)
                {
                    if (!L.Visible) continue;
                    foreach (LayerItem it in L.Items)
                        if (it.Kind == "text" && !String.IsNullOrEmpty(it.Text)) { if (tx.Length > 0) tx.Append(" | "); tx.Append(it.Text.Replace("\r", " ").Replace("\n", " ")); }
                }
                if (noteBox != null && phoneRow > 0)      // a phone photo: a new numbered Mobile chat, Amit primed with the photo and the person's note, and he greets out loud
                {
                    // v1.60: words still in flight are let in first, so a note said just before the button is not lost
                    if (SessionActive())
                    {
                        noteBox.Focus();
                        System.Threading.ManualResetEvent fin = new System.Threading.ManualResetEvent(false);
                        ThreadPool.QueueUserWorkItem(delegate { try { FinishDictationNow(); } catch { } fin.Set(); });
                        DateTime until = DateTime.UtcNow.AddSeconds(5);
                        while (!fin.WaitOne(30) && DateTime.UtcNow < until) Application.DoEvents();
                        Application.DoEvents();
                    }
                    SaveNote();
                    string theNote = noteBox.Text == null ? "" : noteBox.Text.Trim();
                    string r2 = SendShotToAmit(lastViewPath, title.Text, tx.ToString(), true, theNote);
                    if (r2.IndexOf("\"ok\":true") >= 0)
                    {
                        status.Text = "Sent to Amit. A new Mobile chat is opening in the Amit Helper window with your photo and note. It goes to Amit's team in your own chat.";
                        string hello = theNote.Length > 0
                            ? "Hi, this is uh-MEET. I have the photo from your phone, and your note. Let me look and answer you."
                            : "Hi, this is uh-MEET. I have the photo from your phone. What would you like to know about it?";
                        ThreadPool.QueueUserWorkItem(delegate { TalkSay(hello); });
                    }
                    else status.Text = "Could not send to Amit: " + r2;
                    return;
                }
                string asked = AskQuestion();
                string words = tx.ToString();
                if (asked.Length > 0) words = "Question: " + asked + (words.Length > 0 ? " | " + words : "");
                string res = SendShotToAmit(lastViewPath, title.Text, words, false, null, Origin);
                if (asked.Length > 0 && res.IndexOf("\"ok\":true") >= 0) { if (askBox.Focused) { askBox.Text = ""; askHintShown = false; } else ShowAskHint(); }
                bool sentOk = res.IndexOf("\"ok\":true") >= 0;
                status.Text = !sentOk ? "Could not send to Amit: " + res
                    : (Origin.Length > 0 ? (Origin == "amit-fill" ? "SENT to the form at " + DateTime.Now.ToString("h:mm:ss tt") + ". Go back to the page: Amit is reading it. You can press Return to form again." : "Sent. The picture is going back to the Ask Amit chat you came from: type your question there. It goes to Amit's team in your own chat.")
                                         : "Sent to Amit. The Amit Helper window is opening on your Ask Amit chat for today. It goes to Amit's team in your own chat.");
                // 2.89: after a send for a page's form, put the person back on that page: this window steps aside (Windows then gives the focus to the program behind it)
                if (Origin.Length > 0 && status.Text.StartsWith("SENT"))
                {
                    try { WindowState = FormWindowState.Minimized; } catch { }
                    IntPtr back = showAmitReturnHwnd;
                    if (back != IntPtr.Zero) ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(350); bool ok = FocusWindow(back); Log("Show Amit: focus returned to the page's window: " + ok); });
                }
            }
            catch (Exception ex) { status.Text = "Could not send to Amit: " + ex.Message; Log("Show Amit send: " + ex.Message); }
        }

        static string WhoAmI()
        {
            try { return Environment.UserName; } catch { return "unknown"; }
        }

        static RectangleF NormRect(PointF a, PointF b)
        {
            return new RectangleF(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        }

        static Pen MakePen(LayerItem it)
        {
            bool marker = it.Kind == "marker";
            Color c = marker ? Color.FromArgb(110, it.Col) : it.Col;
            Pen p = new Pen(c, marker ? Math.Max(it.W * 4f, 16f) : it.W);
            p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
            return p;
        }

        // draws one mark (in the picture's pixel space: the caller has set the zoom/placement)
        static void DrawItem(Graphics g, LayerItem it)
        {
            switch (it.Kind)
            {
                case "pen":
                case "marker":
                    using (Pen p = MakePen(it))
                    {
                        if (it.Pts.Count >= 2) g.DrawLines(p, it.Pts.ToArray());
                        else if (it.Pts.Count == 1)
                        {
                            float r = p.Width / 2f;
                            using (SolidBrush b = new SolidBrush(p.Color)) g.FillEllipse(b, it.Pts[0].X - r, it.Pts[0].Y - r, p.Width, p.Width);
                        }
                    }
                    break;
                case "line":
                    using (Pen p = MakePen(it)) g.DrawLine(p, it.A, it.B);
                    break;
                case "arrow":
                    using (Pen p = MakePen(it))
                    {
                        float ang = (float)Math.Atan2(it.B.Y - it.A.Y, it.B.X - it.A.X);
                        float hl = Math.Max(14f, it.W * 4.5f);
                        PointF h1 = new PointF(it.B.X - hl * (float)Math.Cos(ang - 0.5), it.B.Y - hl * (float)Math.Sin(ang - 0.5));
                        PointF h2 = new PointF(it.B.X - hl * (float)Math.Cos(ang + 0.5), it.B.Y - hl * (float)Math.Sin(ang + 0.5));
                        g.DrawLine(p, it.A, it.B); g.DrawLine(p, it.B, h1); g.DrawLine(p, it.B, h2);
                    }
                    break;
                case "box":
                    using (Pen p = MakePen(it))
                    {
                        RectangleF r = NormRect(it.A, it.B);
                        p.LineJoin = LineJoin.Miter;
                        g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
                    }
                    break;
                case "oval":
                    using (Pen p = MakePen(it))
                    {
                        RectangleF r = NormRect(it.A, it.B);
                        if (r.Width > 0 && r.Height > 0) g.DrawEllipse(p, r);
                    }
                    break;
                case "select":      // the area being dragged with Select (only while dragging; it is never kept as a mark)
                    using (Pen p = new Pen(Color.FromArgb(212, 175, 55), Math.Max(0.5f, it.W)))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(30, 212, 175, 55)))
                    {
                        p.DashStyle = DashStyle.Dash;
                        RectangleF r = NormRect(it.A, it.B);
                        g.FillRectangle(b, r); g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
                    }
                    break;
                case "text":
                    DrawTextMark(g, it);
                    break;
                case "image":
                    if (it.Img != null)
                    {
                        // v1.48: the image shows through a window (the box); the image keeps its own size and place inside it
                        EnsureBox(it);
                        GraphicsState gs = g.Save();
                        g.SetClip(new RectangleF(it.A.X, it.A.Y, it.B.X, it.B.Y));
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(it.Img, it.A.X + it.Pts[0].X, it.A.Y + it.Pts[0].Y, it.Img.Width * it.Scale, it.Img.Height * it.Scale);
                        g.Restore(gs);
                    }
                    break;
            }
        }

        // an image mark = a window (A = its top-left, B = its width and height) and the image inside it (Scale = its zoom, Pts[0] = where its
        // top-left sits relative to the window's). Older marks without a window get one the size of the image.
        static void EnsureBox(LayerItem it)
        {
            if (it.Kind != "image" || it.Img == null) return;
            if (it.B.X <= 0f || it.B.Y <= 0f) it.B = new PointF(it.Img.Width * it.Scale, it.Img.Height * it.Scale);
            if (it.Pts.Count == 0) it.Pts.Add(new PointF(0f, 0f));
        }

        // words in the mark's color with a thin white edge so they can be read on a dark or a light picture
        static void DrawTextMark(Graphics g, LayerItem it)
        {
            if (string.IsNullOrEmpty(it.Text)) return;
            using (Font f = MakeTextFont(it, 1f))
            {
                StringFormat sf = StringFormat.GenericTypographic;
                float x = it.A.X, y = it.A.Y;
                using (SolidBrush w = new SolidBrush(Color.White))
                {
                    g.DrawString(it.Text, f, w, x - 1, y, sf); g.DrawString(it.Text, f, w, x + 1, y, sf);
                    g.DrawString(it.Text, f, w, x, y - 1, sf); g.DrawString(it.Text, f, w, x, y + 1, sf);
                }
                using (SolidBrush c = new SolidBrush(it.Col)) g.DrawString(it.Text, f, c, x, y, sf);
            }
        }

        // every layer that is switched on, bottom to top (and the mark being drawn right now, if any)
        void PaintLayers(Graphics g)
        {
            foreach (ShotLayer L in layers)
            {
                if (!L.Visible) continue;
                foreach (LayerItem it in L.Items) DrawItem(g, it);
            }
            if (draft != null) DrawItem(g, draft);
            // the selected mark gets a dashed gold outline (only on screen: never in a saved picture)
            if (selItem != null && selLayer != null && selLayer.Visible && !canvas.Exporting)
            {
                float z = canvas.Zoom;
                using (Pen sp = new Pen(Color.FromArgb(212, 175, 55), 2f / z))
                {
                    sp.DashStyle = DashStyle.Dash;
                    RectangleF b = ItemBounds(selItem);
                    b.Inflate(3f / z, 3f / z);
                    g.DrawRectangle(sp, b.X, b.Y, b.Width, b.Height);
                }
                if (selItem.Kind == "image" && selItem.Img != null)      // the corner handles
                {
                    RectangleF ib = ItemBounds(selItem);
                    float hs = 9f / z;
                    PointF[] cs = new PointF[] { new PointF(ib.Left, ib.Top), new PointF(ib.Right, ib.Top), new PointF(ib.Right, ib.Bottom), new PointF(ib.Left, ib.Bottom) };
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(212, 175, 55)))
                    using (Pen hp = new Pen(Color.FromArgb(18, 20, 26), 1.5f / z))
                        foreach (PointF c in cs) { g.FillRectangle(hb, c.X - hs / 2f, c.Y - hs / 2f, hs, hs); g.DrawRectangle(hp, c.X - hs / 2f, c.Y - hs / 2f, hs, hs); }
                }
            }
        }

        // the picture with the layers that are switched on drawn into it, at its own size: what Save, Save As, the clipboard and Live Shots use
        public Bitmap RenderComposite()
        {
            Bitmap c = new Bitmap(img.Width, img.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(c))
            {
                g.DrawImage(img, 0, 0, img.Width, img.Height);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                foreach (ShotLayer L in layers)
                {
                    if (!L.Visible) continue;
                    foreach (LayerItem it in L.Items) DrawItem(g, it);
                }
            }
            return c;
        }

        void Touch(ShotLayer L)
        {
            L.LastBy = WhoAmI(); L.LastAt = DateTime.Now;
            dirty = true;
        }

        ShotLayer NewLayer(string type)
        {
            ShotLayer L = new ShotLayer();
            L.Type = type;
            int n = 1;
            foreach (ShotLayer o in layers) if (o.Type == type) n++;
            L.Name = (type == "text" ? "Text" : type == "draw" ? "Drawing" : "Image") + " " + n;
            L.Author = WhoAmI(); L.LastBy = L.Author;
            L.Created = DateTime.Now; L.LastAt = L.Created;
            layers.Add(L);
            active = L;
            RefreshLayerList();
            return L;
        }

        // the active layer has to be of the kind the tool makes: otherwise the top layer of that kind is used, or a new one is made
        void EnsureActive(string type)
        {
            if (active != null && active.Type == type) return;
            for (int i = layers.Count - 1; i >= 0; i--)
                if (layers[i].Type == type) { active = layers[i]; RefreshLayerList(); return; }
            NewLayer(type);
        }

        void AddItem(LayerItem it)
        {
            ShotLayer L = active;
            if (L == null) return;
            delItem = null; delLayer = null;     // a new mark: the "bring back" of an earlier deletion no longer applies
            L.Items.Add(it);
            if (turnUndo.Count > 0) turnUndo.Add(null);     // a newer mark is undone before an older rotate or flip
            Touch(L);
            canvas.Invalidate();
            ShowLayerInfo();
            UpdateThumb(); RaiseEditorsChanged();   // the other windows' lists show the picture as it is now
        }

        float PenWidth() { return Math.Max(3f, Math.Max(img.Width, img.Height) / 350f) * widthMul; }

        void UndoLast()
        {
            // a mark that was just deleted comes back first
            if (delItem != null && delLayer != null && (layers.Contains(delLayer) || delLayerGone))
            {
                ShotLayer L0 = delLayer;
                if (!layers.Contains(L0)) { layers.Insert(Math.Max(0, Math.Min(delLayerIdx, layers.Count)), L0); active = L0; delLayerGone = false; }
                L0.Items.Insert(Math.Max(0, Math.Min(delIndex, L0.Items.Count)), delItem);
                delItem = null; delLayer = null;
                Touch(L0);
                canvas.Invalidate(); ShowLayerInfo();
                UpdateThumb(); RaiseEditorsChanged();
                status.Text = "Brought the deleted mark back.";
                return;
            }
            if (turnUndo.Count > 0)
            {
                Action back = turnUndo[turnUndo.Count - 1]; turnUndo.RemoveAt(turnUndo.Count - 1);
                if (back != null) { back(); AfterTurn(); status.Text = "Undid the last rotate or flip."; return; }
            }
            ShotLayer L = (active != null && active.Items.Count > 0) ? active : null;
            if (L == null) { for (int i = layers.Count - 1; i >= 0; i--) if (layers[i].Items.Count > 0) { L = layers[i]; break; } }
            if (L == null) { status.Text = "Nothing to undo."; return; }
            LayerItem last = L.Items[L.Items.Count - 1];
            if (selItem == last) { selItem = null; selLayer = null; }
            L.Items.RemoveAt(L.Items.Count - 1);
            if (last.Img != null) last.Img.Dispose();
            if (L.Items.Count == 0) { layers.Remove(L); if (active == L) active = layers.Count > 0 ? layers[layers.Count - 1] : null; }
            Touch(L);
            canvas.Invalidate(); ShowLayerInfo();
            UpdateThumb(); RaiseEditorsChanged();
            status.Text = "Undid the last mark on \"" + L.Name + "\".";
        }

        // ----- the original picture can be picked, renamed and taken off. Taken off = the page goes white and the pixels are kept here to bring back -----
        string baseName = "Original picture";
        bool baseSel;
        List<ShotLayer> ticked = new List<ShotLayer>();   // several picked at once (Several, All or Ctrl+click)
        bool tickBase, pickSeveral;
        Button bSaveSel, bSeveral, bAll;
        int Ticks { get { return ticked.Count + (tickBase ? 1 : 0); } }
        bool AllPicked { get { return Ticks > 0 ? (tickBase && ticked.Count == layers.Count) : (baseSel && layers.Count == 0); } }

        void ClearTicks() { ticked.Clear(); tickBase = false; }

        void TickAll()
        {
            bool had = Ticks > 0 && AllPicked;
            ClearTicks(); ClearSelection(); active = null; baseSel = false;
            pickSeveral = !had;
            if (!had) { ticked.AddRange(layers); tickBase = true; }
            ShowLayerInfo();
        }

        // what is picked goes to a new Show Amit window; everything picked = this picture is saved
        void SaveSelected()
        {
            CommitEditor(); CommitRename();
            if (AllPicked) { DoSave(); return; }
            List<ShotLayer> pick = new List<ShotLayer>(); bool withBase = Ticks > 0 ? tickBase : baseSel;
            foreach (ShotLayer l in layers) if (Ticks > 0 ? ticked.Contains(l) : l == active) pick.Add(l);
            if (pick.Count == 0 && !withBase) { status.Text = "Pick something in the list first."; return; }
            try
            {
                string dir = ShowAmitFolder(); Directory.CreateDirectory(dir);
                string path = UniqueFilePath(dir, PickedTitle(pick, withBase), ".png");
                using (Bitmap ink = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(ink))
                    {
                        if (withBase) g.DrawImage(img, 0, 0, img.Width, img.Height);
                        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                        foreach (ShotLayer l in pick) foreach (LayerItem it in l.Items) DrawItem(g, it);
                    }
                    Rectangle r = withBase ? new Rectangle(0, 0, ink.Width, ink.Height) : InkBounds(ink);
                    if (r.Width < 1 || r.Height < 1) { status.Text = "There is nothing to see in what is picked."; return; }
                    int pad = withBase ? 0 : 24;
                    using (Bitmap made = new Bitmap(r.Width + pad * 2, r.Height + pad * 2, PixelFormat.Format24bppRgb))
                    {
                        using (Graphics g = Graphics.FromImage(made)) { g.Clear(Color.White); g.DrawImage(ink, new Rectangle(pad, pad, r.Width, r.Height), r, GraphicsUnit.Pixel); }
                        made.Save(path, ImageFormat.Png);
                    }
                }
                RefreshListSoon();
                OpenAnyFile(path, Origin);
                status.Text = "Saved what you picked and opened it in a new window: " + path;
                Log("Show Amit: saved a selection " + path);
            }
            catch (Exception ex) { status.Text = "Could not save: " + ex.Message; Log("Show Amit: could not save the selection (" + ex.Message + ")"); }
        }

        // one item picked: the new window is named after it; several: after this picture
        string PickedTitle(List<ShotLayer> pick, bool withBase)
        {
            string n = "";
            if (pick.Count == 1 && !withBase) n = pick[0].Name;
            else if (pick.Count == 0 && withBase && baseName != "Original picture") n = baseName;
            foreach (char c in Path.GetInvalidFileNameChars()) n = (n ?? "").Replace(c, '-');
            n = n.Trim().TrimEnd('.');
            if (n.Length > 80) n = n.Substring(0, 80).Trim();
            return n.Length > 0 ? n : BaseName() + " selection";
        }

        static Rectangle InkBounds(Bitmap b)
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int x0 = b.Width, y0 = b.Height, x1 = -1, y1 = -1;
            try
            {
                byte[] row = new byte[b.Width * 4];
                for (int y = 0; y < b.Height; y++)
                {
                    System.Runtime.InteropServices.Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), row, 0, row.Length);
                    for (int x = 0; x < b.Width; x++)
                        if (row[x * 4 + 3] > 8) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; y1 = y; }
                }
            }
            finally { b.UnlockBits(d); }
            return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
        }

        void RemovePicked()
        {
            if (MessageBox.Show(this, "Remove the " + Ticks + " picked items from the picture?", "Remove", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            bool b = tickBase; List<ShotLayer> gone = new List<ShotLayer>(ticked); ClearTicks();
            foreach (ShotLayer l in gone) { active = l; DeleteActiveLayer(); }
            active = null; ClearSelection();
            if (b && baseKept == null) ToggleOriginal(); else ShowLayerInfo();
        }

        Bitmap baseKept;
        void ToggleOriginal()
        {
            bool off = baseKept == null;
            try
            {
                if (off) baseKept = new Bitmap(img);
                using (Graphics g = Graphics.FromImage(img))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    if (off) g.Clear(Color.White);
                    else g.DrawImage(baseKept, new Rectangle(0, 0, img.Width, img.Height), new Rectangle(0, 0, baseKept.Width, baseKept.Height), GraphicsUnit.Pixel);
                }
                if (!off) { baseKept.Dispose(); baseKept = null; }
            }
            catch (Exception ex) { status.Text = "Could not do that: " + ex.Message; Log("Show Amit: original picture failed (" + ex.Message + ")"); return; }
            dirty = true; canvas.Invalidate(); ShowLayerInfo(); UpdateThumb(); RaiseEditorsChanged();
            status.Text = off ? "\"" + baseName + "\" is taken off. Press Bring back, or its eye, before closing if you want it in the saved shot." : "\"" + baseName + "\" is back.";
        }

        void DeleteActiveLayer()
        {
            if (active == null) return;
            ShotLayer L = active;
            if (selLayer == L) { selItem = null; selLayer = null; }
            if (delLayer == L) { delItem = null; delLayer = null; }
            foreach (LayerItem it in L.Items) if (it.Img != null) it.Img.Dispose();
            layers.Remove(L);
            active = layers.Count > 0 ? layers[layers.Count - 1] : null;
            dirty = true;
            RefreshLayerList(); canvas.Invalidate();
            UpdateThumb(); RaiseEditorsChanged();
            status.Text = "Deleted the layer \"" + L.Name + "\".";
        }

        // direction +1 = up (toward the top, drawn over the others), -1 = down
        void MoveActiveLayer(int direction)
        {
            if (active == null) return;
            int i = layers.IndexOf(active), j = i + direction;
            if (i < 0 || j < 0 || j >= layers.Count) return;
            ShotLayer t = layers[i]; layers[i] = layers[j]; layers[j] = t;
            dirty = true;
            RefreshLayerList(); canvas.Invalidate();
            UpdateThumb(); RaiseEditorsChanged();
        }

        void ShowLayerInfo()
        {
            if (layerInfo == null) return;
            if (active != null) { baseSel = false; ClearTicks(); }
            ticked.RemoveAll(delegate (ShotLayer l) { return !layers.Contains(l); });
            if (cards != null) { cards.Active = active; cards.BaseSelected = baseSel; cards.BaseName = baseName; cards.BaseOff = baseKept != null; cards.Ticked = ticked; cards.BaseTicked = tickBase; cards.Rebuild(); }
            if (inspector != null)
            {
                bool has = active != null || baseSel || Ticks > 0;
                if (bSeveral != null) bSeveral.ForeColor = pickSeveral ? Gold : Color.White;
                if (inspector.Visible != has) { inspector.Visible = has; LayoutRight(); }
                string nm = Ticks > 0 ? Ticks + " picked" : active != null ? active.Name : baseName;
                renameBox.ReadOnly = Ticks > 0;
                if (bSaveSel != null) bSaveSel.Text = AllPicked ? "Save all of this picture" : "Save picked to a new window";
                if (has && !renameBox.Focused && renameBox.Text != nm) renameBox.Text = nm;
                bFwd.Enabled = bBack.Enabled = active != null;
                bRemove.Text = Ticks == 0 && baseSel && baseKept != null ? "Bring back" : "Remove";
            }
            if (Ticks > 0) { layerInfo.Text = "Ctrl+click adds or takes away."; return; }
            if (active == null) { layerInfo.Text = baseSel ? "The first picture. Taken off, it leaves a white page." : ""; return; }
            layerInfo.Text = active.Items.Count + " mark(s). Made by " + active.Author + " on " + active.Created.ToString("g") + ".";
        }

        // the list on the right is drawn from the layers themselves
        void RefreshLayerList()
        {
            ShowLayerInfo();
        }

        Button SmallButton(string text, int x, int y, int w)
        {
            Button b = MakeButton(text, x, w, false);
            b.Location = new Point(x, y); b.Height = 28;
            return b;
        }

        // ================= the 2026-11-16 look: header with the other open shots, the "add to your picture" row, the "On this picture" list,
        // "Send to an app", and the Ask Amit bar. The drawing engine, the save and open code and the send-to-Amit path are not touched. =================
        Panel addbar, askpanel, inspector, appsPanel;
        LayerCards cards;
        ShotTabs tabs;
        TextBox renameBox, askBox;
        Label askIcon;
        Button bFile, bFwd, bBack, bRemove, bFine, bMedium, bBold, bAddPic, bPrint, bMobile, bScan, bClear;
        ContextMenuStrip fileMenu;
        float widthMul = 1f;
        bool askHintShown;
        const string AskHint = "Ask Amit about this picture...";
        static readonly Font BrandFont = new Font("Segoe UI", 11f, FontStyle.Bold);
        static readonly Font BrandSmall = new Font("Segoe UI", 8f);
        static readonly Font BrandA = new Font("Segoe UI", 15f, FontStyle.Bold);
        Bitmap brandBmp;      // the real Amit icon (amit_icon.ico), loaded once for this window
        int delLayerIdx = -1;
        bool delLayerGone;

        // the two bars are made before the window's controls are put together (so the docking order is right) and filled in later by BuildShell
        void BuildShellPanels()
        {
            addbar = new Panel(); addbar.Dock = DockStyle.Top; addbar.Height = 50; addbar.BackColor = Color.FromArgb(23, 26, 34);
            addbar.Paint += delegate (object s, PaintEventArgs pe) { using (Pen p = new Pen(Color.FromArgb(44, 48, 60))) pe.Graphics.DrawLine(p, 0, addbar.Height - 1, addbar.Width, addbar.Height - 1); };
            askpanel = new Panel(); askpanel.Dock = DockStyle.Bottom; askpanel.Height = 56; askpanel.BackColor = Dark;
            askpanel.Paint += delegate (object s, PaintEventArgs pe) { using (Pen p = new Pen(Color.FromArgb(44, 48, 60))) pe.Graphics.DrawLine(p, 0, 0, askpanel.Width, 0); };
        }

        void AddMenu(ContextMenuStrip m, string text, Action a)
        {
            ToolStripMenuItem mi = new ToolStripMenuItem(text);
            mi.ForeColor = Color.White;
            mi.Click += delegate { a(); };
            m.Items.Add(mi);
        }

        void SetPenColor(Color c)
        {
            if (selItem != null) ApplyColor(c); else penColor = c;
            if (bColor != null) { bColor.BackColor = penColor; bColor.ForeColor = (penColor.GetBrightness() > 0.6f) ? Dark : Color.White; }
        }

        void SetWidthMul(float m)
        {
            widthMul = m;
            Color on = Color.FromArgb(92, 80, 40), off = Color.FromArgb(40, 43, 52);
            bFine.BackColor = m < 0.9f ? on : off; bMedium.BackColor = (m >= 0.9f && m < 1.4f) ? on : off; bBold.BackColor = m >= 1.4f ? on : off;
        }

        string AskQuestion()
        {
            if (askBox == null || !askBox.Visible || askHintShown) return "";
            return askBox.Text.Trim();
        }

        void ShowAskHint()
        {
            askHintShown = true; askBox.Text = AskHint; askBox.ForeColor = Color.FromArgb(130, 134, 148);
        }

        void BuildShell(int w)
        {
            Color panelBg = Color.FromArgb(23, 26, 34);
            ShotTip tp = new ShotTip();

            // the old square buttons stay (their work is still done by the same code) but are not shown: the File menu, the tool row and the cards use them
            Button[] old = new Button[] { bText, bSave, bSaveView, bSaveAs, bFolder, bPics, bLayers, bOpenShot };
            foreach (Button ob in old) ob.Visible = false;
            foreach (Control c in top.Controls) { Label cl = c as Label; if (cl != null && cl.Text == "Title") cl.Visible = false; }

            // ---- header: name of the program, this shot's name, the other open shots, Retake, File ----
            if (iconPath != null && File.Exists(iconPath)) brandBmp = LoadIconBitmap(iconPath);
            Panel brand = new Panel(); brand.SetBounds(10, 4, 190, 40); brand.BackColor = Dark;
            brand.Paint += delegate (object s, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                if (brandBmp != null) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(brandBmp, new Rectangle(0, 2, 36, 36)); }
                else
                {
                    using (GraphicsPath gp = PillButton.RoundRect(new RectangleF(0, 3, 34, 34), 11f))
                    using (SolidBrush b = new SolidBrush(Gold)) g.FillPath(b, gp);
                    TextRenderer.DrawText(g, "A", BrandA, new Rectangle(0, 3, 34, 34), Color.FromArgb(26, 20, 5), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                TextRenderer.DrawText(g, "Show Amit", BrandFont, new Rectangle(42, 2, 148, 20), Color.White, TextFormatFlags.Left | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "Capture \u2192 Explain \u2192 Send", BrandSmall, new Rectangle(42, 22, 148, 16), Color.FromArgb(160, 164, 178), TextFormatFlags.Left | TextFormatFlags.NoPadding);
            };
            top.Controls.Add(brand);
            title.Location = new Point(212, 12); title.Width = 230; title.Font = new Font("Segoe UI", 10f);
            title.BackColor = Color.FromArgb(34, 37, 46); title.ForeColor = Color.White; title.BorderStyle = BorderStyle.FixedSingle;
            tp.SetToolTip(title, "The name of this shot. It is also the file name when you save.");
            tabs = new ShotTabs(); tabs.SetBounds(456, 6, Math.Max(60, w - 456 - 236), 36); tabs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            tabs.Clicked += delegate (object o) { ShowAmitForm f = o as ShowAmitForm; if (f != null) f.BringFront(); };
            tp.SetToolTip(tabs, "The other Show Amit windows that are open right now. Click one to go to it.");
            top.Controls.Add(tabs);
            bRecap.Text = "Retake"; bRecap.SetBounds(w - 228, 9, 100, 30); bRecap.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            bFile = MakeButton("File  \u25BE", w - 120, 108, false); bFile.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            top.Controls.Add(bFile);

            fileMenu = new ContextMenuStrip();
            fileMenu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors());
            fileMenu.BackColor = Color.FromArgb(30, 33, 42); fileMenu.ForeColor = Color.White; fileMenu.Font = new Font("Segoe UI", 10f); fileMenu.ShowImageMargin = false;
            AddMenu(fileMenu, "Save and copy to the clipboard", delegate { DoSave(); });
            AddMenu(fileMenu, "Save what I see now", delegate { DoSaveView(); });
            AddMenu(fileMenu, "Save As...", delegate { DoSaveAs(); });
            AddMenu(fileMenu, "Print...", delegate { DoPrint(); });
            fileMenu.Items.Add(new ToolStripSeparator());
            AddMenu(fileMenu, "Open a saved shot or picture...", delegate { DoOpenShot(); });
            AddMenu(fileMenu, "Add a picture from a file...", delegate { AddImageFromFile(); });
            AddMenu(fileMenu, "Recent pictures", delegate { ToggleSide(); });
            AddMenu(fileMenu, "Open the Show Amit folder", delegate { DoOpenFolder(); });
            bFile.Click += delegate { fileMenu.Show(bFile, new Point(0, bFile.Height + 2)); };
            tp.SetToolTip(bFile, "Save, Save As, open a saved shot, recent pictures, the Show Amit folder");
            tp.SetToolTip(bRecap, "Throw this picture away and choose a new area of the screen");

            // ---- the row "ADD TO YOUR PICTURE": small tools, colors, line width, undo, Add capture, zoom ----
            Label al = new Label(); al.Text = "ADD TO" + Environment.NewLine + "YOUR PICTURE"; al.ForeColor = Gold; al.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold); al.SetBounds(12, 8, 100, 34);
            addbar.Controls.Add(al);
            string[] ids = new string[] { "move", "text", "pen", "marker", "arrow", "box", "line", "oval" };
            string[] gl = new string[] { "\u2196", "T", "\u270E", "\u25AC", "\u2197", "\u25AD", "\u2571", "\u25EF" };
            string[] tt = new string[] { "Select: click anything you added to move it. Drag the background to move the picture.", "Words: type on the picture", "Pen: draw freehand", "Marker: make an area stand out", "Arrow: point at something", "Box: frame something", "Line", "Oval: circle something" };
            int x = 116;
            for (int i = 0; i < ids.Length; i++)
            {
                PillButton tb = new PillButton(); tb.Radius = 12; tb.Text = gl[i]; tb.ForeColor = Color.White; tb.BackColor = Color.FromArgb(40, 43, 52);
                tb.Font = ids[i] == "text" ? new Font("Georgia", 12f, FontStyle.Bold) : new Font("Segoe UI Symbol", 12f);
                tb.SetBounds(x, 8, 34, 34); x += 36;
                string id = ids[i];
                tb.Click += delegate { SetTool(id == "text" ? (curTool == "text" ? "move" : "text") : id); };
                toolBtns[id] = tb; tp.SetToolTip(tb, tt[i]); addbar.Controls.Add(tb);
            }
            x += 6; Panel sep1 = new Panel(); sep1.SetBounds(x, 13, 1, 24); sep1.BackColor = Color.FromArgb(50, 54, 66); addbar.Controls.Add(sep1); x += 10;
            Color[] cs = new Color[] { Color.FromArgb(229, 57, 53), Color.FromArgb(212, 175, 55), Color.FromArgb(43, 123, 255), Color.FromArgb(47, 168, 79), Color.FromArgb(17, 17, 17) };
            for (int i = 0; i < cs.Length; i++)
            {
                PillButton dot = new PillButton(); dot.Radius = 11; dot.BackColor = cs[i]; dot.Text = ""; dot.SetBounds(x, 14, 22, 22); x += 24;
                Color cc = cs[i]; dot.Click += delegate { SetPenColor(cc); };
                tp.SetToolTip(dot, "Color"); addbar.Controls.Add(dot);
            }
            bColor = new PillButton(); ((PillButton)bColor).Radius = 13; bColor.Text = "\u2026"; bColor.BackColor = penColor; bColor.ForeColor = Color.White; bColor.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            bColor.SetBounds(x, 12, 26, 26); x += 30;
            bColor.Click += delegate
            {
                using (ColorDialog cd = new ColorDialog())
                {
                    cd.Color = penColor; cd.FullOpen = true;
                    if (cd.ShowDialog(this) == DialogResult.OK) SetPenColor(cd.Color);
                }
            };
            tp.SetToolTip(bColor, "More colors. The color of the next marks, or of the mark that is selected."); addbar.Controls.Add(bColor);
            x += 4; Panel sep2 = new Panel(); sep2.SetBounds(x, 13, 1, 24); sep2.BackColor = Color.FromArgb(50, 54, 66); addbar.Controls.Add(sep2); x += 10;
            bFine = MakeButton("Fine", x, 46, false); bFine.SetBounds(x, 12, 46, 26); x += 49;
            bMedium = MakeButton("Medium", x, 54, false); bMedium.SetBounds(x, 12, 54, 26); x += 57;
            bBold = MakeButton("Bold", x, 42, false); bBold.SetBounds(x, 12, 42, 26); x += 48;
            foreach (Button wb in new Button[] { bFine, bMedium, bBold }) { wb.Font = new Font("Segoe UI", 8.5f); addbar.Controls.Add(wb); }
            bFine.Click += delegate { SetWidthMul(0.6f); }; bMedium.Click += delegate { SetWidthMul(1f); }; bBold.Click += delegate { SetWidthMul(1.8f); };
            tp.SetToolTip(bFine, "Thin lines"); tp.SetToolTip(bMedium, "Normal lines"); tp.SetToolTip(bBold, "Thick lines");
            SetWidthMul(1f);
            Panel sep3 = new Panel(); sep3.SetBounds(x, 13, 1, 24); sep3.BackColor = Color.FromArgb(50, 54, 66); addbar.Controls.Add(sep3); x += 10;
            PillButton un = new PillButton(); un.Radius = 12; un.Text = "Undo"; un.Font = new Font("Segoe UI", 9f); un.ForeColor = Color.White; un.BackColor = Color.FromArgb(40, 43, 52); un.SetBounds(x, 8, 52, 34);
            un.Click += delegate { UndoLast(); }; bUndo = un; tp.SetToolTip(un, "Undo the last thing you added (Ctrl+Z)"); addbar.Controls.Add(un);
            PillButton pr = new PillButton(); pr.Radius = 12; pr.Text = "Print"; pr.Font = new Font("Segoe UI", 9f); pr.ForeColor = Color.White; pr.BackColor = Color.FromArgb(40, 43, 52);
            pr.Image = PrinterGlyph(); pr.Padding = new Padding(2, 0, 0, 0); pr.SetBounds(un.Right + 4, 8, 66, 34);
            pr.Click += delegate { DoPrint(); }; bPrint = pr;
            tp.SetToolTip(pr, "Print: opens the Amit print preview. Choose this window, select an area, or the whole screen; nothing prints until you press Print there. (Ctrl+P)");
            addbar.Controls.Add(pr);
            int tx = pr.Right + 7; Panel sep4 = new Panel(); sep4.SetBounds(tx, 13, 1, 24); sep4.BackColor = Color.FromArgb(50, 54, 66); addbar.Controls.Add(sep4); tx += 8;
            string[] turns = new string[] { "left", "right", "across", "down", "select" };
            string[] turnTips = new string[] { "Rotate left: the selected item, or the whole picture when nothing is selected", "Rotate right: the selected item, or the whole picture when nothing is selected", "Flip left to right: the selected item, or the whole picture when nothing is selected", "Flip upside down: the selected item, or the whole picture when nothing is selected", "Select an area: drag a box on the picture; it becomes its own item on the right" };
            for (int i = 0; i < turns.Length; i++)
            {
                PillButton tb = new PillButton(); tb.Radius = 12; tb.Text = ""; tb.BackColor = Color.FromArgb(40, 43, 52); tb.Padding = new Padding(5, 0, 0, 0); tb.Image = ToolGlyph(turns[i], Color.White);
                tb.SetBounds(tx, 8, 34, 34); tx += 36;
                string how = turns[i];
                if (how == "select") { toolBtns["select"] = tb; tb.Click += delegate { SetTool(curTool == "select" ? "move" : "select"); }; }
                else tb.Click += delegate { DoTurn(how); };
                tp.SetToolTip(tb, turnTips[i]); addbar.Controls.Add(tb);
            }

            // on the right: Open file, Screenshot, Mobile, Scanner (2.93); the zoom buttons that used to sit in the top bar move onto the picture
            top.Controls.Remove(bCapture); top.Controls.Remove(bZoomOut); top.Controls.Remove(zoomLbl); top.Controls.Remove(bZoomIn); top.Controls.Remove(bZoom100);
            bAddPic = MakeButton("Open file", 0, 112, false);
            bMobile = MakeButton("Mobile", 0, 98, false);
            bScan = MakeButton("Scanner", 0, 102, false);
            bCapture.Text = "Screenshot";
            bAddPic.Image = AddGlyph("file"); bCapture.Image = AddGlyph("shot"); bMobile.Image = AddGlyph("mobile"); bScan.Image = AddGlyph("scan");
            foreach (Button ab in new Button[] { bAddPic, bCapture, bMobile, bScan })
            {
                ab.BackColor = Color.FromArgb(58, 50, 26); ab.ForeColor = Color.FromArgb(241, 213, 138); ab.Padding = new Padding(0);
                ab.Anchor = AnchorStyles.Top | AnchorStyles.Left; top.Controls.Add(ab);
            }
            bAddPic.Click += delegate { if (BlankStart) DoOpenShot(); else AddImageFromFile(); };
            bMobile.Click += delegate { DoMobilePhoto(); };
            bScan.Click += delegate { DoScanPage(); };
            tp.SetToolTip(bAddPic, "Open file: add a picture from a file onto this picture. It opens in your Show Amit pictures folder. You can also drag pictures from File Explorer onto this window.");
            tp.SetToolTip(bCapture, "Screenshot: take the screen and add it to this picture. The editor steps aside so you can show the screen you want.");
            tp.SetToolTip(bMobile, "Mobile: bring in the newest photo you sent from your phone (Amit Mobile, Send to computer).");
            tp.SetToolTip(bScan, "Scanner: scan a page on the scanner connected to this computer and bring it in.");
            bClear = MakeButton("Clear", w - 320, 84, false); bClear.SetBounds(w - 320, 9, 84, 30); bClear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            bClear.Click += delegate { DoClear(); };
            tp.SetToolTip(bClear, "Clear: empty this window. The picture and everything on it are removed; it asks you first.");
            top.Controls.Add(bClear);
            tabs.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            top.Resize += delegate { LayoutAddButtons(); };
            LayoutAddButtons();
            Shown += delegate { BeginInvoke(new Action(FitPicture)); };      // every new picture, however it arrived, is shown whole
            // the zoom buttons float at the bottom left of the picture
            Panel zp = new Panel(); zp.Size = new Size(230, 34); zp.BackColor = Dark;
            bZoomOut.SetBounds(4, 2, 34, 30); zoomLbl.SetBounds(40, 2, 52, 30); bZoomIn.SetBounds(94, 2, 34, 30); bZoom100.SetBounds(132, 2, 54, 30);
            bZoomOut.Anchor = bZoomIn.Anchor = bZoom100.Anchor = zoomLbl.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            zp.Controls.Add(bZoomOut); zp.Controls.Add(zoomLbl); zp.Controls.Add(bZoomIn); zp.Controls.Add(bZoom100);
            PillButton bFull = new PillButton(); bFull.Radius = 15; bFull.Text = ""; bFull.BackColor = Color.FromArgb(40, 43, 52); bFull.Padding = new Padding(5, 0, 0, 0); bFull.Image = ToolGlyph("full", Color.White);
            bFull.SetBounds(192, 2, 34, 30);
            bFull.Click += delegate { FillScreen(); };
            tp.SetToolTip(bFull, "Full screen: maximize this window and scale the picture so all of it fills the screen");
            zp.Controls.Add(bFull);
            canvas.Controls.Add(zp); zp.BringToFront();
            canvas.Resize += delegate { zp.Location = new Point(10, Math.Max(10, canvas.Height - zp.Height - 46)); };
            zp.Location = new Point(10, Math.Max(10, canvas.Height - zp.Height - 46));
            // pictures dragged from File Explorer onto the editor
            AllowDrop = true; canvas.AllowDrop = true;
            DragEventHandler dEnter = delegate (object ds, DragEventArgs de) { de.Effect = de.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; };
            DragEventHandler dDrop = delegate (object ds, DragEventArgs de) { DropFiles(de.Data.GetData(DataFormats.FileDrop) as string[]); };
            DragEnter += dEnter; DragDrop += dDrop; canvas.DragEnter += dEnter; canvas.DragDrop += dDrop;

            // ---- the bar at the bottom: ask Amit about this picture ----
            askIcon = new Label(); askIcon.Text = "\u2728"; askIcon.Font = new Font("Segoe UI Symbol", 14f); askIcon.ForeColor = Color.FromArgb(241, 213, 138); askIcon.SetBounds(14, 14, 34, 28);
            askBox = new TextBox(); askBox.SetBounds(50, 14, w - 50 - 158 - 188, 28); askBox.Font = new Font("Segoe UI", 11f); askBox.BorderStyle = BorderStyle.FixedSingle;
            askBox.BackColor = Color.FromArgb(27, 30, 38); askBox.ForeColor = Color.White; askBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            ShowAskHint();
            askBox.GotFocus += delegate { if (askHintShown) { askHintShown = false; askBox.Text = ""; askBox.ForeColor = Color.White; } };
            askBox.LostFocus += delegate { if (askBox.Text.Trim().Length == 0) ShowAskHint(); };
            askBox.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; DoSendToAmit(); } };
            top.Controls.Remove(bAmit);
            bAmit.Text = "Ask Amit"; bAmit.SetBounds(w - 14 - 176 - 12 - 128, 10, 128, 36); bAmit.Anchor = AnchorStyles.Top | AnchorStyles.Right; ((PillButton)bAmit).Radius = 18;
            askpanel.Controls.Add(askIcon); askpanel.Controls.Add(askBox); askpanel.Controls.Add(bAmit);
            bSendForm = MakeButton("Return to form", 0, 150, true); bSendForm.SetBounds(w - 14 - 176 - 12 - 128 - 12 - 150, 10, 150, 36); bSendForm.Anchor = AnchorStyles.Top | AnchorStyles.Right; ((PillButton)bSendForm).Radius = 18; bSendForm.Visible = false;
            bSendForm.Click += delegate { DoSendToAmit(); };
            askpanel.Controls.Add(bSendForm);
            Button bCopyClose = MakeButton("Copy && Close", 0, 176, true); bCopyClose.SetBounds(w - 14 - 176, 6, 176, 44); bCopyClose.Anchor = AnchorStyles.Top | AnchorStyles.Right; ((PillButton)bCopyClose).Radius = 22;
            bCopyClose.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            bCopyClose.Click += delegate { DoCopyAndClose(); };
            tp.SetToolTip(bCopyClose, "Copy what you see now to the clipboard and close. A right-click on the picture does the same.");
            askpanel.Controls.Add(bCopyClose);
            canvas.RightClicked = delegate { BeginInvoke((MethodInvoker)delegate { DoCopyAndClose(); }); };

            RefreshTabs();
            status.Text = "Copy & Close (or right-click the picture) copies what you see. Mark it with the tools above, or ask Amit below. Wheel zooms, drag moves, Ctrl+0 resets.";
        }

        // the other open shots, as tabs
        void RefreshTabs()
        {
            if (tabs == null) return;
            List<string> names = new List<string>(); List<object> tg = new List<object>();
            List<ShowAmitForm> snap;
            lock (editorsLock) { snap = new List<ShowAmitForm>(openEditors); }
            foreach (ShowAmitForm f in snap) { if (f == this || f.IsDisposed) continue; names.Add(f.displayName); tg.Add(f); }
            tabs.SetItems(names, tg);
        }

        // each new mark is its own item in "On this picture": Pen 1, Arrow 2, Words 1 ...
        void NewMarkLayer(string type, string tool)
        {
            string word = tool == "text" ? "Words" : tool == "pen" ? "Pen" : tool == "marker" ? "Marker" : tool == "line" ? "Line" : tool == "arrow" ? "Arrow" : tool == "box" ? "Box" : tool == "oval" ? "Oval" : "Drawing";
            ShotLayer L = NewLayer(type);
            int n = 1;
            foreach (ShotLayer o in layers) if (o != L && o.Name != null && o.Name.StartsWith(word + " ")) n++;
            L.Name = word + " " + n;
            ShowLayerInfo();
        }

        void CommitRename()
        {
            if (renameBox == null || Ticks > 0 || (active == null && !baseSel)) return;
            if (active == null)
            {
                string b = renameBox.Text.Trim();
                if (b.Length == 0) renameBox.Text = baseName; else if (b != baseName) { baseName = b; ShowLayerInfo(); }
                return;
            }
            string t = renameBox.Text.Trim();
            if (t.Length == 0 || t == active.Name) { renameBox.Text = active.Name; return; }
            active.Name = t; Touch(active);
            ShowLayerInfo();
        }

        void LayoutRight()
        {
            if (lpanel == null || cards == null) return;
            int H = lpanel.ClientSize.Height;
            int appsH = 220;
            appsPanel.SetBounds(0, H - appsH, 300, appsH);
            int inspH = inspector.Visible ? 128 : 0;
            inspector.SetBounds(0, H - appsH - inspH, 300, 128);
            cards.SetBounds(8, 82, 284, Math.Max(60, H - appsH - inspH - 82 - 6));
        }

        void BuildLayerPanel()
        {
            Color panelBg = Color.FromArgb(23, 26, 34);
            ShotTip lt = new ShotTip();
            lpanel = new Panel(); lpanel.Dock = DockStyle.Right; lpanel.Width = 300; lpanel.BackColor = panelBg; lopen = true;
            lpanel.Paint += delegate (object s, PaintEventArgs pe) { using (Pen p = new Pen(Color.FromArgb(44, 48, 60))) pe.Graphics.DrawLine(p, 0, 0, 0, lpanel.Height); };

            Label lh = new Label(); lh.Text = "On this picture"; lh.ForeColor = Gold; lh.Font = new Font("Segoe UI", 11f, FontStyle.Bold); lh.AutoSize = true; lh.Location = new Point(12, 10);
            Label ls = new Label(); ls.Text = "Everything you add sits on top of your original. Move, hide or remove it any time.";
            ls.ForeColor = Color.FromArgb(150, 154, 168); ls.Font = new Font("Segoe UI", 8.5f); ls.SetBounds(12, 36, 278, 40);
            bSeveral = SmallButton("Several", 166, 8, 62); bAll = SmallButton("All", 232, 8, 56);
            bSeveral.Font = bAll.Font = new Font("Segoe UI", 8.5f);
            bSeveral.Click += delegate { pickSeveral = !pickSeveral; if (!pickSeveral) ClearTicks(); else if (active != null) { ticked.Add(active); active = null; ClearSelection(); } else if (baseSel) { tickBase = true; baseSel = false; } ShowLayerInfo(); };
            bAll.Click += delegate { TickAll(); };
            lt.SetToolTip(bSeveral, "Pick more than one: each click adds or takes away"); lt.SetToolTip(bAll, "Pick everything on this picture");
            cards = new LayerCards(); cards.Layers = layers;
            cards.Picked += delegate (ShotLayer L)
            {
                CommitRename(); canvas.Focus();
                if (pickSeveral || (ModifierKeys & Keys.Control) != 0)
                {
                    if (Ticks == 0) { if (active != null && active != L) ticked.Add(active); else if (baseSel && L != null) tickBase = true; }
                    if (L == null) tickBase = !tickBase; else if (!ticked.Remove(L)) ticked.Add(L);
                    ClearSelection(); active = null; baseSel = false; ShowLayerInfo(); return;
                }
                ClearTicks();
                if (L == null) { ClearSelection(); active = null; baseSel = true; ShowLayerInfo(); return; }
                baseSel = false; active = L; ShowLayerInfo();
                if (L.Visible && L.Items.Count > 0) SetSelection(L.Items[L.Items.Count - 1], L);
            };
            cards.Opened += delegate (ShotLayer L)
            {
                if (Ticks > 0) return;
                if (L != null && IsReceiptItem(L.Name)) OpenReceipt(L);
                else { renameBox.Focus(); renameBox.SelectAll(); }   // double-click renames
            };
            cards.EyeClicked += delegate (ShotLayer L)
            {
                if (L == null) { ToggleOriginal(); return; }
                L.Visible = !L.Visible; Touch(L);
                canvas.Invalidate(); cards.Rebuild();
                UpdateThumb(); RaiseEditorsChanged();
                status.Text = "\"" + L.Name + "\" is " + (L.Visible ? "shown." : "hidden. Click the eye again to bring it back.");
            };

            inspector = new Panel(); inspector.BackColor = panelBg; inspector.Visible = false;
            inspector.Paint += delegate (object s, PaintEventArgs pe) { using (Pen p = new Pen(Color.FromArgb(44, 48, 60))) pe.Graphics.DrawLine(p, 10, 0, 290, 0); };
            renameBox = new TextBox(); renameBox.SetBounds(12, 10, 276, 24); renameBox.Font = new Font("Segoe UI", 10f); renameBox.BorderStyle = BorderStyle.FixedSingle;
            renameBox.BackColor = Color.FromArgb(27, 30, 38); renameBox.ForeColor = Color.White;
            renameBox.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CommitRename(); canvas.Focus(); } };
            renameBox.Leave += delegate { CommitRename(); };
            bFwd = SmallButton("Bring forward", 12, 40, 96); bBack = SmallButton("Send back", 112, 40, 84); bRemove = SmallButton("Remove", 200, 40, 88);
            bFwd.Font = bBack.Font = bRemove.Font = new Font("Segoe UI", 8.5f);
            bFwd.Click += delegate { MoveActiveLayer(1); }; bBack.Click += delegate { MoveActiveLayer(-1); }; bRemove.Click += delegate { if (Ticks > 0) RemovePicked(); else if (active == null && baseSel) ToggleOriginal(); else DeleteActiveLayer(); };
            layerInfo = new Label(); layerInfo.SetBounds(12, 104, 276, 20); layerInfo.ForeColor = Color.FromArgb(150, 154, 168); layerInfo.Font = new Font("Segoe UI", 8f); layerInfo.AutoEllipsis = true;
            lt.SetToolTip(renameBox, "Rename this item"); lt.SetToolTip(bFwd, "Put it in front of the item above it"); lt.SetToolTip(bBack, "Put it behind the item below it"); lt.SetToolTip(bRemove, "Take this item off the picture");
            inspector.Controls.Add(renameBox); inspector.Controls.Add(bFwd); inspector.Controls.Add(bBack); inspector.Controls.Add(bRemove); inspector.Controls.Add(layerInfo);
            bSaveSel = SmallButton("Save picked to a new window", 12, 74, 276); bSaveSel.Font = new Font("Segoe UI", 8.5f); bSaveSel.ForeColor = Gold;
            bSaveSel.Click += delegate { SaveSelected(); };
            lt.SetToolTip(bSaveSel, "Only what is picked opens in a new Show Amit window. With everything picked, this picture is saved.");
            inspector.Controls.Add(bSaveSel);

            appsPanel = new Panel(); appsPanel.BackColor = panelBg;
            appsPanel.Paint += delegate (object s, PaintEventArgs pe) { using (Pen p = new Pen(Color.FromArgb(44, 48, 60))) pe.Graphics.DrawLine(p, 0, 0, 300, 0); };
            Label ah = new Label(); ah.Text = "Send to an app"; ah.ForeColor = Gold; ah.Font = new Font("Segoe UI", 11f, FontStyle.Bold); ah.AutoSize = true; ah.Location = new Point(12, 6);
            Label asub = new Label(); asub.Text = "New Amit apps get a button here by themselves."; asub.ForeColor = Color.FromArgb(150, 154, 168); asub.Font = new Font("Segoe UI", 8.5f); asub.SetBounds(12, 30, 278, 16);
            appsPanel.Controls.Add(ah); appsPanel.Controls.Add(asub);
            string[] appNames = new string[] { "Receipts", "Contracts", "Job site photos", "Quotes" };
            for (int i = 0; i < appNames.Length; i++)
            {
                string nm = appNames[i];
                Button ab = MakeButton(nm == "Receipts" ? "Receipts" + Environment.NewLine + "read this page" : nm + Environment.NewLine + "coming soon", 0, 136, false);
                ab.SetBounds(10 + (i % 2) * 144, 52 + (i / 2) * 44, 136, 40);
                ab.Font = new Font("Segoe UI", 8.5f); ab.ForeColor = Color.FromArgb(200, 204, 216);
                if (nm == "Receipts") { ab.ForeColor = Gold; Button rb = ab; ab.Click += delegate { DoReceipts(rb); }; }
                else ab.Click += delegate { status.Text = nm + " is not built yet. When it is, this button will send the picture straight to it."; };
                appsPanel.Controls.Add(ab);
            }
            // 3.22: front and back (or several pages) of ONE bill, read together
            Button one = MakeButton("One bill  -  front and back, or several pages", 0, 280, false); one.SetBounds(10, 142, 280, 32);
            one.Font = new Font("Segoe UI", 8.5f); one.ForeColor = Gold; one.Click += delegate { DoReceipts(one, true); };
            lt.SetToolTip(one, "Everything on this page is one bill. Add the back or the next page with Scanner, Open file or Mobile, then press this.");
            appsPanel.Controls.Add(one);
            Button aa = MakeButton("+  Add an app", 0, 280, false); aa.SetBounds(10, 178, 280, 32);
            aa.Click += delegate { status.Text = "Your Amit apps will get a button here by themselves once they are built. There is nothing to set up."; };
            appsPanel.Controls.Add(aa);

            lpanel.Controls.Add(bSeveral); lpanel.Controls.Add(bAll); lpanel.Controls.Add(lh); lpanel.Controls.Add(ls); lpanel.Controls.Add(cards); lpanel.Controls.Add(inspector); lpanel.Controls.Add(appsPanel);
            lpanel.Resize += delegate { LayoutRight(); };
            LayoutRight();
            SetToolButtons();
        }

        void ToggleLayers()
        {
            lopen = !lopen;
            lpanel.Visible = lopen;
            bLayers.BackColor = lopen ? Gold : Color.FromArgb(40, 43, 52);
            bLayers.ForeColor = lopen ? Dark : Color.White;
            // the window grows by the width of the panel when there is room (to the right, else to the left) so the picture keeps its size
            if (lopen)
            {
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                if (WindowState == FormWindowState.Normal)
                {
                    if (Right + 300 <= wa.Right) { Width += 300; lwidened = 1; }
                    else if (Left - 300 >= wa.Left) { Left -= 300; Width += 300; lwidened = 2; }
                }
                RefreshLayerList();
            }
            else
            {
                if (lwidened == 1) Width -= 300;
                else if (lwidened == 2) { Left += 300; Width -= 300; }
                lwidened = 0;
            }
        }

        void SetToolButtons()
        {
            if (toolBtns.ContainsKey("select")) toolBtns["select"].Image = ToolGlyph("select", curTool == "select" ? Dark : Color.White);
            foreach (KeyValuePair<string, Button> kv in toolBtns)
            {
                bool on = kv.Key == curTool;
                kv.Value.BackColor = on ? Gold : Color.FromArgb(40, 43, 52);
                kv.Value.ForeColor = on ? Dark : Color.White;
            }
            bText.BackColor = curTool == "text" ? Gold : Color.FromArgb(40, 43, 52);
            bText.ForeColor = curTool == "text" ? Dark : Color.White;
        }

        void SetTool(string t)
        {
            CommitEditor();
            if (t != "move") ClearSelection();
            curTool = t; textMode = (t == "text"); canvas.Mode = t;
            SetToolButtons();
            canvas.BaseCursor = t == "move" ? Cursors.Default : (t == "text" ? Cursors.IBeam : Cursors.Cross);
            canvas.Cursor = canvas.BaseCursor;
            if (t == "select") status.Text = "Select: drag a box over the area you want. It becomes its own item in the list on the right.";
            else if (t == "move") status.Text = "Move: hold the left button and drag to move the picture; the mouse wheel zooms.";
            else if (t == "text") status.Text = "Text: click where the words should start, type, press Enter. They become a new item in the list on the right.";
            else if (t == "image") status.Text = "Image: click the picture where the image's top-left corner should go.";
            else status.Text = "Drawing (" + t + "): drag on the picture. Hold Ctrl and drag to move the picture. Ctrl+Z undoes.";
        }

        // ---- the tools that draw ----
        void OnToolDown(PointF p)
        {
            if (!canvas.IsDrawTool()) return;
            CommitEditor();
            LayerItem it = new LayerItem();
            it.Kind = curTool; it.Col = penColor; it.W = curTool == "select" ? 2f / canvas.Zoom : PenWidth();
            it.A = p; it.B = p; it.Pts.Add(p);
            draft = it;
            canvas.Invalidate();
        }

        void OnToolMove(PointF p)
        {
            if (draft == null) return;
            if (draft.Kind == "pen" || draft.Kind == "marker")
            {
                PointF last = draft.Pts[draft.Pts.Count - 1];
                float dx = p.X - last.X, dy = p.Y - last.Y;
                if (dx * dx + dy * dy < 2f) return;
                draft.Pts.Add(p);
            }
            else draft.B = p;
            canvas.Invalidate();
        }

        void OnToolUp(PointF p)
        {
            LayerItem it = draft;
            if (it == null) return;
            draft = null;
            if (it.Kind == "select") { it.B = p; MakeSelection(NormRect(it.A, it.B)); return; }
            if (it.Kind == "pen" || it.Kind == "marker") { if (it.Pts.Count < 2) it.Pts.Add(new PointF(p.X + 0.1f, p.Y)); }
            else
            {
                it.B = p;
                float dx = it.B.X - it.A.X, dy = it.B.Y - it.A.Y;
                if (dx * dx + dy * dy < 9f) { canvas.Invalidate(); return; }   // a click, not a drag: nothing is drawn
            }
            NewMarkLayer("draw", it.Kind);
            AddItem(it);
        }

        // ---- the picture fits the window (2.97): too big for it -> the window is maximized first, then the view is shrunk until all of it shows
        void FitPicture()
        {
            try
            {
                if (IsDisposed || canvas == null || BlankStart || WindowState == FormWindowState.Minimized) return;
                if (canvas.Overflows() && WindowState != FormWindowState.Maximized) { WindowState = FormWindowState.Maximized; PerformLayout(); }
                canvas.FitView();
            }
            catch (Exception ex) { Log("Show Amit: could not fit the picture (" + ex.Message + ")"); }
        }

        void FillScreen()
        {
            try
            {
                CommitEditor();
                if (WindowState != FormWindowState.Maximized) { WindowState = FormWindowState.Maximized; PerformLayout(); }
                canvas.FitView(!BlankStart);
            }
            catch (Exception ex) { status.Text = "Could not fill the screen: " + ex.Message; }
        }

        // ---- Receipts (2.95): cut the page into one picture per receipt, read them all in one question, show a checked list ----
        // Finding the pieces of paper needs no AI: print is dark, the paper around it is light, and separate receipts have a clear gap between them.
        // a receipt is taller than it is wide: how much of what a cut found looks that way
        static double TallShare(List<Rectangle> boxes)
        {
            double all = 0, tall = 0;
            foreach (Rectangle r in boxes) { double a = (double)r.Width * r.Height; all += a; if (r.Height >= r.Width * 1.5) tall += a; }
            return all > 0 ? tall / all : 0;
        }

        public static List<Rectangle> FindReceipts(Bitmap src) { return JoinSameSheet(FindPieces(src)); }

        // 3.22: one large sheet (a job invoice form) can come out as two pieces, its heading and its table. Halves of one sheet
        // touch each other and end at the same two edges; separate receipts laid on the glass have a gap and different lengths.
        static List<Rectangle> JoinSameSheet(List<Rectangle> found)
        {
            for (int i = 0; i < found.Count; i++)
                for (int j = i + 1; j < found.Count; j++)
                {
                    Rectangle a = found[i], b = found[j];
                    bool beside = Math.Max(a.Left, b.Left) - Math.Min(a.Right, b.Right) <= Math.Max(a.Height, b.Height) * 0.015 && SameEnds(a.Top, a.Bottom, b.Top, b.Bottom);
                    bool above = Math.Max(a.Top, b.Top) - Math.Min(a.Bottom, b.Bottom) <= Math.Max(a.Width, b.Width) * 0.015 && SameEnds(a.Left, a.Right, b.Left, b.Right);
                    if (beside || above) { found[i] = Rectangle.Union(a, b); found.RemoveAt(j); i = -1; break; }
                }
            return found;
        }
        static bool SameEnds(int a0, int a1, int b0, int b1)
        {
            double slack = Math.Max(a1 - a0, b1 - b0) * 0.04;
            return Math.Abs(a0 - b0) <= slack && Math.Abs(a1 - b1) <= slack;
        }

        static List<Rectangle> FindPieces(Bitmap src)
        {
            List<Rectangle> upright = CutPage(src);
            if (upright.Count >= 2 && TallShare(upright) > 0.8) return upright;
            // receipts laid on their sides: the same look at the page turned a quarter, and the boxes turned back
            using (Bitmap turned = new Bitmap(src))
            {
                turned.RotateFlip(RotateFlipType.Rotate90FlipNone);
                List<Rectangle> side = CutPage(turned);
                if (side.Count < 2 || (upright.Count >= 2 && TallShare(side) <= TallShare(upright) + 0.2)) return upright;
                for (int i = 0; i < side.Count; i++) { Rectangle r = side[i]; side[i] = Rectangle.Intersect(new Rectangle(r.Y, src.Height - r.Right, r.Height, r.Width), new Rectangle(0, 0, src.Width, src.Height)); }
                return side;
            }
        }

        // thin long strokes (paper edges, scanner streaks) are not writing and would tie neighboring receipts together
        static void DropLines(bool[] ink, int w, int h)
        {
            bool[] seen = new bool[w * h]; Stack<int> todo = new Stack<int>(); List<int> part = new List<int>();
            for (int s0 = 0; s0 < w * h; s0++)
            {
                if (!ink[s0] || seen[s0]) continue;
                int x0 = w, y0 = h, x1 = -1, y1 = -1; part.Clear(); seen[s0] = true; todo.Push(s0);
                while (todo.Count > 0)
                {
                    int c = todo.Pop(); int x = c % w, y = c / w; part.Add(c);
                    if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int n = ny * w + nx;
                            if (ink[n] && !seen[n]) { seen[n] = true; todo.Push(n); }
                        }
                }
                int longSide = Math.Max(x1 - x0, y1 - y0) + 1;
                if (longSide > w * 0.07 && part.Count < longSide * 3) foreach (int c in part) ink[c] = false;
            }
        }

        static List<Rectangle> CutPage(Bitmap src)
        {
            List<Rectangle> found = new List<Rectangle>();
            int sw = Math.Min(500, src.Width); float k = (float)src.Width / sw; int sh = Math.Max(1, (int)(src.Height / k));
            bool[] ink = new bool[sw * sh];
            using (Bitmap small = new Bitmap(sw, sh, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(small)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(src, 0, 0, sw, sh); }
                BitmapData d = small.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                byte[] px = new byte[d.Stride * sh]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
                int stride = d.Stride; small.UnlockBits(d);
                int bx = Math.Max(2, sw / 100), by = Math.Max(2, sh / 100);      // the scanner's own edge shadows are ignored
                for (int y = by; y < sh - by; y++)
                    for (int x = bx; x < sw - bx; x++) { int o = y * stride + x * 3; ink[y * sw + x] = (px[o] * 11 + px[o + 1] * 59 + px[o + 2] * 30) / 100 < 185; }
            }
            DropLines(ink, sw, sh);
            int rx = Math.Max(2, (int)Math.Round(sw * 0.011)), ry = Math.Max(3, (int)Math.Round(sh * 0.022));
            bool[] wideInk = new bool[sw * sh], fat = new bool[sw * sh];
            for (int y = 0; y < sh; y++) for (int x = 0; x < sw; x++) if (ink[y * sw + x]) for (int i = Math.Max(0, x - rx); i <= Math.Min(sw - 1, x + rx); i++) wideInk[y * sw + i] = true;
            for (int y = 0; y < sh; y++) for (int x = 0; x < sw; x++) if (wideInk[y * sw + x]) for (int i = Math.Max(0, y - ry); i <= Math.Min(sh - 1, y + ry); i++) fat[i * sw + x] = true;
            bool[] seen = new bool[sw * sh]; Stack<int> todo = new Stack<int>();
            for (int s0 = 0; s0 < sw * sh; s0++)
            {
                if (!fat[s0] || seen[s0]) continue;
                int x0 = sw, y0 = sh, x1 = -1, y1 = -1, count = 0;
                seen[s0] = true; todo.Push(s0);
                while (todo.Count > 0)
                {
                    int c = todo.Pop(); int x = c % sw, y = c / sw;
                    if (ink[c]) { count++; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                    if (x > 0 && fat[c - 1] && !seen[c - 1]) { seen[c - 1] = true; todo.Push(c - 1); }
                    if (x < sw - 1 && fat[c + 1] && !seen[c + 1]) { seen[c + 1] = true; todo.Push(c + 1); }
                    if (y > 0 && fat[c - sw] && !seen[c - sw]) { seen[c - sw] = true; todo.Push(c - sw); }
                    if (y < sh - 1 && fat[c + sw] && !seen[c + sw]) { seen[c + sw] = true; todo.Push(c + sw); }
                }
                if (count >= 40) found.Add(Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1));
            }
            // pieces of one receipt (a footer, a code square) that sit under one another or on top of each other are put together
            bool joined = true;
            while (joined)
            {
                joined = false;
                for (int i = 0; i < found.Count && !joined; i++)
                    for (int j = i + 1; j < found.Count; j++)
                    {
                        Rectangle a = found[i], b = found[j];
                        int xo = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
                        int vgap = Math.Max(a.Top, b.Top) - Math.Min(a.Bottom, b.Bottom);
                        Rectangle both = Rectangle.Intersect(a, b);
                        bool stacked = xo > 0.6 * Math.Min(a.Width, b.Width) && vgap < sh * 0.08;
                        bool over = (double)both.Width * both.Height > 0.3 * Math.Min((double)a.Width * a.Height, (double)b.Width * b.Height);
                        if (stacked || over) { found[i] = Rectangle.Union(a, b); found.RemoveAt(j); joined = true; break; }
                    }
            }
            found.RemoveAll(delegate (Rectangle r) { return r.Width < sw * 0.05 || r.Height < sh * 0.06; });
            found.Sort(delegate (Rectangle a, Rectangle b) { bool sameRow = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) > 0; return sameRow ? a.Left.CompareTo(b.Left) : a.Top.CompareTo(b.Top); });
            List<Rectangle> real = new List<Rectangle>();
            int pad = Math.Max(3, sw / 100);
            foreach (Rectangle r in found)
            {
                Rectangle p = Rectangle.FromLTRB(r.Left - pad, r.Top - pad, r.Right + pad, r.Bottom + pad);
                p = Rectangle.FromLTRB((int)(p.Left * k), (int)(p.Top * k), (int)Math.Ceiling(p.Right * k), (int)Math.Ceiling(p.Bottom * k));
                real.Add(Rectangle.Intersect(p, new Rectangle(0, 0, src.Width, src.Height)));
            }
            if (real.Count > 30) real.Clear();
            return real;
        }

        static string JpegText(Bitmap b)
        {
            float f = Math.Min(1f, 1568f / Math.Max(b.Width, b.Height));
            using (Bitmap s = new Bitmap(Math.Max(1, (int)(b.Width * f)), Math.Max(1, (int)(b.Height * f)), PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(s)) { g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(b, 0, 0, s.Width, s.Height); }
                using (MemoryStream ms = new MemoryStream()) { s.Save(ms, ImageFormat.Jpeg); return Convert.ToBase64String(ms.ToArray()); }
            }
        }

        static string JsonField(string json, string name)
        {
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(json ?? "", "\"" + name + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            return m.Success ? JsonUnquote(m.Groups[1].Value) : "";
        }

        static volatile bool receiptsBusy;

        void DoReceipts(Button button) { DoReceipts(button, false); }

        // 3.22: a picture the person added on top of the page (a back side, a next page) is a page of the same bill
        List<ShotLayer> AddedPages()
        {
            return layers.FindAll(delegate (ShotLayer L)
            {
                return L.Visible && !IsReceiptItem(L.Name) && L.Name != "Cleared space" && !L.Name.StartsWith("Selection ")
                    && L.Items.Exists(delegate (LayerItem i) { return i.Kind == "image" && i.Img != null && i.Img.Width >= 300 && i.Img.Height >= 300; });
            });
        }

        // the pages one under the other, all the same width, so nothing covers anything
        public static Bitmap StackPages(List<Image> pages)
        {
            int wide = 0; foreach (Image p in pages) wide = Math.Max(wide, p.Width);
            wide = Math.Min(wide, 1600);
            int tall = 0; foreach (Image p in pages) tall += p.Height * wide / p.Width + 12;
            Bitmap all = new Bitmap(wide, tall - 12, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(all))
            {
                g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                int y = 0;
                foreach (Image p in pages) { int h = p.Height * wide / p.Width; g.DrawImage(p, new Rectangle(0, y, wide, h)); y += h + 12; }
            }
            return all;
        }

        // everything is one bill: the pictures to read, and the one picture to file
        void PrepareOneBill(List<string> pictures, List<Bitmap> shots)
        {
            List<ShotLayer> added = AddedPages();
            foreach (ShotLayer L in added) L.Visible = false;
            Bitmap page;
            try { page = RenderComposite(); }
            finally { foreach (ShotLayer L in added) L.Visible = true; }
            pictures.Add(JpegText(page));
            pieceBox[1] = new Rectangle(0, 0, page.Width, page.Height);
            if (added.Count > 0)
            {
                List<Image> all = new List<Image>(); all.Add(page);
                foreach (ShotLayer L in added)
                    foreach (LayerItem i in L.Items)
                        if (i.Kind == "image" && i.Img != null && all.Count < 8)
                        {
                            all.Add(i.Img);
                            using (Bitmap flat = new Bitmap(i.Img)) pictures.Add(JpegText(flat));
                        }
                shots.Add(StackPages(all)); page.Dispose();
                return;
            }
            // the sides are already on one page: each sheet is also sent close up, so small print stays readable
            List<Rectangle> boxes = FindReceipts(page);
            if (boxes.Count > 1)
                foreach (Rectangle a in boxes)
                {
                    if (pictures.Count >= 8) break;
                    using (Bitmap part = page.Clone(a, PixelFormat.Format24bppRgb)) pictures.Add(JpegText(part));
                }
            shots.Add(page);
        }

        void DoReceipts(Button button, bool oneBill)
        {
            if (receiptsBusy || capturing) { status.Text = "The receipts are already being read. One moment."; return; }
            CommitEditor();
            if (BlankStart) { status.Text = "There is no page yet: press Scanner, Open file, Mobile or Screenshot first."; return; }
            if (!CloseReceiptForms()) return;
            HideProcessing(); pieceBox.Clear();
            List<string> pictures = new List<string>(); int cut = 0;
            List<Bitmap> shots = new List<Bitmap>();      // a clean copy of each picture sent, in the same order, for filing
            try
            {
                // what was on the page before Receipts made its own items
                for (int i = layers.Count - 1; i >= 0; i--) if (IsReceiptItem(layers[i].Name)) { if (selLayer == layers[i]) ClearSelection(); if (active == layers[i]) active = null; layers.RemoveAt(i); }
                if (oneBill) PrepareOneBill(pictures, shots);
                else using (Bitmap page = RenderComposite())
                {
                    List<Rectangle> boxes = FindReceipts(page);
                    if (boxes.Count < 2) { pictures.Add(JpegText(page)); shots.Add(new Bitmap(page)); pieceBox[1] = new Rectangle(0, 0, page.Width, page.Height); }
                    else
                        foreach (Rectangle a in boxes)
                        {
                            Bitmap part = new Bitmap(a.Width, a.Height, PixelFormat.Format24bppRgb);
                            using (Graphics g = Graphics.FromImage(part)) g.DrawImage(page, new Rectangle(0, 0, a.Width, a.Height), a, GraphicsUnit.Pixel);
                            pictures.Add(JpegText(part)); shots.Add(new Bitmap(part)); pieceBox[shots.Count] = a;
                            ShotLayer L = NewLayer("image"); L.Name = "Receipt " + (++cut);
                            LayerItem it = new LayerItem();
                            it.Kind = "image"; it.Img = part; it.Scale = 1f; it.A = new PointF(a.X, a.Y); it.B = new PointF(a.Width, a.Height); it.Pts.Add(new PointF(0f, 0f));
                            AddItem(it);
                        }
                }
                RefreshLayerList(); canvas.Invalidate();
            }
            catch (Exception ex) { status.Text = "Could not prepare the page: " + ex.Message; Log("Show Amit: Receipts could not cut the page (" + ex.Message + ")"); return; }
            receiptsBusy = true; if (button != null) button.Enabled = false;
            ShowProcessing(cut > 1 ? cut + " receipts" : "your receipt");
            DateTime began = DateTime.Now;
            status.Text = (cut > 0 ? "Found " + cut + " pieces of paper. " : "") + "Amit is reading them on your own Claude...";
            Log("Show Amit: " + (oneBill ? "One bill on #" + Seq + ", " + pictures.Count + " pictures" : "Receipts on #" + Seq + ", " + cut + " pieces cut"));
            StringBuilder body = new StringBuilder("{\"pictures\":[");
            for (int i = 0; i < pictures.Count; i++) { if (i > 0) body.Append(','); body.Append('"').Append(pictures[i]).Append('"'); }
            body.Append(oneBill ? "],\"one\":true}" : "]}");
            int pieces = cut;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string problem = "", table = null;
                try
                {
                    string reply = MobileCall("/api/script/local-bills", body.ToString());
                    string job = JsonField(reply, "job");
                    if (job.Length == 0) { problem = JsonField(reply, "plain"); if (problem.Length == 0) problem = "The Amit helper did not answer."; }
                    else
                    {
                        for (int n = 0; n < 130 && table == null && problem.Length == 0; n++)
                        {
                            Thread.Sleep(2000);
                            string st = MobileCall("/api/script/local-bills-state", "{\"job\":\"" + job + "\"}");
                            string how = JsonField(st, "status");
                            if (how == "answered") table = Encoding.UTF8.GetString(Convert.FromBase64String(JsonField(st, "table")));
                            else if (how == "failed") { problem = JsonField(st, "plain"); if (problem.Length == 0) problem = "The read failed."; }
                        }
                        if (table == null && problem.Length == 0) problem = "The read took too long.";
                    }
                }
                catch (Exception ex) { problem = ex.Message; }
                finally { receiptsBusy = false; }
                int secs = (int)(DateTime.Now - began).TotalSeconds;
                Log("Show Amit: Receipts " + (table == null ? "failed (" + problem + ")" : "read in " + secs + " s"));
                OnEditor(delegate
                {
                    if (button != null) button.Enabled = true;
                    HideProcessing();
                    if (table == null) { status.Text = "Receipts: " + problem; MessageBox.Show(this, problem, "Receipts", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                    try { TakeReceipts(table, pieces, secs, shots, oneBill); }
                    catch (Exception ex) { status.Text = "Could not show the list: " + ex.Message; }
                });
            });
        }

        static decimal Money(string s) { decimal v; return decimal.TryParse(s, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0m; }

        // ---- Receipt numbers, filing and checking (3.00) ----
        // A receipt's number is its own date and a count for that day: 112726-1, 112726-2. Filed in Show Amit\Receipts\<year>,
        // with one list per year. The paper copy only needs its date circled and the count written on it.
        // A row of the list: 0 number, 1 date, 2 time, 3 vendor, 4 subtotal, 5 tax, 6 total, 7 paid with, 8 card ends,
        // 9 bought, 10 customer, 11 job, 12 invoice number, 13 PO number, 14 checked ("yes" = the person says it is right),
        // 15 vendor address, 16 vendor phone, 17 written on it by hand, 18 the writing the filed picture shows
        // (12 holds the printed invoice number, or the transaction number when there is none)

        // an item Receipts made: "Receipt 2" before it has a number, "11/27/26-1 Walmart 219.42" after
        internal static bool IsReceiptItem(string name) { return name != null && (name.StartsWith("Receipt ") || System.Text.RegularExpressions.Regex.IsMatch(name, @"^[0-9]{2}/[0-9]{2}/[0-9]{2}-[0-9]+( |$)")); }
        // a number as people read and write it: 11/27/26-1 (the file itself is 112726-1, since a file name cannot hold a slash)
        static string Slashed(string number) { return number.Length > 7 && number[6] == '-' ? number.Substring(0, 2) + "/" + number.Substring(2, 2) + "/" + number.Substring(4) : number; }
        static string ReceiptsRoot() { return Path.Combine(ShowAmitFolder(), "Receipts"); }
        const string ReceiptsHead = "Number,Date,Time,Vendor,Subtotal,Tax,Total,Paid with,Card ends,Bought,Job / customer,Spare,Invoice no,PO no,Checked,Address,Phone,Written,On picture";
        const int Cols = 19;

        static string[] BlankRow() { string[] r = new string[Cols]; for (int i = 0; i < Cols; i++) r[i] = ""; return r; }

        static bool DayOf(string s, out DateTime day)
        {
            return DateTime.TryParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out day);
        }

        // Amit reference codes (agreed 2026-12-04): a letter for the kind (P purchase order, C contract), a dash, a number
        // from one shared count, and a check digit: the number's digits times 3, 7, 1, 3, 7, 1... from the left, added up,
        // last digit kept. 104 -> P-1047. AmitBooks issues them; the same rule is noted in AmitBooksCLAUDE.md.
        public static int CheckDigit(string number)
        {
            int sum = 0; int[] times = new int[] { 3, 7, 1 };
            for (int i = 0; i < number.Length; i++) sum += (number[i] - '0') * times[i % 3];
            return sum % 10;
        }
        public static bool GoodCode(string code)
        {
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(code ?? "", "^[PC]-([0-9]{4,9})$");
            if (!m.Success) return false;
            string d = m.Groups[1].Value;
            return CheckDigit(d.Substring(0, d.Length - 1)) == d[d.Length - 1] - '0';
        }
        // the PO or contract code in something written; "" when there is none
        public static string CodeIn(string written)
        {
            System.Text.RegularExpressions.RegexOptions any = System.Text.RegularExpressions.RegexOptions.IgnoreCase;
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(written ?? "", "(?<![A-Z0-9])(?:P[.]?O[.]?[ #:]*)?([PC]) ?[-/]? ?([0-9]{4,9})(?![0-9])", any);
            if (m.Success) return m.Groups[1].Value.ToUpper() + "-" + m.Groups[2].Value;
            m = System.Text.RegularExpressions.Regex.Match(written ?? "", "(?<![A-Z])P[.]?O[.]?[ #:-]*([A-Z]?-?[0-9]{2,12})", any);
            return m.Success ? m.Groups[1].Value.ToUpper() : "";
        }

        // why a receipt cannot be called verified; "" when it can
        static string CheckOf(string[] r)
        {
            DateTime day; List<string> why = new List<string>();
            if (!DayOf(r[1], out day)) why.Add("no date read");
            else if (r[14] != "yes" && day < DateTime.Today.AddYears(-1)) why.Add("the date is more than a year old, check the year");
            else if (r[14] != "yes" && day > DateTime.Today.AddDays(2)) why.Add("the date is in the future, check it");
            if (r[3].Length == 0 && r[14] != "yes") why.Add("no vendor read");
            if (r[13].Length > 0 && r[14] != "yes" && !GoodCode(r[13])) why.Add("invalid PO number");
            if (r[6].Length == 0) why.Add("no total read");
            else if (r[14] != "yes" && r[4].Length > 0 && Math.Abs(Money(r[4]) + Money(r[5]) - Money(r[6])) > 0.02m) why.Add("subtotal plus tax is not the total");
            return String.Join(", ", why.ToArray());
        }

        static string CsvCell(string v)
        {
            v = v ?? "";
            if (v.Length > 0 && "=+@".IndexOf(v[0]) >= 0) v = "'" + v;      // never let a typed or printed word run as a spreadsheet formula
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }

        static List<string> CsvSplit(string line)
        {
            List<string> cells = new List<string>(); StringBuilder cell = new StringBuilder(); bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (quoted) { if (ch != '"') cell.Append(ch); else if (i + 1 < line.Length && line[i + 1] == '"') { cell.Append('"'); i++; } else quoted = false; }
                else if (ch == '"') quoted = true;
                else if (ch == ',') { cells.Add(cell.ToString()); cell.Length = 0; }
                else cell.Append(ch);
            }
            cells.Add(cell.ToString());
            return cells;
        }

        static string IndexPath(string root, int year) { return Path.Combine(Path.Combine(root, year.ToString()), "Receipts " + year + ".csv"); }

        static List<string[]> ReadIndex(string path)
        {
            List<string[]> rows = new List<string[]>();
            if (!File.Exists(path)) return rows;
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                List<string> f = CsvSplit(line);
                if (f.Count < 10 || f[0].IndexOf('-') < 0) continue;
                string[] r = BlankRow();
                for (int i = 0; i < Cols && i < f.Count; i++) r[i] = f[i].Length > 1 && f[i][0] == '\'' && "=+@".IndexOf(f[i][1]) >= 0 ? f[i].Substring(1) : f[i];
                rows.Add(r);
            }
            return rows;
        }

        // the whole list is written beside itself first, so a failure never leaves half a list
        static void WriteIndex(string path, List<string[]> rows)
        {
            StringBuilder all = new StringBuilder(ReceiptsHead + "\r\n");
            foreach (string[] r in rows)
            {
                string[] q = new string[Cols];
                for (int i = 0; i < Cols; i++) q[i] = CsvCell(r[i]);
                all.Append(String.Join(",", q)).Append("\r\n");
            }
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, all.ToString(), new UTF8Encoding(true));
            try { File.Copy(tmp, path, true); }
            finally { File.Delete(tmp); }
        }

        static int CountOfDay(string number, string day)
        {
            int n;
            return number.StartsWith(day + "-") && int.TryParse(number.Substring(day.Length + 1), out n) ? n : 0;
        }

        static int StampHeight(int width) { return Math.Max(28, Math.Min(110, width / 8)); }

        // the number on its white strip: black when verified, red when someone needs to look
        static void DrawStamp(Graphics g, Rectangle r, string number, bool bad)
        {
            Color ink = bad ? Color.FromArgb(205, 20, 20) : Color.Black;
            g.FillRectangle(Brushes.White, r);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using (Font font = new Font("Segoe UI", r.Height * 0.58f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat mid = new StringFormat())
            using (SolidBrush b = new SolidBrush(ink))
            {
                mid.Alignment = StringAlignment.Center; mid.LineAlignment = StringAlignment.Center;
                g.DrawString(number.Length == 0 ? "CHECK" : Slashed(number) + (bad ? "  CHECK" : ""), font, b, new RectangleF(r.X, r.Y, r.Width, r.Height), mid);
            }
            using (Pen p = new Pen(ink, Math.Max(2f, r.Height / (bad ? 9f : 20f)))) g.DrawRectangle(p, r.X + 2, r.Y + 2, r.Width - 5, r.Height - 5);
        }

        // the picture with its number on a white strip added above it, so nothing printed is covered
        static Bitmap StampReceipt(Bitmap shot, string number, bool bad)
        {
            int h = StampHeight(shot.Width);
            Bitmap b = new Bitmap(shot.Width, shot.Height + h, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.White);
                g.DrawImage(shot, new Rectangle(0, h, shot.Width, shot.Height), new Rectangle(0, 0, shot.Width, shot.Height), GraphicsUnit.Pixel);
                DrawStamp(g, new Rectangle(0, 0, shot.Width, h), number, bad);
            }
            return b;
        }

        // a picture read from a file without holding the file open
        static Bitmap LoadCopy(string file) { using (Image i = Image.FromFile(file)) return new Bitmap(i); }

        // the same picture with its strip drawn again (new number or new color)
        static Bitmap Restamped(Bitmap stamped, string number, bool bad)
        {
            Bitmap b = new Bitmap(stamped.Width, stamped.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.DrawImage(stamped, new Rectangle(0, 0, b.Width, b.Height), new Rectangle(0, 0, b.Width, b.Height), GraphicsUnit.Pixel);
                DrawStamp(g, new Rectangle(0, 0, b.Width, Math.Min(b.Height, StampHeight(b.Width))), number, bad);
            }
            return b;
        }

        // letters and digits only, so spacing, dashes and capitals never make two readings differ
        static string Bare(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char ch in s ?? "") if (Char.IsLetterOrDigit(ch)) b.Append(Char.ToUpperInvariant(ch));
            return b.ToString();
        }
        static bool SameStore(string a, string b) { a = Bare(a); b = Bare(b); return a.StartsWith(b) || b.StartsWith(a); }
        // how many characters would have to change to turn one number into the other
        static int Apart(string a, string b)
        {
            int[] last = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) last[j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                int[] now = new int[b.Length + 1]; now[0] = i;
                for (int j = 1; j <= b.Length; j++) now[j] = Math.Min(Math.Min(now[j - 1] + 1, last[j] + 1), last[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                last = now;
            }
            return last[b.Length];
        }

        // height over width of the printed part of a picture, whatever white is around it
        static double InkShape(Bitmap src, int skipTop)
        {
            int sw = 300; float k = (float)src.Width / sw; int sh = Math.Max(1, (int)((src.Height - skipTop) / k));
            using (Bitmap small = new Bitmap(sw, sh, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(small)) { g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(src, new Rectangle(0, 0, sw, sh), new Rectangle(0, skipTop, src.Width, src.Height - skipTop), GraphicsUnit.Pixel); }
                BitmapData d = small.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                byte[] px = new byte[d.Stride * sh]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
                int stride = d.Stride; small.UnlockBits(d);
                int[] across = new int[sh], down = new int[sw];
                for (int y = 1; y < sh - 1; y++)
                    for (int x = 3; x < sw - 3; x++) { int o = y * stride + x * 3; if ((px[o] * 11 + px[o + 1] * 59 + px[o + 2] * 30) / 100 < 150) { across[y]++; down[x]++; } }
                int top = -1, bottom = -1, left = -1, right = -1;
                for (int y = 0; y < sh; y++) if (across[y] >= 4) { if (top < 0) top = y; bottom = y; }
                for (int x = 0; x < sw; x++) if (down[x] >= 4) { if (left < 0) left = x; right = x; }
                if (top < 0 || left < 0 || right - left < 20) return 0;
                return (double)(bottom - top + 1) / (right - left + 1);
            }
        }

        // A receipt that was filed before has been scanned again. The filed picture is the proof, so a scan that shows new
        // handwriting takes its place under the same number, and the earlier picture is kept beside it. A scan that shows
        // less than the filed one is not used. Returns what to tell the person; "" when there is nothing to say.
        static string TakeNewPicture(string dir, string[] f, string[] r, Bitmap shot, out bool replaced)
        {
            replaced = false;
            string kept = Path.Combine(dir, f[0] + ".jpg"), seen = Bare(r[17]), shows = Bare(f[18]);
            if (shot == null || !File.Exists(kept)) return "";
            if (shows.Length > 0 && (seen.Length == 0 || (shows.Length > seen.Length && shows.Contains(seen)))) return "this scan shows less writing than the filed picture, so the filed one was kept";
            if (seen.Length == 0 || seen == shows) return "";
            double was, now = InkShape(shot, 0);
            using (Bitmap old = LoadCopy(kept)) was = InkShape(old, StampHeight(old.Width) + 2);
            if (was > 0 && now < was * 0.85) return "this scan looks cut off, so the filed picture was kept without the new writing";
            string aside = Path.Combine(dir, "Earlier pictures"); Directory.CreateDirectory(aside);
            int n = 1; while (File.Exists(Path.Combine(aside, f[0] + " earlier " + n + ".jpg"))) n++;
            File.Copy(kept, Path.Combine(aside, f[0] + " earlier " + n + ".jpg"));
            f[18] = r[17];
            if (f[14] != "yes") { f[17] = r[17]; if (f[13].Length == 0) f[13] = r[13]; }
            using (Bitmap again = StampReceipt(shot, f[0], CheckOf(f).Length > 0)) again.Save(kept, ImageFormat.Jpeg);
            replaced = true;
            return "Picture updated for " + Slashed(f[0]) + ".";
        }

        // r = the receipt (number still empty). Gives it its number and files it; "" (and why) when it cannot be numbered.
        // A receipt already on the list keeps its number, and r takes what the list holds (so corrections are not lost).
        public static string FileReceipt(string root, string[] r, Bitmap shot, out bool already, out string why)
        {
            bool replaced; string told;
            return FileReceipt(root, r, shot, false, out already, out why, out replaced, out told);
        }

        // fromScan: the picture is a fresh capture of the paper, so it may take the place of an older filed picture
        public static string FileReceipt(string root, string[] r, Bitmap shot, bool fromScan, out bool already, out string why, out bool replaced, out string told)
        {
            already = false; why = ""; replaced = false; told = "";
            DateTime day;
            if (!DayOf(r[1], out day)) { why = "no date read"; return ""; }
            if (r[6].Length == 0) { why = "no total read"; return ""; }
            string dir = Path.Combine(root, day.Year.ToString());
            Directory.CreateDirectory(dir);
            string index = IndexPath(root, day.Year);
            string stem = day.ToString("MMddyy", System.Globalization.CultureInfo.InvariantCulture);
            List<string[]> rows = ReadIndex(index);
            int top = 0; string twin = "";
            foreach (string[] f in rows)
            {
                top = Math.Max(top, CountOfDay(f[0], stem));
                if (CountOfDay(f[0], stem) == 0 || f[1] != r[1] || f[6] != r[6]) continue;
                bool sameMoment = r[2].Length > 0 && f[2].Length > 0 ? f[2] == r[2] : String.Equals(f[3], r[3], StringComparison.OrdinalIgnoreCase);
                bool cardFits = r[8].Length == 0 || f[8].Length == 0 || f[8] == r[8];
                // the printed invoice or transaction number decides when both have one; otherwise the date, total and time do
                string theirs = Bare(f[12]), mine = Bare(r[12]);
                bool numbered = theirs.Length > 0 && mine.Length > 0 && SameStore(f[3], r[3]);
                if (numbered && theirs != mine)
                {
                    // a long number off by a character or two is more likely a misreading than a second sale:
                    // at the same clock time it is the same sale, otherwise it is held for the person to say
                    bool near = Math.Max(theirs.Length, mine.Length) >= 8 && Apart(theirs, mine) <= 2 && cardFits;
                    if (!(near && r[2].Length > 0 && f[2] == r[2])) { if (near) twin = f[0]; continue; }
                }
                if (numbered || (sameMoment && cardFits))
                {
                    already = true;
                    // a receipt filed before the list kept an address, phone or handwriting gains them now; nothing already there is changed
                    bool gained = false;
                    foreach (int i in new int[] { 12, 13, 15, 16, 17 }) if (f[i].Length == 0 && r[i].Length > 0) { f[i] = r[i]; gained = true; }
                    string kept = Path.Combine(dir, f[0] + ".jpg");
                    if (!File.Exists(kept))
                    {
                        using (Bitmap again = StampReceipt(shot, f[0], CheckOf(f).Length > 0)) again.Save(kept, ImageFormat.Jpeg);
                        if (fromScan) { f[18] = r[17]; gained = true; }
                    }
                    else if (fromScan) told = TakeNewPicture(dir, f, r, shot, out replaced);
                    if (gained || replaced) WriteIndex(index, rows);
                    Array.Copy(f, r, Cols);
                    return f[0];
                }
                if (r[8].Length > 0 && f[8] == r[8]) twin = f[0];
            }
            if (twin.Length > 0 && r[14] != "yes") { why = "it may be the same receipt as " + Slashed(twin) + " (same date, total and card)"; return ""; }
            foreach (string p in Directory.GetFiles(dir, stem + "-*.jpg")) top = Math.Max(top, CountOfDay(Path.GetFileNameWithoutExtension(p), stem));
            string number = stem + "-" + (top + 1);
            string file = Path.Combine(dir, number + ".jpg");
            r[0] = number;
            if (fromScan) r[18] = r[17];
            using (Bitmap stamped = StampReceipt(shot, number, CheckOf(r).Length > 0)) stamped.Save(file, ImageFormat.Jpeg);
            try { rows.Add((string[])r.Clone()); WriteIndex(index, rows); }
            catch { r[0] = ""; File.Delete(file); throw; }
            return number;
        }

        // Saves what the person corrected. Returns false (and says why) when nothing was changed.
        public static bool SaveReceipt(string root, string[] old, string[] edit, Bitmap shot, out string said)
        {
            said = "";
            string number = old[0];
            DateTime day;
            bool canFile = DayOf(edit[1], out day) && edit[6].Length > 0;
            if (number.Length == 0)
            {
                if (!canFile) { said = "Kept on this page. It needs a date and a total before it can be filed."; return true; }
                if (shot == null) { said = "The picture of this receipt is gone. Press Receipts again."; return false; }
                bool already; string why;
                string[] r = (string[])edit.Clone(); r[0] = "";
                number = FileReceipt(root, r, shot, out already, out why);
                if (number.Length == 0) { said = "Not filed: " + why; return false; }
                Array.Copy(r, edit, Cols);
                said = already ? "That receipt was already filed as " + Slashed(number) + "." : "Filed as " + Slashed(number) + ".";
                return true;
            }
            if (!canFile) { said = "A filed receipt needs a date and a total."; return false; }
            DateTime was; DayOf(old[1], out was);
            string oldDir = Path.Combine(root, was.Year.ToString()), oldFile = Path.Combine(oldDir, number + ".jpg"), oldIndex = IndexPath(root, was.Year);
            if (day == was)
            {
                edit[0] = number;
                List<string[]> rows = ReadIndex(oldIndex);
                int at = rows.FindIndex(delegate (string[] f) { return f[0] == old[0]; });
                if (at >= 0) rows[at] = (string[])edit.Clone(); else rows.Add((string[])edit.Clone());
                Directory.CreateDirectory(oldDir);
                WriteIndex(oldIndex, rows);
                bool bad = CheckOf(edit).Length > 0;
                if (File.Exists(oldFile)) { using (Bitmap now = LoadCopy(oldFile)) using (Bitmap again = Restamped(now, number, bad)) again.Save(oldFile, ImageFormat.Jpeg); }
                else if (shot != null) using (Bitmap again = StampReceipt(shot, number, bad)) again.Save(oldFile, ImageFormat.Jpeg);
                said = "Saved " + Slashed(number) + ".";
                return true;
            }
            // the date was wrong: the receipt moves to the right day and takes a new number there
            Bitmap clean = null;
            if (File.Exists(oldFile))
                using (Bitmap now = LoadCopy(oldFile))
                {
                    int h = StampHeight(now.Width);
                    clean = now.Clone(new Rectangle(0, h, now.Width, now.Height - h), PixelFormat.Format24bppRgb);
                }
            else if (shot != null) clean = new Bitmap(shot);
            if (clean == null) { said = "The picture of this receipt is gone. Press Receipts again."; return false; }
            using (clean)
            {
                bool already; string why;
                string[] r = (string[])edit.Clone(); r[0] = "";
                string fresh = FileReceipt(root, r, clean, out already, out why);
                if (fresh.Length == 0) { said = "Not saved: " + why; return false; }
                if (already) { said = "A receipt with that date, time and total is already filed as " + Slashed(fresh) + ". Nothing was changed."; return false; }
                List<string[]> rows = ReadIndex(oldIndex);
                rows.RemoveAll(delegate (string[] f) { return f[0] == old[0]; });
                WriteIndex(oldIndex, rows);
                if (File.Exists(oldFile)) File.Delete(oldFile);
                Array.Copy(r, edit, Cols);
                said = "The date changed, so the number is now " + Slashed(fresh) + ". Change the number on the paper too.";
                return true;
            }
        }

        static string TitleOf(ReceiptInfo info)
        {
            string[] r = info.R;
            string tail = (r[3] + " " + r[6]).Trim();
            if (r[0].Length > 0) return Slashed(r[0]) + " " + tail;
            return "Receipt " + info.Place + " - " + (tail.Length > 0 ? tail : "not read");
        }

        // puts the number and its color on the page: on the piece Receipts cut out, or on a small tag of its own
        void ShowOnPage(ShotLayer L, ReceiptInfo info)
        {
            LayerItem it = L == null ? null : L.Items.Find(delegate (LayerItem o) { return o.Kind == "image" && o.Img != null; });
            if (it != null && L.Rec == null)
            {
                Bitmap stamped = StampReceipt(it.Img, info.R[0], info.Bad);
                int h = stamped.Height - it.Img.Height;
                it.A = new PointF(it.A.X, Math.Max(0f, it.A.Y - h * it.Scale));
                it.B = new PointF(it.B.X, it.B.Y * stamped.Height / it.Img.Height);
                it.Img = stamped;
            }
            else if (it != null) it.Img = Restamped(it.Img, info.R[0], info.Bad);
            else
            {
                int w = Math.Max(170, img.Width / 4), h = StampHeight(w), n = 0;
                foreach (ShotLayer o in layers) if (IsReceiptItem(o.Name)) n++;
                Bitmap tag = new Bitmap(w, h, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(tag)) DrawStamp(g, new Rectangle(0, 0, w, h), info.R[0], info.Bad);
                L = NewLayer("image");
                LayerItem ti = new LayerItem(); ti.Kind = "image"; ti.Img = tag; ti.Scale = 1f; ti.A = new PointF(Math.Max(0, img.Width - w - 8), 8 + n * (h + 4)); ti.B = new PointF(w, h); ti.Pts.Add(new PointF(0f, 0f));
                AddItem(ti);
            }
            L.Rec = info;
            L.Name = TitleOf(info);
        }

        static RotateFlipType Quarters(int degrees)
        {
            return degrees == 90 ? RotateFlipType.Rotate90FlipNone : degrees == 180 ? RotateFlipType.Rotate180FlipNone : degrees == 270 ? RotateFlipType.Rotate270FlipNone : RotateFlipType.RotateNoneFlipNone;
        }

        // how far (degrees) the lines of print lean: the lean at which the rows of ink stand out most sharply
        public static double LeanOf(Bitmap src)
        {
            int sw = Math.Min(320, src.Width); float k = (float)src.Width / sw; int sh = Math.Max(1, (int)(src.Height / k));
            List<Point> dots = new List<Point>();
            using (Bitmap small = new Bitmap(sw, sh, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(small)) { g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(src, 0, 0, sw, sh); }
                BitmapData d = small.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                byte[] px = new byte[d.Stride * sh]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
                int stride = d.Stride; small.UnlockBits(d);
                for (int y = 2; y < sh - 2; y++)
                    for (int x = 2; x < sw - 2; x++) { int o = y * stride + x * 3; if ((px[o] * 11 + px[o + 1] * 59 + px[o + 2] * 30) / 100 < 160) dots.Add(new Point(x, y)); }
            }
            if (dots.Count < 200) return 0;
            double best = 0, bestScore = -1, flat = 0;
            for (double a = -15; a <= 15.01; a += 0.5)
            {
                double t = Math.Tan(a * Math.PI / 180); int[] line = new int[sh + sw];
                foreach (Point p in dots) { int row = (int)Math.Round(p.Y - p.X * t) + sw / 2; if (row >= 0 && row < line.Length) line[row]++; }
                double score = 0; for (int i = 1; i < line.Length; i++) { double step = line[i] - line[i - 1]; score += step * step; }
                if (Math.Abs(a) < 0.01) flat = score;
                if (score > bestScore) { bestScore = score; best = a; }
            }
            return bestScore > flat * 1.15 ? best : 0;
        }

        static Bitmap Straightened(Bitmap src)
        {
            double lean = LeanOf(src);
            if (Math.Abs(lean) < 0.9) return src;
            double rad = Math.Abs(lean) * Math.PI / 180;
            int w = (int)Math.Ceiling(src.Width * Math.Cos(rad) + src.Height * Math.Sin(rad)), h = (int)Math.Ceiling(src.Width * Math.Sin(rad) + src.Height * Math.Cos(rad));
            Bitmap b = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TranslateTransform(w / 2f, h / 2f); g.RotateTransform((float)-lean); g.TranslateTransform(-src.Width / 2f, -src.Height / 2f);
                g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height), new Rectangle(0, 0, src.Width, src.Height), GraphicsUnit.Pixel);
            }
            return b;
        }

        // The reading says which way each piece was lying. The whole page is turned the way most of them lie, a piece lying
        // differently is turned where it sits, and the copy that gets filed is stood upright and straightened.
        void StandUp(List<string[]> rows, List<Bitmap> shots)
        {
            Dictionary<int, int> turn = new Dictionary<int, int>();
            foreach (string[] c in rows)
            {
                int pic, t;
                if (c.Length > 13 && int.TryParse(c[0], out pic) && pic >= 1 && pic <= shots.Count && !turn.ContainsKey(pic) && int.TryParse(c[13], out t) && (t == 0 || t == 90 || t == 180 || t == 270)) turn[pic] = t;
            }
            Dictionary<int, int> votes = new Dictionary<int, int>(); int page = 0, most = 0;
            foreach (int t in turn.Values) { votes[t] = (votes.ContainsKey(t) ? votes[t] : 0) + 1; }
            foreach (KeyValuePair<int, int> v in votes) if (v.Value > most || (v.Value == most && v.Key == 0)) { most = v.Value; page = v.Key; }
            try
            {
                if (page != 0)
                {
                    ClearSelection();
                    if (page == 270) DoTurn("left"); else { DoTurn("right"); if (page == 180) DoTurn("right"); }
                }
                foreach (KeyValuePair<int, int> p in turn)
                {
                    int rest = (p.Value - page + 360) % 360, pic = p.Key;
                    ShotLayer L = layers.Find(delegate (ShotLayer o) { return o.Name == "Receipt " + pic; });
                    LayerItem it = L == null ? null : L.Items.Find(delegate (LayerItem o) { return o.Kind == "image" && o.Img != null; });
                    if (it == null || rest == 0) continue;
                    Bitmap spun = new Bitmap(it.Img); spun.RotateFlip(Quarters(rest));
                    if (rest != 180) { float cx = it.A.X + it.B.X / 2f, cy = it.A.Y + it.B.Y / 2f; float w = it.B.Y, h = it.B.X; it.A = new PointF(Math.Max(0f, cx - w / 2f), Math.Max(0f, cy - h / 2f)); it.B = new PointF(w, h); }
                    it.Img = spun;
                }
            }
            catch (Exception ex) { Log("Show Amit: could not turn the page (" + ex.Message + ")"); }
            for (int i = 0; i < shots.Count; i++)
            {
                try
                {
                    Bitmap up = new Bitmap(shots[i]);
                    int t; if (turn.TryGetValue(i + 1, out t)) up.RotateFlip(Quarters(t));
                    shots[i] = Straightened(up);
                }
                catch (Exception ex) { Log("Show Amit: could not straighten a receipt (" + ex.Message + ")"); }
            }
        }

        // table = one receipt per line: picture, vendor, date, time, subtotal, tax, total, paid with, memo, card last four,
        // address, phone, written by hand, turn (tab separated)
        // 3.22: numbers this window filed for the first time, so "One bill" can take back a front and back filed apart
        readonly List<string> filedHere = new List<string>();

        // one bill gives one line: the line with the largest total, with its blanks filled from the others
        public static List<string[]> AsOneRow(List<string[]> rows)
        {
            if (rows.Count == 0) return rows;
            string[] best = rows[0];
            foreach (string[] c in rows) if (c.Length > 6 && Money(c[6]) > Money(best[6])) best = c;
            string[] r = (string[])best.Clone();
            foreach (string[] c in rows)
                for (int i = 1; i < r.Length && i < c.Length; i++) if (r[i].Length == 0) r[i] = c[i];
            r[0] = "1";
            return new List<string[]> { r };
        }

        // takes back an entry this window filed, unless the person verified it or it went to the books; its picture is kept aside
        public static bool TakeBackReceipt(string root, string number)
        {
            int yy;
            if (number.Length < 8 || !int.TryParse(number.Substring(4, 2), out yy)) return false;
            string dir = Path.Combine(root, (2000 + yy).ToString()), index = IndexPath(root, 2000 + yy);
            lock (booksLock) if (ReadHandoff(root).Exists(delegate (string[] x) { return x[1] == number; })) return false;
            List<string[]> rows = ReadIndex(index);
            string[] f = rows.Find(delegate (string[] x) { return x[0] == number; });
            if (f == null || f[14] == "yes") return false;
            rows.Remove(f); WriteIndex(index, rows);
            string kept = Path.Combine(dir, number + ".jpg");
            if (File.Exists(kept)) { File.Move(kept, Aside(dir, number)); }
            return true;
        }

        static string Aside(string dir, string number)
        {
            string aside = Path.Combine(dir, "Earlier pictures"); Directory.CreateDirectory(aside);
            int n = 1; while (File.Exists(Path.Combine(aside, number + " earlier " + n + ".jpg"))) n++;
            return Path.Combine(aside, number + " earlier " + n + ".jpg");
        }

        // a bill already on the list gets the picture holding all its pages; the earlier picture is kept
        public static void KeepWholeBill(string root, string[] r, Bitmap shot)
        {
            DateTime day;
            if (r[0].Length == 0 || !DayOf(r[1], out day)) return;
            string dir = Path.Combine(root, day.Year.ToString()), kept = Path.Combine(dir, r[0] + ".jpg");
            if (File.Exists(kept)) File.Copy(kept, Aside(dir, r[0]));
            using (Bitmap again = StampReceipt(shot, r[0], CheckOf(r).Length > 0)) again.Save(kept, ImageFormat.Jpeg);
        }

        void TakeReceipts(string table, int pieces, int secs, List<Bitmap> shots, bool oneBill)
        {
            List<string[]> rows = new List<string[]>();
            foreach (string line in table.Split('\n')) { string[] c = line.Split('\t'); if (c.Length >= 9) rows.Add(c); }
            if (oneBill)
            {
                rows = AsOneRow(rows);
                DateTime when;
                if (rows.Count == 1 && DayOf(rows[0][2], out when) && rows[0][6].Length > 0)
                {
                    try { foreach (string n in filedHere.ToArray()) if (TakeBackReceipt(ReceiptsRoot(), n)) { filedHere.Remove(n); Log("Show Amit: One bill took back " + n); } }
                    catch (Exception ex) { Log("Show Amit: One bill could not take an entry back (" + ex.Message + ")"); }
                }
            }
            StandUp(rows, shots);
            decimal sum = 0m; int bad = 0, count = 0, before = 0;
            Dictionary<int, bool> read = new Dictionary<int, bool>();
            Dictionary<string, bool> seen = new Dictionary<string, bool>();
            List<string> updated = new List<string>();
            List<ReceiptInfo> made = new List<ReceiptInfo>();
            foreach (string[] c in rows)
            {
                int pic; if (!int.TryParse(c[0], out pic) || pic < 1 || pic > shots.Count) continue;
                string[] r = BlankRow();
                r[1] = c[2]; r[2] = c[3]; r[3] = c[1]; r[4] = c[4]; r[5] = c[5]; r[6] = c[6]; r[7] = c[7]; r[8] = c.Length > 9 ? c[9].Trim() : ""; r[9] = c[8];
                if (c.Length > 12) { r[15] = c[10]; r[16] = c[11]; r[17] = c[12]; r[13] = CodeIn(c[12]); }
                if (c.Length > 14) r[12] = c[14].Trim();
                ReceiptInfo info = new ReceiptInfo(); info.R = r; info.Shot = shots[pic - 1]; info.Place = pic;
                bool already = false, replaced = false; string why = "", told = "";
                try
                {
                    FileReceipt(ReceiptsRoot(), r, shots[pic - 1], true, out already, out why, out replaced, out told);
                    if (r[0].Length > 0 && !already) filedHere.Add(r[0]);
                    else if (oneBill && already && !replaced) KeepWholeBill(ReceiptsRoot(), r, shots[pic - 1]);
                }
                catch (Exception ex) { why = ex is IOException ? "close the Receipts list and press Receipts again" : ex.Message; Log("Show Amit: receipt not filed (" + ex.Message + ")"); }
                List<string> problems = new List<string>();
                string check = CheckOf(r);
                if (check.Length > 0) problems.Add(check);
                if (r[0].Length == 0) problems.Add("not filed" + (why.Length > 0 && check.IndexOf(why) < 0 ? ": " + why : ""));
                else if (seen.ContainsKey(r[0])) info.Done = "Second copy of a receipt on this same page";
                if (r[0].Length > 0) seen[r[0]] = true;
                if (replaced) updated.Add(told); else if (told.Length > 0) problems.Add(told);
                info.Problem = String.Join(", ", problems.ToArray());
                if (already) before++;
                ShotLayer L = read.ContainsKey(pic) ? null : layers.Find(delegate (ShotLayer o) { return o.Name == "Receipt " + pic; });
                read[pic] = true;
                ShowOnPage(L, info);
                made.Add(info);
                count++; if (info.Bad) bad++;
                sum += Money(r[6]);
            }
            // a piece of paper nothing was read from is flagged too, so a missed receipt is not silent
            for (int pic = 1; pic <= shots.Count; pic++)
            {
                if (read.ContainsKey(pic)) continue;
                int p = pic;
                ReceiptInfo info = new ReceiptInfo(); info.R = BlankRow(); info.Shot = shots[pic - 1]; info.Place = pic;
                info.Problem = "Amit could not read a receipt here";
                ShowOnPage(layers.Find(delegate (ShotLayer o) { return o.Name == "Receipt " + p; }), info);
                made.Add(info);
                bad++;
            }
            RefreshLayerList(); canvas.Invalidate();
            string summary = count + (count == 1 ? " receipt, " : " receipts, ") + sum.ToString("0.00") + " in all, read in " + secs + " seconds. ";
            summary += bad == 0 ? "All verified." : bad + " in RED to check.";
            if (before > 0) summary += " " + before + " filed before.";
            if (updated.Count > 0) summary += " " + String.Join(" ", updated.ToArray());
            summary += " Count them against your paper.";
            // every receipt opens as its own pop-up; one already processed, or possibly a second copy, says so and is stamped
            rSent = rBefore = rSame = 0;
            List<ShotLayer> open = new List<ShotLayer>(); int done = 0, twins = 0;
            foreach (ReceiptInfo info in made)
            {
                ReceiptInfo want = info;
                ShotLayer L = layers.Find(delegate (ShotLayer o) { return o.Rec == want; });
                if (L == null) continue;
                if (info.Done.Length == 0 && info.R[0].Length > 0)
                {
                    if (ForBooks) info.Done = ProcessedIn(ReceiptsRoot(), Origin.Substring(BookTag.Length), info.R[0]);
                    else if (InBooks(ReceiptsRoot(), info.R[0])) info.Done = "Already in the books";
                }
                var twin = System.Text.RegularExpressions.Regex.Match(info.Problem, @"may be the same receipt as ([0-9/\-]+)");
                if (info.Done.Length == 0 && info.R[0].Length == 0 && twin.Success) info.Twin = twin.Groups[1].Value;
                if (info.Done.Length > 0) { done++; Mark(L, "ALREADY PROCESSED"); }
                else if (info.Twin.Length > 0) { twins++; Mark(L, "POSSIBLE DUPLICATE"); }
                open.Add(L);
            }
            if (done > 0) summary += " " + done + " already processed.";
            if (twins > 0) summary += " " + twins + " possible duplicate" + (twins == 1 ? "" : "s") + ".";
            status.Text = summary;
            RefreshLayerList(); canvas.Invalidate();
            if (open.Count > 0) OpenAllReceipts(open);
        }
        int rSent, rBefore, rSame;                 // what became of the receipts of this reading

        // "" when this book has not had the receipt, else what to say about it
        static string ProcessedIn(string root, string book, string number)
        {
            lock (booksLock)
            {
                string[] r = ReadHandoff(root).Find(delegate (string[] x) { return x[0] == book && x[1] == number; });
                if (r == null) return "";
                if (r[2] == "posted") return "Already in your books";
                if (r[2] == "waiting") return "Already sent to Bills, waiting there";
                return "";
            }
        }

        // a red stamp across a picture (a copy: the filed picture is never changed)
        static Bitmap StampAcross(Image under, string words)
        {
            Bitmap b = new Bitmap(under.Width, under.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.DrawImage(under, 0, 0, under.Width, under.Height);
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                float size = Math.Max(12f, under.Width / 9f);
                SizeF need;
                using (Font probe = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel)) need = g.MeasureString(words, probe);
                float wide = under.Width * 0.92f;
                if (need.Width > wide) size *= wide / need.Width;
                using (Font f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    need = g.MeasureString(words, f);
                    g.TranslateTransform(under.Width / 2f, under.Height / 2f); g.RotateTransform(-24f);
                    RectangleF box = new RectangleF(-need.Width / 2 - 6, -need.Height / 2 - 4, need.Width + 12, need.Height + 8);
                    using (Brush back = new SolidBrush(Color.FromArgb(205, 255, 255, 255))) g.FillRectangle(back, box);
                    using (Pen edge = new Pen(Color.FromArgb(215, 30, 30), Math.Max(2f, size / 10f))) g.DrawRectangle(edge, box.X, box.Y, box.Width, box.Height);
                    using (Brush red = new SolidBrush(Color.FromArgb(215, 30, 30))) g.DrawString(words, f, red, -need.Width / 2, -need.Height / 2);
                }
            }
            return b;
        }
        void Mark(ShotLayer L, string words)
        {
            LayerItem it = L.Items.Find(delegate (LayerItem o) { return o.Kind == "image" && o.Img != null; });
            if (it != null) it.Img = StampAcross(it.Img, words);
        }

        // one receipt is finished with: say how many are still open, or sum the whole reading up
        void Finished(string head)
        {
            int left = 0; foreach (ShotLayer o in layers) if (IsReceiptItem(o.Name)) left++;
            if (left > 0) { status.Text = head + " " + left + " still open."; return; }
            if (ForBooks)
            {
                // from Bills, the last pop-up finishes the job: this window closes and the books come forward
                status.Text = head;
                Log("Show Amit: receipts done (" + rSent + " sent, " + rBefore + " already processed, " + rSame + " set aside), closing");
                BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed || !CloseReceiptForms()) return;
                    IntPtr home = showAmitReturnHwnd;
                    dirty = false; discardOnClose = true;      // the scan is already saved and the page is now blank
                    Close();
                    if (home != IntPtr.Zero) ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(350); FocusWindow(home); });
                });
                return;
            }
            int all = rSent + rBefore + rSame;
            List<string> parts = new List<string>();
            if (rSent > 0) parts.Add(rSent + " sent to Bills");
            if (rBefore > 0) parts.Add(rBefore + " already processed");
            if (rSame > 0) parts.Add(rSame + " duplicate" + (rSame == 1 ? "" : "s") + " set aside");
            string head2 = all == 1 ? "The receipt is done." : "All " + all + " receipts are done.";
            string tally = String.Join(", ", parts.ToArray()) + ".";
            Banner(head2 + "\n" + tally + "\nYou can close this window.", Color.FromArgb(110, 215, 130));
            status.Text = head2 + " " + tally;
            dirty = false;
        }

        // ---- the processing timer (3.06) ----
        Label processing;
        System.Windows.Forms.Timer processingTick;
        void Banner(string text, Color color)
        {
            if (processing == null)
            {
                processing = new Label(); processing.TextAlign = ContentAlignment.MiddleCenter; processing.Font = new Font("Segoe UI Semibold", 20f);
                processing.BackColor = Color.FromArgb(24, 26, 34); processing.BorderStyle = BorderStyle.FixedSingle;
                canvas.Controls.Add(processing);
                processing.Click += delegate { if (processingTick == null) processing.Visible = false; };
                canvas.Resize += delegate { PlaceBanner(); };
            }
            processing.ForeColor = color; processing.Text = text;
            PlaceBanner(); processing.Visible = true; processing.BringToFront();
        }
        void PlaceBanner()
        {
            if (processing == null) return;
            int w = Math.Min(560, Math.Max(200, canvas.Width - 40));
            processing.SetBounds((canvas.Width - w) / 2, Math.Max(10, (canvas.Height - 150) / 2), w, 150);
        }
        void ShowProcessing(string what)
        {
            DateTime from = DateTime.Now;
            Action say = delegate
            {
                TimeSpan t = DateTime.Now - from;
                Banner("Processing " + what + "...\n" + (int)t.TotalMinutes + ":" + t.Seconds.ToString("00"), Color.FromArgb(212, 175, 55));
            };
            StopTick(); say();
            processingTick = new System.Windows.Forms.Timer(); processingTick.Interval = 500;
            processingTick.Tick += delegate { if (IsDisposed) StopTick(); else say(); };
            processingTick.Start();
        }
        void StopTick() { if (processingTick != null) { processingTick.Stop(); processingTick.Dispose(); processingTick = null; } }
        void HideProcessing() { StopTick(); if (processing != null) processing.Visible = false; }

        // ---- one pop-up for each receipt, and each one leaves the page when it has gone to the books (3.06) ----
        Dictionary<ShotLayer, Form> receiptForms = new Dictionary<ShotLayer, Form>();
        Dictionary<int, Rectangle> pieceBox = new Dictionary<int, Rectangle>();     // where each piece of paper lies on the page
        internal static Rectangle popupAreaOverride;                                // tests only: keeps the pop-ups off the screen

        bool CloseReceiptForms()
        {
            foreach (Form f in new List<Form>(receiptForms.Values)) { if (!f.IsDisposed) { f.Close(); if (!f.IsDisposed) return false; } }
            receiptForms.Clear();
            return true;
        }
        // stacked like cards: the first receipt in front, each of the others showing its title bar above and to the left
        void OpenAllReceipts(List<ShotLayer> list)
        {
            for (int k = list.Count - 1; k >= 0; k--) OpenReceipt(list[k], (list.Count - 1 - k) % 8, Math.Min(list.Count, 8), (k + 1) + " of " + list.Count);
        }
        void FrontReceipt()
        {
            Form top = null;
            foreach (Form f in receiptForms.Values) if (!f.IsDisposed && f.Visible && (top == null || (int)f.Tag > (int)top.Tag)) top = f;
            if (top != null) top.Activate();
        }

        // takes a receipt off the page: its piece goes, and when nothing else lies on that piece of paper, plain background covers it
        void TakeOffPage(ShotLayer L)
        {
            if (L == null || !layers.Contains(L)) return;
            ReceiptInfo info = L.Rec;
            LayerItem shown = L.Items.Find(delegate (LayerItem o) { return o.Kind == "image" && o.Img != null; });
            Rectangle area = shown == null ? Rectangle.Empty : Rectangle.Round(new RectangleF(shown.A.X, shown.A.Y, shown.B.X * shown.Scale, shown.B.Y * shown.Scale));
            if (selLayer == L) ClearSelection();
            if (delLayer == L) { delItem = null; delLayer = null; }
            layers.Remove(L);
            if (active == L) active = layers.Count > 0 ? layers[layers.Count - 1] : null;
            bool shared = info != null && layers.Exists(delegate (ShotLayer o) { return IsReceiptItem(o.Name) && o.Rec != null && o.Rec.Place == info.Place; });
            if (!shared)
            {
                Rectangle paper;
                if (info != null && pieceBox.TryGetValue(info.Place, out paper)) area = area.IsEmpty ? paper : Rectangle.Union(area, paper);
                area = Rectangle.Intersect(area, new Rectangle(0, 0, img.Width, img.Height));
                if (area.Width > 0 && area.Height > 0)
                {
                    Bitmap blank = new Bitmap(area.Width, area.Height, PixelFormat.Format24bppRgb);
                    using (Graphics g = Graphics.FromImage(blank)) g.Clear(BackgroundAround(area));
                    ShotLayer cover = layers.Find(delegate (ShotLayer o) { return o.Name == "Cleared space"; });
                    if (cover == null) { cover = new ShotLayer(); cover.Type = "image"; cover.Name = "Cleared space"; cover.Author = WhoAmI(); cover.LastBy = cover.Author; cover.Created = DateTime.Now; cover.LastAt = cover.Created; layers.Insert(0, cover); }
                    LayerItem it = new LayerItem(); it.Kind = "image"; it.Img = blank; it.Scale = 1f; it.A = new PointF(area.X, area.Y); it.B = new PointF(area.Width, area.Height); it.Pts.Add(new PointF(0f, 0f));
                    cover.Items.Add(it);
                }
            }
            dirty = true;
            RefreshLayerList(); canvas.Invalidate();
            UpdateThumb(); RaiseEditorsChanged();
        }
        // the color of the paper bed just outside a piece: the middle value of the points around it
        Color BackgroundAround(Rectangle a)
        {
            List<Color> seen = new List<Color>();
            Rectangle o = Rectangle.Inflate(a, 6, 6);
            for (int i = 0; i <= 24; i++)
            {
                int x = o.X + o.Width * i / 24, y = o.Y + o.Height * i / 24;
                foreach (Point p in new Point[] { new Point(x, o.Y), new Point(x, o.Bottom), new Point(o.X, y), new Point(o.Right, y) })
                    if (p.X >= 0 && p.Y >= 0 && p.X < img.Width && p.Y < img.Height) seen.Add(img.GetPixel(p.X, p.Y));
            }
            if (seen.Count == 0) return Color.White;
            seen.Sort(delegate (Color p, Color q) { return p.GetBrightness().CompareTo(q.GetBrightness()); });
            return seen[seen.Count * 2 / 3];
        }


        // sends one receipt to the book this window was opened from, and takes it off the page
        bool SendReceipt(ShotLayer L, ReceiptInfo info, out string told)
        {
            told = "";
            try
            {
                string book = Origin.Substring(BookTag.Length);
                int already, waiting = QueueForBooks(ReceiptsRoot(), book, new List<string>(new string[] { info.R[0] }), out already);
                if (waiting == 0 && already == 0) { told = "Could not send it to the books."; return false; }
                Log("Show Amit: receipt " + info.R[0] + (waiting > 0 ? " sent to the books" : " was already in the books"));
                TakeOffPage(L);
                if (waiting > 0) rSent++; else rBefore++;
                Finished((info.R[3] + " " + info.R[6]).Trim() + (waiting > 0 ? " sent to Bills." : " was already in your books."));
                return true;
            }
            catch (Exception ex) { told = ex is IOException ? "Close the \"Books handoff\" list (it may be open in Excel), then press Verified again." : "Could not send it: " + ex.Message; Log("Show Amit: send receipt (" + ex.Message + ")"); return false; }
        }

        // ---- Back to the books (3.04) ----
        // Show Amit opened by AmitBooks' Capture bill returns receipts, not the page. What is returned is written on a list
        // beside the receipts, and stays "waiting" until AmitBooks says it is in the books or the draft was removed there.
        const string BookTag = "amit-books-bill:";
        bool ForBooks { get { return (Origin ?? "").StartsWith(BookTag); } }
        static readonly object booksLock = new object();
        static string HandoffPath(string root) { return Path.Combine(root, "Books handoff.csv"); }
        static bool BookId(string s) { return System.Text.RegularExpressions.Regex.IsMatch(s ?? "", "^[0-9a-fA-F-]{8,40}$"); }
        static bool ItemName(string s) { return System.Text.RegularExpressions.Regex.IsMatch(s ?? "", "^([0-9]{6}-[0-9]{1,4}|pic-[0-9]{14,17})$"); }

        static List<string[]> ReadHandoff(string root)
        {
            List<string[]> rows = new List<string[]>();
            if (!File.Exists(HandoffPath(root))) return rows;
            foreach (string line in File.ReadAllLines(HandoffPath(root), Encoding.UTF8))
            {
                List<string> f = CsvSplit(line);
                if (f.Count >= 4 && BookId(f[0]) && ItemName(f[1])) rows.Add(new string[] { f[0], f[1], f[2], f[3] });
            }
            return rows;
        }
        static void WriteHandoff(string root, List<string[]> rows)
        {
            StringBuilder all = new StringBuilder("Book,Receipt,State,When\r\n");
            foreach (string[] r in rows) all.Append(CsvCell(r[0])).Append(',').Append(CsvCell(r[1])).Append(',').Append(CsvCell(r[2])).Append(',').Append(CsvCell(r[3])).Append("\r\n");
            Directory.CreateDirectory(root);
            string tmp = HandoffPath(root) + ".tmp";
            File.WriteAllText(tmp, all.ToString(), new UTF8Encoding(true));
            try { File.Copy(tmp, HandoffPath(root), true); }
            finally { File.Delete(tmp); }
        }
        static string Stamp() { return DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture); }

        // puts receipts on the waiting list for one book; returns how many are waiting there now, and how many are already in it
        public static int QueueForBooks(string root, string book, List<string> numbers, out int alreadyIn)
        {
            alreadyIn = 0; int waiting = 0;
            if (!BookId(book)) return 0;
            lock (booksLock)
            {
                List<string[]> rows = ReadHandoff(root);
                foreach (string n in numbers)
                {
                    if (!ItemName(n)) continue;
                    string[] r = rows.Find(delegate (string[] x) { return x[0] == book && x[1] == n; });
                    if (r != null && r[2] == "posted") { alreadyIn++; continue; }
                    if (r == null) rows.Add(new string[] { book, n, "waiting", Stamp() }); else { r[2] = "waiting"; r[3] = Stamp(); }
                    waiting++;
                }
                WriteHandoff(root, rows);
            }
            return waiting;
        }
        public static bool BooksDone(string root, string book, string number, string how)
        {
            if (how != "posted" && how != "removed") return false;
            lock (booksLock)
            {
                List<string[]> rows = ReadHandoff(root);
                string[] r = rows.Find(delegate (string[] x) { return x[0] == book && x[1] == number; });
                if (r == null) return false;
                r[2] = how; r[3] = Stamp();
                WriteHandoff(root, rows);
            }
            return true;
        }
        static bool InBooks(string root, string number)
        {
            lock (booksLock) return ReadHandoff(root).Exists(delegate (string[] x) { return x[1] == number && x[2] == "posted"; });
        }
        static string[] FiledRow(string root, string number)
        {
            int yy;
            if (number.Length < 8 || !int.TryParse(number.Substring(4, 2), out yy)) return null;
            return ReadIndex(IndexPath(root, 2000 + yy)).Find(delegate (string[] x) { return x[0] == number; });
        }
        public static string BooksWaitingJson(string root, string book)
        {
            StringBuilder js = new StringBuilder("{\"ok\":true,\"items\":[");
            int n = 0;
            if (BookId(book))
            {
                List<string[]> list;
                lock (booksLock) list = ReadHandoff(root);
                foreach (string[] e in list)
                {
                    if (e[0] != book || e[2] != "waiting") continue;
                    if (e[1].StartsWith("pic-")) { js.Append(n++ > 0 ? "," : "").Append("{\"number\":\"").Append(e[1]).Append("\",\"kind\":\"picture\",\"sent\":\"").Append(JsonEsc(e[3])).Append("\"}"); continue; }
                    string[] r = FiledRow(root, e[1]);
                    if (r == null) continue;
                    js.Append(n++ > 0 ? "," : "").Append("{\"number\":\"").Append(e[1]).Append("\",\"kind\":\"receipt\",\"shown\":\"").Append(JsonEsc(Slashed(e[1]))).Append('"');
                    string[] keys = new string[] { "date", "time", "vendor", "subtotal", "tax", "total", "paid", "card", "memo", "job", "invoice", "po", "address", "phone", "written" };
                    int[] col = new int[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 13, 15, 16, 17 };
                    for (int i = 0; i < keys.Length; i++) js.Append(",\"").Append(keys[i]).Append("\":\"").Append(JsonEsc(r[col[i]])).Append('"');
                    js.Append('}');
                }
            }
            return js.Append("]}").ToString();
        }
        public static byte[] BooksPicture(string root, string number)
        {
            if (!ItemName(number)) return null;
            string file;
            if (number.StartsWith("pic-")) file = Path.Combine(Path.Combine(root, "Sent pictures"), number + ".jpg");
            else { int yy; if (!int.TryParse(number.Substring(4, 2), out yy)) return null; file = Path.Combine(Path.Combine(root, (2000 + yy).ToString()), number + ".jpg"); }
            return File.Exists(file) ? File.ReadAllBytes(file) : null;
        }
        internal static string BooksRoot() { return ReceiptsRoot(); }

        // what is known about a receipt on the page, found in the year's list when the page was opened again later
        ReceiptInfo InfoOf(ShotLayer L)
        {
            if (L.Rec != null) return L.Rec;
            string[] row = FiledRow(ReceiptsRoot(), L.Name.Split(' ')[0].Replace("/", ""));
            if (row == null) return null;
            ReceiptInfo info = new ReceiptInfo(); info.R = row; info.Problem = CheckOf(row); L.Rec = info;
            return info;
        }

        // Return to form, for the books: only the receipts go back; a page nobody read as receipts can go back as one picture
        void ReturnToBooks()
        {
            if (receiptsBusy) { status.Text = "Amit is still reading the receipts. Press Return to form when the list appears."; return; }
            if (!CloseReceiptForms()) return;
            if (!layers.Exists(delegate (ShotLayer o) { return IsReceiptItem(o.Name); }) && layers.Exists(delegate (ShotLayer o) { return o.Name == "Cleared space"; }))
            {
                IntPtr home = showAmitReturnHwnd;      // every receipt has gone: just go back
                dirty = false; Close();
                if (home != IntPtr.Zero) ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(350); FocusWindow(home); });
                return;
            }
            string book = Origin.Substring(BookTag.Length), root = ReceiptsRoot();
            List<string> good = new List<string>(); ShotLayer first = null; int found = 0, bad = 0;
            foreach (ShotLayer L in layers)
            {
                if (!L.Visible || !IsReceiptItem(L.Name)) continue;
                found++;
                ReceiptInfo info = InfoOf(L);
                if (info != null && info.Done.Length > 0) continue;
                if (info == null || info.Bad || info.R[0].Length == 0) { bad++; if (first == null) first = L; continue; }
                if (!good.Contains(info.R[0])) good.Add(info.R[0]);
            }
            if (bad > 0)
            {
                string many = bad + (bad == 1 ? " receipt needs" : " receipts need") + " checking.";
                if (good.Count == 0) { MessageBox.Show(this, many + " Check " + (bad == 1 ? "it" : "them") + " first, then press Return to form.", "Return to form", MessageBoxButtons.OK, MessageBoxIcon.Information); OpenReceipt(first); return; }
                DialogResult a = MessageBox.Show(this, many + " Check now?\n\nYes = check now.\nNo = return the other " + good.Count + " and keep the red ones here.", "Return to form", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (a == DialogResult.Cancel) return;
                if (a == DialogResult.Yes) { OpenReceipt(first); return; }
            }
            if (found == 0)
            {
                DialogResult a = MessageBox.Show(this, "This page has not been read as receipts.\n\nYes = send it to the books as one picture.\nNo = stay here (press Receipts first).", "Return to form", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (a != DialogResult.Yes) return;
                lastViewPath = null; DoSaveView();
                if (lastViewPath == null || !File.Exists(lastViewPath)) { status.Text = "Could not save the picture to send."; return; }
                string name = "pic-" + DateTime.Now.ToString("yyyyMMddHHmmssfff", System.Globalization.CultureInfo.InvariantCulture);
                string dir = Path.Combine(root, "Sent pictures"); Directory.CreateDirectory(dir);
                using (Bitmap p = LoadCopy(lastViewPath)) p.Save(Path.Combine(dir, name + ".jpg"), ImageFormat.Jpeg);
                good.Add(name);
            }
            int already, waiting = QueueForBooks(root, book, good, out already);
            Log("Show Amit: returned to the books: " + waiting + " waiting, " + already + " already in");
            if (waiting == 0) { status.Text = already > 0 ? "Those are already in the books. Nothing new to return." : "Nothing could be returned."; return; }
            IntPtr back = showAmitReturnHwnd;
            Close();
            if (back != IntPtr.Zero) ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(350); bool ok = FocusWindow(back); Log("Show Amit: focus returned to the books window: " + ok); });
        }

        // double-click on a receipt: its picture, large, with everything known about it, to check, correct and add to
        void OpenReceipt(ShotLayer L) { OpenReceipt(L, 0, 1, ""); }
        void OpenReceipt(ShotLayer L, int slot, int stack, string place)
        {
            if (L == null || !IsReceiptItem(L.Name)) return;
            Form had;
            if (receiptForms.TryGetValue(L, out had) && !had.IsDisposed) { had.Activate(); return; }
            ReceiptInfo info = L.Rec;
            if (info == null)
            {
                // a page opened again later: the list still holds the receipt, found by its number
                string head = L.Name.Split(' ')[0].Replace("/", "");
                int yy;
                if (head.Length > 7 && int.TryParse(head.Substring(4, 2), out yy))
                {
                    string[] row = ReadIndex(IndexPath(ReceiptsRoot(), 2000 + yy)).Find(delegate (string[] x) { return x[0] == head; });
                    if (row != null) { info = new ReceiptInfo(); info.R = row; info.Problem = CheckOf(row); L.Rec = info; }
                }
                if (info == null) { status.Text = "The details of this item are not kept. Press Receipts to read the page again."; return; }
            }
            DateTime day;
            Bitmap picture = null;
            try
            {
                if (info.R[0].Length > 0 && DayOf(info.R[1], out day))
                {
                    string file = Path.Combine(Path.Combine(ReceiptsRoot(), day.Year.ToString()), info.R[0] + ".jpg");
                    if (File.Exists(file)) picture = LoadCopy(file);
                }
                if (picture == null && info.Shot != null) picture = StampReceipt(info.Shot, info.R[0], info.Bad);
            }
            catch (Exception ex) { Log("Show Amit: receipt picture (" + ex.Message + ")"); }

            Rectangle wa = popupAreaOverride.IsEmpty ? Screen.FromControl(this).WorkingArea : popupAreaOverride;
            Form f = new Form(); f.Tag = slot; receiptForms[L] = f;
            string suffix = place.Length > 0 ? "   (" + place + ")" : "";
            f.Text = "Receipt " + (info.R[0].Length > 0 ? Slashed(info.R[0]) : "not filed yet");
            f.BackColor = Color.FromArgb(24, 26, 34); f.ForeColor = Color.White; f.Font = new Font("Segoe UI", 10f);
            const int STEP = 34;
            int spread = STEP * (stack - 1);
            f.ClientSize = new Size(Math.Min(1040, wa.Width - 60 - spread), Math.Min(840, wa.Height - 80 - spread));
            f.StartPosition = FormStartPosition.Manual; f.ShowInTaskbar = false; f.MinimizeBox = false;
            f.Location = new Point(wa.X + Math.Max(0, (wa.Width - f.Width - spread) / 2) + STEP * slot, wa.Y + Math.Max(0, (wa.Height - f.Height - spread) / 2) + STEP * slot);
            string mark = info.Done.Length > 0 ? "ALREADY PROCESSED" : info.Twin.Length > 0 ? "POSSIBLE DUPLICATE" : "";
            if (picture == null) picture = new Bitmap(400, 200, PixelFormat.Format24bppRgb);
            else if (mark.Length > 0) { Bitmap marked = StampAcross(picture, mark); picture.Dispose(); picture = marked; }
            // the picture works like Show Amit: wheel zooms where the pointer is, drag moves it, double-click zooms in or fits again
            Panel left = new Panel(); left.Dock = DockStyle.Fill;
            ZoomCanvas zc = new ZoomCanvas(picture); zc.Dock = DockStyle.Fill; zc.BackColor = Color.FromArgb(40, 43, 54); zc.BaseCursor = Cursors.Hand; zc.Cursor = Cursors.Hand;
            Panel bar = new Panel(); bar.Dock = DockStyle.Bottom; bar.Height = 50; bar.BackColor = Color.FromArgb(30, 33, 43);
            Label percent = new Label(); percent.SetBounds(58, 13, 58, 24); percent.TextAlign = ContentAlignment.MiddleCenter; percent.ForeColor = Color.FromArgb(212, 175, 55); bar.Controls.Add(percent);
            bool fitted = true, fitting = false;
            Action fit = delegate { fitting = true; zc.FitView(true); fitting = false; fitted = true; percent.Text = (int)Math.Round(zc.Zoom * 100) + "%"; };
            zc.ViewChanged += delegate { if (!fitting) fitted = false; percent.Text = (int)Math.Round(zc.Zoom * 100) + "%"; };
            Func<string, int, int, Button> tool = delegate (string words, int x, int w) { Button b = MakeButton(words, 0, w, false); b.Location = new Point(x, 9); b.Height = 32; bar.Controls.Add(b); return b; };
            Func<Point> middle = delegate { return new Point(zc.Width / 2, zc.Height / 2); };
            tool("-", 12, 40).Click += delegate { zc.ZoomAt(middle(), -120); };
            tool("+", 122, 40).Click += delegate { zc.ZoomAt(middle(), 120); };
            tool("Fit", 170, 62).Click += delegate { fit(); };
            tool("Wide", 240, 70).Click += delegate
            {
                // as wide as the view, starting at the top: the easiest way to read a long receipt
                fit();
                float want = (zc.Width - 16f) / zc.Img.Width;
                if (want > zc.Zoom) { zc.ZoomAt(middle(), (int)Math.Round(120 * Math.Log(want / zc.Zoom) / Math.Log(1.2))); zc.PanBy(0, 100000); zc.PanBy(0, -(zc.ToScreen(new PointF(0f, 0f)).Y - 8)); }
            };
            Action<RotateFlipType> turn = delegate (RotateFlipType how) { zc.Img.RotateFlip(how); fit(); };
            tool("Turn left", 318, 96).Click += delegate { turn(RotateFlipType.Rotate270FlipNone); };
            tool("Turn right", 422, 100).Click += delegate { turn(RotateFlipType.Rotate90FlipNone); };
            zc.DoubleClickedAt += delegate (Point p) { if (fitted) zc.ZoomAt(p, 600); else fit(); };
            zc.Resize += delegate { if (fitted) fit(); };
            WheelFilter wheeling = new WheelFilter(zc, f); Application.AddMessageFilter(wheeling);
            Action<Bitmap> swap = delegate (Bitmap next) { Bitmap gone = zc.Img; zc.Img = next; if (gone != null) gone.Dispose(); fit(); };
            left.Controls.Add(zc); left.Controls.Add(bar);
            Panel side = new Panel(); side.Dock = DockStyle.Right; side.Width = 430; side.AutoScroll = true;
            Label state = new Label(); state.SetBounds(16, 12, 390, 48); state.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            side.Controls.Add(state);
            string[] names = new string[] { "Vendor", "Address", "Phone", "Date", "Time", "Paid with", "Card ends", "What was bought", "Written on it", "Invoice / trans. no.", "PO number", "Subtotal", "Tax", "Total" };
            int[] col = new int[] { 3, 15, 16, 1, 2, 7, 8, 9, 17, 12, 13, 4, 5, 6 };
            const int SUB = 11, TAX = 12, TOT = 13, PO = 10;
            TextBox[] box = new TextBox[names.Length];
            int y = 66;
            for (int i = 0; i < names.Length; i++)
            {
                if (i == 9) y += 12;
                if (i == SUB) { Panel rule = new Panel(); rule.SetBounds(16, y + 6, 389, 2); rule.BackColor = Color.FromArgb(212, 175, 55); side.Controls.Add(rule); y += 18; }
                Label l = new Label(); l.Text = names[i]; l.SetBounds(16, y + 4, 130, 22); l.ForeColor = Color.FromArgb(170, 175, 190);
                TextBox t = new TextBox(); t.SetBounds(150, y, 255, 26); t.BackColor = Color.FromArgb(38, 42, 54); t.ForeColor = Color.White; t.BorderStyle = BorderStyle.FixedSingle;
                if (i >= SUB) { t.SetBounds(255, y, 150, 26); t.TextAlign = HorizontalAlignment.Right; if (i == TOT) { t.Font = new Font("Segoe UI", 12f, FontStyle.Bold); l.ForeColor = Color.White; l.Font = new Font("Segoe UI", 11f, FontStyle.Bold); } }
                side.Controls.Add(l); side.Controls.Add(t); box[i] = t; y += i >= SUB ? 31 : 30;
            }
            Label off = new Label(); off.SetBounds(16, y + 2, 389, 22); off.TextAlign = ContentAlignment.MiddleRight; off.ForeColor = Color.FromArgb(255, 95, 95); side.Controls.Add(off); y += 28;
            Button save = MakeButton("Verified", 0, 150, true); save.Location = new Point(255, y); side.Controls.Add(save); y += 40;
            Label said = new Label(); said.SetBounds(16, y, 390, 60); said.ForeColor = Color.FromArgb(212, 175, 55); side.Controls.Add(said);

            bool dirty = false, filling = false;
            string warned = "";
            string[] money = new string[3];            // what the tally last held, to see which figure the person changed
            Func<int, string> shown = delegate (int i) { return box[i].Text.Replace("$", "").Replace(",", "").Trim(); };
            Action tally = delegate
            {
                decimal a = Money(shown(SUB)), b = Money(shown(TAX)), c = Money(shown(TOT));
                off.Text = shown(SUB).Length > 0 && shown(TOT).Length > 0 && Math.Abs(a + b - c) > 0.02m ? "Subtotal plus tax is off from the total by $" + Math.Abs(c - a - b).ToString("0.00") : "";
            };
            // the total is what the bank sees, so it holds: a new total or tax moves the subtotal, a new subtotal moves the tax
            Action<int> settle = delegate (int k)
            {
                string now = shown(k);
                if (filling || now == money[k - SUB]) return;
                money[k - SUB] = now;
                decimal v, t = Money(shown(TOT));
                if (now.Length > 0 && !decimal.TryParse(now, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out v)) { tally(); return; }
                filling = true;
                if (now.Length > 0) box[k].Text = "$" + Money(now).ToString("0.00");
                if (shown(TOT).Length > 0)
                {
                    if (k == SUB && now.Length > 0 && t >= Money(shown(SUB))) box[TAX].Text = "$" + (t - Money(shown(SUB))).ToString("0.00");
                    else if (k != SUB && t >= Money(shown(TAX))) box[SUB].Text = "$" + (t - Money(shown(TAX))).ToString("0.00");
                }
                for (int i = 0; i < 3; i++) money[i] = shown(SUB + i);
                filling = false; tally();
            };
            Action fill = delegate
            {
                filling = true;
                for (int i = 0; i < names.Length; i++)
                {
                    string v = info.R[col[i]]; DateTime d;
                    if (col[i] == 1 && DayOf(v, out d)) v = d.ToString("MM/dd/yy", System.Globalization.CultureInfo.InvariantCulture);
                    if (i >= SUB && v.Length > 0) v = "$" + v;
                    box[i].Text = v;
                }
                for (int i = 0; i < 3; i++) money[i] = shown(SUB + i);
                state.Text = info.Bad ? "CHECK: " + info.Problem : (info.R[0].Length > 0 && InBooks(ReceiptsRoot(), info.R[0]) ? "Verified - in the books" : "Verified");
                state.ForeColor = info.Bad ? Color.FromArgb(255, 95, 95) : Color.FromArgb(110, 215, 130);
                if (info.Done.Length > 0) { state.Text = info.Done + ". Nothing is sent again."; state.ForeColor = Color.FromArgb(255, 170, 60); }
                else if (info.Twin.Length > 0) { state.Text = "Possible duplicate of " + info.Twin + ": same date, total and card."; state.ForeColor = Color.FromArgb(255, 170, 60); }
                f.Text = "Receipt " + (info.R[0].Length > 0 ? Slashed(info.R[0]) + "  " + (info.R[3] + " " + info.R[6]).Trim() : "not filed yet") + suffix;
                tally(); filling = false; dirty = false;
            };
            fill();
            box[PO].Leave += delegate { string v = box[PO].Text.Trim(); if (v.Length > 0 && !GoodCode(CodeIn(v).Length > 0 ? CodeIn(v) : v)) said.Text = "Invalid PO number."; else if (said.Text.StartsWith("Invalid PO")) said.Text = ""; };
            foreach (TextBox t in box) t.TextChanged += delegate { if (!filling) dirty = true; };
            for (int i = SUB; i <= TOT; i++) { int k = i; box[k].Leave += delegate { settle(k); }; }

            Func<bool> keep = delegate
            {
                for (int i = SUB; i <= TOT; i++) settle(i);
                string[] edit = (string[])info.R.Clone();
                for (int i = 0; i < names.Length; i++) edit[col[i]] = box[i].Text.Replace('\t', ' ').Trim();
                if (edit[13].Length > 0)
                {
                    string code = CodeIn(edit[13]); if (code.Length > 0) edit[13] = code;
                    // a number that fails the check is said plainly; the person may still keep it by pressing again
                    if (!GoodCode(edit[13]) && warned != edit[13]) { warned = edit[13]; said.Text = "Invalid PO number. Fix it, or press the button again to keep it as it is."; box[PO].Focus(); return false; }
                }
                if (edit[1].Length > 0)
                {
                    DateTime d;
                    if (!DateTime.TryParseExact(edit[1], new string[] { "M/d/yy", "M/d/yyyy", "yyyy-MM-dd" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d)) { said.Text = "Write the date like 11/27/26."; return false; }
                    edit[1] = d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                }
                foreach (int k in new int[] { 4, 5, 6 })
                {
                    string m = edit[k].Replace("$", "").Replace(",", "").Trim(); decimal v;
                    if (m.Length == 0) { edit[k] = ""; continue; }
                    if (!decimal.TryParse(m, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out v)) { said.Text = "Subtotal, tax and total need to be amounts, like 15.85."; return false; }
                    edit[k] = v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                }
                StringBuilder digits = new StringBuilder();
                foreach (char ch in edit[8]) if (ch >= '0' && ch <= '9') digits.Append(ch);
                if (digits.Length > 0 && digits.Length < 4) { said.Text = "Card ends needs the last four digits."; return false; }
                edit[8] = digits.Length == 0 ? "" : digits.ToString(digits.Length - 4, 4);
                edit[14] = "yes";
                string told; bool done;
                try { done = SaveReceipt(ReceiptsRoot(), info.R, edit, info.Shot, out told); }
                catch (Exception ex) { said.Text = ex is IOException ? "Close the Receipts list (it may be open in Excel), then press Verified again." : "Could not save: " + ex.Message; Log("Show Amit: receipt save (" + ex.Message + ")"); return false; }
                said.Text = told;
                if (!done) return false;
                if (edit[0].Length == 0) edit[14] = "";
                info.R = edit;
                string check = CheckOf(edit);
                if (edit[0].Length == 0) check = check.Length > 0 ? check + ", not filed" : "not filed";
                info.Problem = check;
                if (layers.Contains(L)) { ShowOnPage(L, info); RefreshLayerList(); canvas.Invalidate(); }
                DateTime now;
                if (edit[0].Length > 0 && DayOf(edit[1], out now))
                {
                    string file = Path.Combine(Path.Combine(ReceiptsRoot(), now.Year.ToString()), edit[0] + ".jpg");
                    if (File.Exists(file)) swap(LoadCopy(file));
                }
                fill();
                return true;
            };
            // Verified: saved, and when this window came from the books, that one receipt goes there and leaves the page
            Func<bool> verify = delegate
            {
                if (!keep()) return false;
                bool keptPo = info.Problem == "invalid PO number" && warned == info.R[13];     // the person pressed Verified again to keep it
                if (info.R[0].Length == 0 || (info.Bad && !keptPo)) { said.Text = (said.Text + " Still red: " + info.Problem).Trim(); return false; }
                if (ForBooks) { string why; if (!SendReceipt(L, info, out why)) { said.Text = why; return false; } }
                return true;
            };
            bool done1 = false;
            if (info.Done.Length > 0)
            {
                foreach (TextBox t in box) t.ReadOnly = true;
                save.Text = "OK, clear it";
                save.Click += delegate { done1 = true; TakeOffPage(L); rBefore++; Finished("Already processed receipt cleared."); f.Close(); };
            }
            else if (info.Twin.Length > 0)
            {
                save.Text = "Different purchase"; save.Width = 175; save.Left = 230;
                Button same = MakeButton("Same receipt", 0, 175, false); same.Location = new Point(40, save.Top); side.Controls.Add(same);
                said.Text = "Same receipt: nothing is filed. Different purchase: it is filed" + (ForBooks ? " and sent to Bills." : ".");
                same.Click += delegate { done1 = true; TakeOffPage(L); rSame++; Log("Show Amit: possible duplicate of " + info.Twin + " set aside"); Finished("Duplicate set aside."); f.Close(); };
                save.Click += delegate
                {
                    string was = info.Twin; info.Twin = "";
                    if (verify()) { done1 = true; f.Close(); }
                    else if (info.R[0].Length == 0) info.Twin = was; else { same.Visible = false; save.Text = "Verified"; }
                };
            }
            else save.Click += delegate { if (verify()) { done1 = true; f.Close(); } };
            f.FormClosing += delegate (object s, FormClosingEventArgs e)
            {
                if (!dirty || done1 || info.Done.Length > 0 || info.Twin.Length > 0) return;
                DialogResult a = MessageBox.Show(f, "Keep your changes and mark this receipt verified?" + (ForBooks ? "\nIt will go to Bills." : ""), "Receipt", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (a == DialogResult.Cancel || (a == DialogResult.Yes && !verify())) e.Cancel = true;
            };
            f.FormClosed += delegate
            {
                Application.RemoveMessageFilter(wheeling);
                if (zc.Img != null) zc.Img.Dispose();
                Form mine; if (receiptForms.TryGetValue(L, out mine) && mine == f) receiptForms.Remove(L);
                if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate { FrontReceipt(); });
            };
            f.Controls.Add(left); f.Controls.Add(side);
            f.Shown += delegate { fit(); };
            f.Show(this);
            fit();
        }

        // ---- Rotate, Flip, Select and Clear (2.94) ----
        List<Action> turnUndo = new List<Action>();     // newest last; null = a mark added after a turn

        // the area dragged with Select becomes its own picture item, exactly where it was; what is underneath is not changed
        void MakeSelection(RectangleF r)
        {
            canvas.Invalidate();
            Rectangle a = Rectangle.Intersect(Rectangle.Round(r), new Rectangle(0, 0, img.Width, img.Height));
            if (a.Width < 6 || a.Height < 6) { status.Text = "Drag a larger box over the picture."; return; }
            try
            {
                Bitmap part = new Bitmap(a.Width, a.Height, PixelFormat.Format24bppRgb);
                using (Bitmap all = RenderComposite())
                using (Graphics g = Graphics.FromImage(part)) g.DrawImage(all, new Rectangle(0, 0, a.Width, a.Height), a, GraphicsUnit.Pixel);
                int n = 1;
                foreach (ShotLayer o in layers) if (o.Name != null && o.Name.StartsWith("Selection ")) n++;
                ShotLayer L = NewLayer("image");
                L.Name = "Selection " + n;
                LayerItem it = new LayerItem();
                it.Kind = "image"; it.Img = part; it.Scale = 1f; it.A = new PointF(a.X, a.Y); it.B = new PointF(a.Width, a.Height); it.Pts.Add(new PointF(0f, 0f));
                AddItem(it);
                RefreshLayerList();
                SetTool("move");
                SetSelection(it, L);
                status.Text = L.Name + " is its own item now. Drag it, resize it, rotate or flip it. The picture underneath is not changed.";
                Log("Show Amit: " + L.Name + " " + a.Width + "x" + a.Height + " on #" + Seq);
            }
            catch (Exception ex) { status.Text = "Could not select that area: " + ex.Message; Log("Show Amit: select failed (" + ex.Message + ")"); }
        }

        // how: "right", "left" (a quarter turn), "across" (flip left to right), "down" (flip upside down)
        static PointF TurnPoint(PointF p, string how, float cx, float cy)
        {
            float x = p.X - cx, y = p.Y - cy;
            if (how == "right") return new PointF(cx - y, cy + x);
            if (how == "left") return new PointF(cx + y, cy - x);
            if (how == "across") return new PointF(cx - x, cy + y);
            return new PointF(cx + x, cy - y);
        }

        static RectangleF TurnRect(RectangleF r, Func<PointF, PointF> map)
        {
            PointF a = map(new PointF(r.Left, r.Top)), b = map(new PointF(r.Right, r.Bottom));
            return new RectangleF(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        }

        static RotateFlipType TurnType(string how)
        {
            if (how == "right") return RotateFlipType.Rotate90FlipNone;
            if (how == "left") return RotateFlipType.Rotate270FlipNone;
            if (how == "across") return RotateFlipType.RotateNoneFlipX;
            return RotateFlipType.RotateNoneFlipY;
        }

        // turns one mark with the given point map; returns how to put it back exactly as it was
        Action TurnItem(LayerItem it, string how, Func<PointF, PointF> map)
        {
            string kind = it.Kind; PointF oa = it.A, ob = it.B; Bitmap oi = it.Img; float os = it.Scale; List<PointF> op = new List<PointF>(it.Pts);
            Action back = delegate { it.Kind = kind; it.A = oa; it.B = ob; it.Img = oi; it.Scale = os; it.Pts = new List<PointF>(op); };
            if (it.Kind == "text")      // words cannot be turned as words: they become a picture of themselves (Undo gives the words back)
            {
                RectangleF tb = ItemBounds(it);
                Bitmap words = new Bitmap(Math.Max(1, (int)Math.Ceiling((tb.Width + 4f) * 2f)), Math.Max(1, (int)Math.Ceiling((tb.Height + 4f) * 2f)));
                using (Graphics g = Graphics.FromImage(words))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    g.ScaleTransform(2f, 2f); g.TranslateTransform(2f - tb.X, 2f - tb.Y);
                    DrawTextMark(g, it);
                }
                it.Kind = "image"; it.Img = words; it.Scale = 0.5f; it.A = new PointF(tb.X - 2f, tb.Y - 2f); it.B = new PointF(words.Width * 0.5f, words.Height * 0.5f);
                it.Pts = new List<PointF>(); it.Pts.Add(new PointF(0f, 0f));
            }
            if (it.Kind == "image")
            {
                if (it.Img == null) return back;
                EnsureBox(it);
                RectangleF win = new RectangleF(it.A.X, it.A.Y, it.B.X, it.B.Y);
                RectangleF pic = new RectangleF(it.A.X + it.Pts[0].X, it.A.Y + it.Pts[0].Y, it.Img.Width * it.Scale, it.Img.Height * it.Scale);
                RectangleF nw = TurnRect(win, map), np = TurnRect(pic, map);
                Bitmap turned = new Bitmap(it.Img); turned.RotateFlip(TurnType(how));
                it.Img = turned; it.A = new PointF(nw.X, nw.Y); it.B = new PointF(nw.Width, nw.Height);
                it.Pts = new List<PointF>(); it.Pts.Add(new PointF(np.X - nw.X, np.Y - nw.Y));
            }
            else
            {
                it.A = map(it.A); it.B = map(it.B);
                List<PointF> moved = new List<PointF>();
                foreach (PointF q in it.Pts) moved.Add(map(q));
                it.Pts = moved;
            }
            return back;
        }

        // Rotate or Flip: the selected item; with nothing selected, the whole picture and everything on it
        void DoTurn(string how)
        {
            CommitEditor();
            if (BlankStart) { status.Text = "There is no picture yet."; return; }
            string word = how == "right" ? "Rotated right" : how == "left" ? "Rotated left" : how == "across" ? "Flipped left to right" : "Flipped upside down";
            try
            {
                if (selItem != null && selLayer != null)
                {
                    LayerItem it = selItem; ShotLayer L = selLayer;
                    RectangleF b = ItemBounds(it);
                    float cx = b.X + b.Width / 2f, cy = b.Y + b.Height / 2f;
                    turnUndo.Add(TurnItem(it, how, delegate (PointF q) { return TurnPoint(q, how, cx, cy); }));
                    delItem = null; delLayer = null;
                    Touch(L); AfterTurn();
                    SetSelection(it, L);
                    status.Text = word + ": the selected item on \"" + L.Name + "\". Ctrl+Z undoes it.";
                    return;
                }
                List<Action> backs = new List<Action>();
                float w = img.Width, h = img.Height;
                Func<PointF, PointF> map = delegate (PointF q)
                {
                    if (how == "right") return new PointF(h - q.Y, q.X);
                    if (how == "left") return new PointF(q.Y, w - q.X);
                    if (how == "across") return new PointF(w - q.X, q.Y);
                    return new PointF(q.X, h - q.Y);
                };
                foreach (ShotLayer L in layers) foreach (LayerItem it in L.Items) backs.Add(TurnItem(it, how, map));
                img.RotateFlip(TurnType(how)); if (baseKept != null) baseKept.RotateFlip(TurnType(how));
                string undoHow = how == "right" ? "left" : how == "left" ? "right" : how;
                turnUndo.Add(delegate { img.RotateFlip(TurnType(undoHow)); if (baseKept != null) baseKept.RotateFlip(TurnType(undoHow)); foreach (Action a in backs) a(); FitPicture(); });
                delItem = null; delLayer = null;
                dirty = true; FitPicture(); AfterTurn();
                status.Text = word + ": the whole picture and everything on it. Ctrl+Z undoes it.";
            }
            catch (Exception ex) { status.Text = "Could not do that: " + ex.Message; Log("Show Amit: " + how + " failed (" + ex.Message + ")"); }
        }

        void AfterTurn()
        {
            dirty = true;
            canvas.Invalidate(); ShowLayerInfo();
            UpdateThumb(); RaiseEditorsChanged();
        }

        // Clear: this window is emptied back to the Show Amit start page (pictures already saved in the folder stay there)
        void DoClear()
        {
            CommitEditor();
            if (BlankStart && layers.Count == 0) { status.Text = "The window is already empty."; return; }
            DialogResult r = MessageBox.Show(this, "Clear everything off this window?\n\nThe picture and everything on it are removed. Anything not saved is lost.", "Clear", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
            Log("Show Amit: Clear on #" + Seq);
            discardOnClose = true;
            OpenShowAmitEmpty(Origin, true);
            Close();
        }

        static Bitmap ToolGlyph(string kind, Color ink)
        {
            Bitmap bm = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bm))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(ink, 1.5f))
                using (SolidBrush b = new SolidBrush(ink))
                {
                    if (kind == "full")
                    {
                        g.DrawLines(p, new Point[] { new Point(1, 5), new Point(1, 1), new Point(5, 1) }); g.DrawLines(p, new Point[] { new Point(11, 1), new Point(15, 1), new Point(15, 5) });
                        g.DrawLines(p, new Point[] { new Point(15, 11), new Point(15, 15), new Point(11, 15) }); g.DrawLines(p, new Point[] { new Point(5, 15), new Point(1, 15), new Point(1, 11) });
                    }
                    else if (kind == "select") { p.DashPattern = new float[] { 2f, 1.5f }; g.DrawRectangle(p, 2, 2, 12, 12); }
                    else if (kind == "left" || kind == "right")
                    {
                        if (kind == "left") { g.TranslateTransform(16f, 0f); g.ScaleTransform(-1f, 1f); }
                        g.DrawRectangle(p, 1, 8, 8, 6);
                        g.DrawArc(p, 3f, 2f, 10f, 9f, 230f, 130f);
                        g.FillPolygon(b, new PointF[] { new PointF(10f, 6f), new PointF(16f, 6f), new PointF(13f, 11f) });
                    }
                    else
                    {
                        if (kind == "down") { g.TranslateTransform(8f, 8f); g.RotateTransform(90f); g.TranslateTransform(-8f, -8f); }
                        using (Pen d = new Pen(ink, 1.2f)) { d.DashStyle = DashStyle.Dot; g.DrawLine(d, 8, 0, 8, 16); }
                        g.DrawPolygon(p, new PointF[] { new PointF(6f, 3f), new PointF(1f, 13f), new PointF(6f, 13f) });
                        g.FillPolygon(b, new PointF[] { new PointF(10f, 3f), new PointF(15f, 13f), new PointF(10f, 13f) });
                    }
                }
            }
            return bm;
        }

        // ---- Open file / Screenshot / Mobile / Scanner (2.93) ----
        // the four buttons sit on the top line, left of Clear; when the window is too narrow for the words they show their icons only
        void LayoutAddButtons()
        {
            if (bScan == null || bClear == null || tabs == null) return;
            Button[] bs = new Button[] { bAddPic, bCapture, bMobile, bScan };
            string[] names = new string[] { "Open file", "Screenshot", "Mobile", "Scanner" };
            int[] full = new int[] { 112, 122, 98, 102 };
            const int gap = 6;
            int edge = top.ClientSize.Width - 336;      // just left of Clear
            bool wide = edge - (112 + 122 + 98 + 102 + 3 * gap) >= 524;
            int right = edge;
            for (int i = bs.Length - 1; i >= 0; i--)
            {
                int bw = wide ? full[i] : 40;
                right -= bw;
                bs[i].Text = wide ? names[i] : "";
                bs[i].SetBounds(right, 8, bw, 32);
                right -= gap;
            }
            tabs.Width = Math.Max(10, right - 456);
        }

        static Bitmap AddGlyph(string kind)
        {
            Bitmap bm = new Bitmap(20, 20);
            using (Graphics g = Graphics.FromImage(bm))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color ink = Color.FromArgb(241, 213, 138);
                using (Pen p = new Pen(ink, 1.6f))
                {
                    p.LineJoin = LineJoin.Round;
                    if (kind == "file") g.DrawPolygon(p, new Point[] { new Point(2, 4), new Point(7, 4), new Point(9, 6), new Point(18, 6), new Point(18, 16), new Point(2, 16) });
                    else if (kind == "shot")
                    {
                        g.DrawLines(p, new Point[] { new Point(2, 7), new Point(2, 3), new Point(6, 3) });
                        g.DrawLines(p, new Point[] { new Point(14, 3), new Point(18, 3), new Point(18, 7) });
                        g.DrawLines(p, new Point[] { new Point(18, 13), new Point(18, 17), new Point(14, 17) });
                        g.DrawLines(p, new Point[] { new Point(6, 17), new Point(2, 17), new Point(2, 13) });
                        using (Pen dp = new Pen(ink, 1.3f)) { dp.DashStyle = DashStyle.Dash; g.DrawRectangle(dp, 6, 7, 8, 6); }
                    }
                    else if (kind == "mobile") { g.DrawRectangle(p, 5, 2, 10, 16); g.DrawLine(p, 8, 15, 12, 15); }
                    else { g.DrawLine(p, 4, 3, 16, 9); g.DrawRectangle(p, 2, 9, 16, 8); g.DrawLine(p, 5, 13, 11, 13); g.DrawLine(p, 14, 13, 15, 13); }
                }
            }
            return bm;
        }

        // back onto this window's own thread; nothing happens if the window was closed while waiting
        void OnEditor(Action a)
        {
            try { if (!IsDisposed && IsHandleCreated) BeginInvoke(a); }
            catch (Exception ex) { Log("Show Amit: the editor was closed before a picture arrived (" + ex.Message + ")"); }
        }

        void PlaceFilePicture(string file, string layerName)
        {
            Bitmap b;
            using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (Image src = Image.FromStream(fs)) { b = new Bitmap(src); }
            CommitEditor();
            BeginPlaceImage(b);
            pendingLayerName = layerName;
            PlacePendingImage(new Point(40, 40));
            FitPicture();
        }

        void DoMobilePhoto()
        {
            if (mobileBusy || capturing) { status.Text = "Something is already on its way. One moment."; return; }
            mobileBusy = true;
            status.Text = "Looking for photos from your phone...";
            Log("Show Amit: Mobile button on #" + Seq);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string reply = null;
                try { reply = MobileCall("/api/mobile/pull", "{}"); }
                finally { mobileBusy = false; }
                OnEditor(delegate { MobilePhotoArrived(reply); });
            });
        }

        void MobilePhotoArrived(string reply)
        {
            try
            {
                if (reply == null) { status.Text = "The Amit helper did not answer. Try Update and reload on the bar."; return; }
                if (reply.IndexOf("\"not_connected\"") >= 0) { status.Text = "This computer is not connected to your phone yet."; return; }
                if (reply.IndexOf("\"ok\":false") >= 0) { status.Text = "The phone photos could not be fetched just now. Try again in a moment."; Log("Show Amit: Mobile: " + reply); return; }
                List<string> files = new List<string>(); List<long> ids = new List<long>(); List<string> notes = new List<string>();
                ParsePhonePhotos(reply, ids, files, notes);
                if (files.Count == 0) { status.Text = "No new photos from your phone. On the phone: Amit Mobile, then Send to computer."; return; }
                int last = files.Count - 1;
                string file = files[last]; long rowId = ids[last]; string note = notes[last];
                Log("Show Amit: Mobile: " + files.Count + " new photo(s) for #" + Seq);
                if (BlankStart)
                {
                    if ((Origin ?? "").Length > 0) OpenAnyFile(file, Origin, AutoStep == "photo");
                    else
                    {
                        Bitmap bmp;
                        using (Bitmap raw = new Bitmap(file)) bmp = new Bitmap(raw);
                        Thread t = new Thread(delegate ()
                        {
                            try { using (ShowAmitForm ef = new ShowAmitForm(bmp)) { ef.AttachPhoneNote(file, rowId); if (note.Length > 0) ef.PresetNote(note); Application.Run(ef); } }
                            catch (Exception ex) { Log("Show Amit: Mobile: the editor: " + ex.Message); }
                        });
                        t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
                    }
                    discardOnClose = true; Close(); return;
                }
                PlaceFilePicture(file, "Phone photo");
                status.Text = "Added the newest photo from your phone." + (files.Count > 1 ? " The other " + (files.Count - 1) + " are in the Show Amit folder." : "") + (note.Length > 0 ? " Its note: " + note : "");
            }
            catch (Exception ex) { status.Text = "Could not add the phone photo: " + ex.Message; Log("Show Amit: Mobile failed (" + ex.Message + ")"); }
        }

        static volatile bool scanBusy;

        // asks the shared helper to scan one page; the picture is saved in the Show Amit folder. Returns the file, or null with the reason in problem
        static string ScanToFile(out string problem)
        {
            problem = "";
            try
            {
                string reply;
                try
                {
                    System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://localhost:" + bridgePort + "/scan");
                    rq.Method = "POST"; rq.ContentType = "text/plain; charset=utf-8"; rq.ContentLength = 0; rq.Timeout = 180000; rq.ReadWriteTimeout = 180000;
                    using (System.Net.HttpWebResponse rs = (System.Net.HttpWebResponse)rq.GetResponse())
                    using (StreamReader sr = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) reply = sr.ReadToEnd();
                }
                catch (System.Net.WebException wx)
                {
                    if (wx.Response == null) throw;
                    using (StreamReader sr = new StreamReader(wx.Response.GetResponseStream(), Encoding.UTF8)) reply = sr.ReadToEnd();
                }
                System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(reply, "\"image\"\\s*:\\s*\"([^\"]+)\"");
                if (!m.Success)
                {
                    System.Text.RegularExpressions.Match e = System.Text.RegularExpressions.Regex.Match(reply, "\"error\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    problem = e.Success ? JsonUnquote(e.Groups[1].Value) : "The scanner did not send a picture.";
                    return null;
                }
                byte[] data = Convert.FromBase64String(m.Groups[1].Value.Replace("\\/", "/"));
                string dir = ShowAmitFolder();
                Directory.CreateDirectory(dir);
                string stem = "Scan " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss");
                string file = Path.Combine(dir, stem + ".jpg");
                for (int k = 2; File.Exists(file); k++) file = Path.Combine(dir, stem + " (" + k + ").jpg");
                File.WriteAllBytes(file, data);
                return file;
            }
            catch (Exception ex) { problem = ex.Message; return null; }
        }

        void DoScanPage()
        {
            if (capturing) { status.Text = "Something is already on its way. One moment."; return; }
            if (scanBusy)
            {
                status.Text = "The scanner is busy with another Show Amit window. When it finishes, put your page in and press Scanner.";
                MessageBox.Show(this, status.Text, "Scanner", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            scanBusy = true;
            status.Text = "Scanning... this can take a little while.";
            Log("Show Amit: Scanner button on #" + Seq);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string problem = ""; string file = null;
                try { file = ScanToFile(out problem); }
                finally { scanBusy = false; }
                Log("Show Amit: scan " + (file == null ? "failed (" + problem + ")" : "saved " + file));
                OnEditor(delegate
                {
                    try
                    {
                        if (file == null)
                        {
                            status.Text = "Scanner: " + problem;
                            MessageBox.Show(this, "Nothing was scanned.\n\n" + problem + "\n\nPress Scanner to try again.", "Scanner", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        if (BlankStart) { OpenAnyFile(file, Origin, AutoStep == "scan"); discardOnClose = true; Close(); return; }
                        PlaceFilePicture(file, "Scan");
                        status.Text = "Added the scanned page. It is also saved in your Show Amit folder.";
                    }
                    catch (Exception ex) { status.Text = "Could not add the scanned page: " + ex.Message; }
                });
            });
        }

        // ---- images as layers ----
        void AddImageFromFile()
        {
            try
            {
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Title = "Add a picture as a new layer (your saved Show Amit pictures are in this folder)";
                    d.Filter = "Pictures (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files (*.*)|*.*";
                    try { string sd = ShowAmitFolder(); if (Directory.Exists(sd)) d.InitialDirectory = sd; } catch { }
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    using (FileStream fs = new FileStream(d.FileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (Image src = Image.FromStream(fs)) { BeginPlaceImage(new Bitmap(src)); }
                }
            }
            catch (Exception ex) { status.Text = "Could not add that image: " + ex.Message; }
        }

        void PasteImageLayer()
        {
            try
            {
                if (!Clipboard.ContainsImage()) { status.Text = "There is no image on the clipboard."; return; }
                using (Image ci = Clipboard.GetImage()) { BeginPlaceImage(new Bitmap(ci)); }
            }
            catch (Exception ex) { status.Text = "Could not paste the image: " + ex.Message; }
        }

        void BeginPlaceImage(Bitmap b)
        {
            if (processingTick == null) HideProcessing();     // a new picture is on its way: the "all complete" note goes
            if (pendingImage != null) pendingImage.Dispose();
            pendingImage = b;
            SetTool("image");
        }

        void PlacePendingImage(Point at)
        {
            Bitmap b = pendingImage;
            if (b == null) { SetTool("move"); return; }
            pendingImage = null;
            ShotLayer L = NewLayer("image");
            if (pendingLayerName != null) { L.Name = pendingLayerName; pendingLayerName = null; RefreshLayerList(); }
            LayerItem it = new LayerItem();
            it.Kind = "image"; it.Img = b; it.A = canvas.ToImage(at);
            float maxW = img.Width * 0.6f;
            it.Scale = b.Width > maxW ? maxW / b.Width : 1f;     // a big image is shrunk so it does not cover the whole picture
            AddItem(it);
            SetTool("move");
            SetSelection(it, L);     // selected at once, so the size box shows and the image can be dragged
            status.Text = "Placed on layer \"" + L.Name + "\". Drag it to move it, use the size % box to resize it, and switch it on or off in Layers.";
            Log("Show Amit: image placed on layer \"" + L.Name + "\" at " + (int)it.A.X + "," + (int)it.A.Y + ", scale " + Math.Round(it.Scale * 100) + "%");
        }

        // ---- tests only ----
        public void TestAddText(string t, float x, float y) { DrawText(t, x, y); }
        public void TestAddShape(string kind, float x1, float y1, float x2, float y2)
        {
            EnsureActive("draw");
            LayerItem it = new LayerItem();
            it.Kind = kind; it.Col = penColor; it.W = PenWidth(); it.A = new PointF(x1, y1); it.B = new PointF(x2, y2); it.Pts.Add(it.A); it.Pts.Add(it.B);
            AddItem(it);
        }
        public void TestSetVisible(int fromBottom, bool on)
        {
            ShotLayer L = layers[fromBottom]; L.Visible = on; Touch(L); RefreshLayerList(); canvas.Invalidate();
        }
        public void TestRename(int fromBottom, string name) { layers[fromBottom].Name = name; Touch(layers[fromBottom]); RefreshLayerList(); }
        public void TestToggleLayers() { ToggleLayers(); }
        public void TestUndo() { UndoLast(); }
        public string TestSelectAt(float x, float y) { SelectAtImage(new PointF(x, y)); return selItem == null ? "nothing" : selItem.Kind + " on \"" + selLayer.Name + "\""; }
        public void TestDeleteSelected() { DeleteSelected(); }
        public void TestEditSelectedText(string t) { if (selItem != null) StartEditText(selItem); if (editor != null) { editor.Text = t; CommitEditor(); } }
        public string TestSelectedText() { return selItem == null ? "(none)" : (selItem.Text ?? "(not text)"); }
        public string TestMarkCounts() { StringBuilder sb = new StringBuilder(); foreach (ShotLayer L in layers) sb.Append(L.Name + "=" + L.Items.Count + " "); return sb.ToString().Trim(); }
        public void TestClearSelection() { ClearSelection(); }
        public string TestClickWith(string tool, float ix, float iy) { SetTool(tool); PicClick(canvas.ToScreen(new PointF(ix, iy))); string r = editor != null ? "a new text box opened" : (selItem != null ? "selected the " + selItem.Kind + " mark" : "nothing happened"); DiscardEditor(); return r; }
        public void TestRenderView(string path) { Bitmap v = canvas.RenderView(); if (v != null) { v.Save(path, ImageFormat.Png); v.Dispose(); } }
        public void TestDeleteTop() { active = layers[layers.Count - 1]; DeleteActiveLayer(); }
        public string TestLayerInfo()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < layers.Count; i++)
            {
                ShotLayer L = layers[i];
                sb.Append("  [" + i + "] \"" + L.Name + "\" " + L.Type + ", " + (L.Visible ? "shown" : "hidden") + ", " + L.Items.Count + " mark(s), by " + L.Author + ", last changed by " + L.LastBy + "\n");
            }
            return sb.ToString();
        }
        public void TestComposite(string path) { using (Bitmap c = RenderComposite()) c.Save(path, ImageFormat.Png); }

        // ================================================================================================
        //  Saving the layers with the shot (v1.18). Next to "<name>.png" (the picture as it looks with the layers that are
        //  switched on) goes "<name>.amitshot": the ORIGINAL picture plus every layer (name, kind, on/off, who made it and when,
        //  who last changed it, and every mark), so the shot can be opened again with all its layers still editable.
        //  Plain System.IO only (no extra assemblies). Later the same data goes to the shared database.
        // ================================================================================================
        static byte[] PngBytes(Bitmap b)
        {
            using (MemoryStream ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); return ms.ToArray(); }
        }

        static Bitmap BitmapFromBytes(byte[] bytes)
        {
            using (MemoryStream ms = new MemoryStream(bytes))
            using (Image t = Image.FromStream(ms)) { return new Bitmap(t); }
        }

        public static void WriteShotFile(string path, Bitmap baseImg, List<ShotLayer> layers, string creator, DateTime createdAt)
        {
            string tmp = path + ".tmp";
            using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            using (BinaryWriter w = new BinaryWriter(fs, Encoding.UTF8))
            {
                w.Write(Encoding.ASCII.GetBytes("AMITSHT1"));
                w.Write(2);                                           // format version
                w.Write(creator ?? ""); w.Write(createdAt.Ticks);
                byte[] bb = PngBytes(baseImg); w.Write(bb.Length); w.Write(bb);
                w.Write(layers.Count);
                foreach (ShotLayer L in layers)
                {
                    w.Write(L.Name ?? ""); w.Write(L.Type ?? ""); w.Write(L.Visible);
                    w.Write(L.Author ?? ""); w.Write(L.LastBy ?? ""); w.Write(L.Created.Ticks); w.Write(L.LastAt.Ticks);
                    w.Write(L.Items.Count);
                    foreach (LayerItem it in L.Items)
                    {
                        w.Write(it.Kind ?? ""); w.Write(it.A.X); w.Write(it.A.Y); w.Write(it.B.X); w.Write(it.B.Y);
                        w.Write(it.Col.ToArgb()); w.Write(it.W); w.Write(it.Text ?? ""); w.Write(it.Size); w.Write(it.Scale);
                        w.Write(it.FontName ?? "Segoe UI"); w.Write(it.Bold); w.Write(it.Italic); w.Write(it.Underline);
                        w.Write(it.Pts.Count);
                        foreach (PointF p in it.Pts) { w.Write(p.X); w.Write(p.Y); }
                        if (it.Img != null) { w.Write(true); byte[] ib = PngBytes(it.Img); w.Write(ib.Length); w.Write(ib); }
                        else w.Write(false);
                    }
                }
            }
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static bool ReadShotFile(string path, out Bitmap baseImg, out List<ShotLayer> layers, out string creator, out DateTime createdAt)
        {
            baseImg = null; layers = new List<ShotLayer>(); creator = ""; createdAt = DateTime.Now;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (BinaryReader r = new BinaryReader(fs, Encoding.UTF8))
            {
                string magic = Encoding.ASCII.GetString(r.ReadBytes(8));
                if (magic != "AMITSHT1") return false;
                int ver = r.ReadInt32();
                if (ver != 1 && ver != 2) return false;
                creator = r.ReadString(); createdAt = new DateTime(r.ReadInt64());
                int bl = r.ReadInt32(); baseImg = BitmapFromBytes(r.ReadBytes(bl));
                int nl = r.ReadInt32();
                for (int i = 0; i < nl; i++)
                {
                    ShotLayer L = new ShotLayer();
                    L.Name = r.ReadString(); L.Type = r.ReadString(); L.Visible = r.ReadBoolean();
                    L.Author = r.ReadString(); L.LastBy = r.ReadString(); L.Created = new DateTime(r.ReadInt64()); L.LastAt = new DateTime(r.ReadInt64());
                    int ni = r.ReadInt32();
                    for (int j = 0; j < ni; j++)
                    {
                        LayerItem it = new LayerItem();
                        it.Kind = r.ReadString(); it.A = new PointF(r.ReadSingle(), r.ReadSingle()); it.B = new PointF(r.ReadSingle(), r.ReadSingle());
                        it.Col = Color.FromArgb(r.ReadInt32()); it.W = r.ReadSingle(); it.Text = r.ReadString(); it.Size = r.ReadSingle(); it.Scale = r.ReadSingle();
                        if (ver >= 2) { it.FontName = r.ReadString(); it.Bold = r.ReadBoolean(); it.Italic = r.ReadBoolean(); it.Underline = r.ReadBoolean(); }
                        int np = r.ReadInt32();
                        for (int k = 0; k < np; k++) it.Pts.Add(new PointF(r.ReadSingle(), r.ReadSingle()));
                        if (r.ReadBoolean()) { int ib = r.ReadInt32(); it.Img = BitmapFromBytes(r.ReadBytes(ib)); }
                        L.Items.Add(it);
                    }
                    layers.Add(L);
                }
            }
            return true;
        }

        // the "Open..." button: a shot saved with its layers opens in a new window
        // Print (2026-11-17): starts the Amit print preview that already exists in the Helper bar program (the bar's "Print from the screen" button: this window,
        // select an area or the whole screen, then Windows' own print preview). The editor does not change it; nothing prints until Print is pressed in the preview.
        void DoPrint()
        {
            try
            {
                CommitEditor();
                string exe = Path.Combine(barDir ?? "", "AmitBar.exe");
                if (!File.Exists(exe)) { status.Text = "The print preview is part of the Amit Helper bar program, which is not on this computer yet."; return; }
                ProcessStartInfo psi = new ProcessStartInfo(exe, "--print");
                psi.UseShellExecute = false;
                Process.Start(psi);
                status.Text = "The Amit print preview is opening: choose this window, an area or the whole screen. Nothing prints until you press Print in it.";
                Log("Show Amit: print preview started from #" + Seq);
            }
            catch (Exception ex) { status.Text = "Could not open the print preview: " + ex.Message; Log("Show Amit: print failed (" + ex.Message + ")"); }
        }

        // a picture opened from a file takes the file's name; if it already sits in the Show Amit folder it is that file (no second copy is made on close)
        public void SetTitleFromFile(string path)
        {
            title.Text = Path.GetFileNameWithoutExtension(path);
            try
            {
                string dir = Path.GetDirectoryName(path) ?? "";
                if (string.Equals(dir.TrimEnd('\\'), ShowAmitFolder().TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) { lastPath = path; lastBase = BaseName(); dirty = false; }
            }
            catch { }
        }

        // pictures dragged from File Explorer onto the editor: each one is added as a new item on this picture; a .amitshot opens in its own window
        void DropFiles(string[] files)
        {
            if (files == null) return;
            int n = 0;
            foreach (string f in files)
            {
                try
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext == ".amitshot") { OpenLayeredShot(f, Origin); continue; }
                    if (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".bmp" && ext != ".gif") { status.Text = "Show Amit takes pictures and .amitshot shots; it cannot use \"" + Path.GetFileName(f) + "\"."; continue; }
                    Bitmap b;
                    using (FileStream fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (Image src = Image.FromStream(fs)) { b = new Bitmap(src); }
                    pendingLayerName = Path.GetFileNameWithoutExtension(f);
                    pendingImage = b;
                    PlacePendingImage(new Point(canvas.Width / 8 + 30 * n, canvas.Height / 8 + 30 * n));
                    n++;
                }
                catch (Exception ex) { status.Text = "Could not add that picture: " + ex.Message; }
            }
            if (n > 0) status.Text = "Added " + n + " picture(s) from File Explorer as new items on this picture. Drag one to move it, use its handles to resize.";
        }

        void DoOpenShot()
        {
            try
            {
                string dir = ShowAmitFolder();
                Directory.CreateDirectory(dir);
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Title = "Open a saved shot or a picture";
                    d.Filter = "Shots and pictures (*.amitshot;*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.amitshot;*.png;*.jpg;*.jpeg;*.bmp;*.gif|Show Amit shots with layers (*.amitshot)|*.amitshot|All files (*.*)|*.*";
                    d.InitialDirectory = dir;
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    OpenAnyFile(d.FileName, Origin);
                    if (BlankStart) { discardOnClose = true; Close(); }     // 2.11: the chosen picture opens in its own editor; the empty start page goes away
                }
            }
            catch (Exception ex) { status.Text = "Could not open that shot: " + ex.Message; }
        }

        // ================================================================================================
        //  The format bar (v1.21): whatever mark is selected can be restyled, like a word processor.
        //  Words: font, size, bold, italic, underline, color. Drawings: color and line width. Images: size.
        //  Always on screen under the top bar (greyed until something is selected) so the picture never jumps.
        // ================================================================================================
        static FontStyle StyleOf(LayerItem it)
        {
            FontStyle s = FontStyle.Regular;
            if (it.Bold) s |= FontStyle.Bold;
            if (it.Italic) s |= FontStyle.Italic;
            if (it.Underline) s |= FontStyle.Underline;
            return s;
        }

        // the mark's font at its own size times a scale (1 = the picture's pixels, the zoom = what is shown on screen)
        static Font MakeTextFont(LayerItem it, float scale)
        {
            float sz = Math.Max(1f, it.Size * scale);
            try { return new Font(string.IsNullOrEmpty(it.FontName) ? "Segoe UI" : it.FontName, sz, StyleOf(it)); }
            catch { return new Font("Segoe UI", sz, StyleOf(it)); }
        }

        Panel fbar;
        Label fLbl, fWidthLbl, fPctLbl;
        ComboBox fFont;
        NumericUpDown fSize, fWidth, fPct;
        Button fBold, fItalic, fUnder, fColor;
        bool suppressFmt;

        NumericUpDown MakeNum(int x, int w, decimal min, decimal max, decimal val)
        {
            NumericUpDown n = new NumericUpDown();
            n.Location = new Point(x, 9); n.Width = w; n.Minimum = min; n.Maximum = max; n.Value = val;
            n.Font = new Font("Segoe UI", 10f);
            return n;
        }

        Button MakeFmtButton(string text, int x, int w)
        {
            Button b = MakeButton(text, x, w, false);
            b.Location = new Point(x, 6); b.Height = 28;
            return b;
        }

        void BuildFormatBar()
        {
            fbar = new Panel(); fbar.Dock = DockStyle.Top; fbar.Height = 40; fbar.BackColor = Color.FromArgb(28, 30, 38); fbar.Visible = false;
            fLbl = new Label(); fLbl.Location = new Point(12, 11); fLbl.AutoSize = true; fLbl.ForeColor = Gold; fLbl.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            fLbl.Text = "Click a mark to change how it looks";

            fFont = new ComboBox(); fFont.DropDownStyle = ComboBoxStyle.DropDownList; fFont.Location = new Point(110, 8); fFont.Width = 200; fFont.Font = new Font("Segoe UI", 10f);
            fFont.MaxDropDownItems = 18;
            List<string> names = new List<string>();
            foreach (FontFamily ff in FontFamily.Families) names.Add(ff.Name);
            names.Sort();
            foreach (string n in names) fFont.Items.Add(n);
            fSize = MakeNum(318, 62, 6, 400, 18);
            fBold = MakeFmtButton("B", 388, 34); fBold.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            fItalic = MakeFmtButton("I", 426, 34); fItalic.Font = new Font("Segoe UI", 10f, FontStyle.Italic);
            fUnder = MakeFmtButton("U", 464, 34); fUnder.Font = new Font("Segoe UI", 10f, FontStyle.Underline);
            fColor = MakeFmtButton("Color", 506, 80);
            fWidthLbl = new Label(); fWidthLbl.Text = "Line width"; fWidthLbl.Location = new Point(110, 11); fWidthLbl.AutoSize = true; fWidthLbl.ForeColor = Color.White; fWidthLbl.Font = new Font("Segoe UI", 9.5f);
            fWidth = MakeNum(190, 62, 1, 80, 4);
            fPctLbl = new Label(); fPctLbl.Text = "Size %"; fPctLbl.Location = new Point(110, 11); fPctLbl.AutoSize = true; fPctLbl.ForeColor = Color.White; fPctLbl.Font = new Font("Segoe UI", 9.5f);
            fPct = MakeNum(170, 70, 5, 1600, 100);

            fbar.Controls.Add(fLbl); fbar.Controls.Add(fFont); fbar.Controls.Add(fSize); fbar.Controls.Add(fBold); fbar.Controls.Add(fItalic);
            fbar.Controls.Add(fUnder); fbar.Controls.Add(fColor); fbar.Controls.Add(fWidthLbl); fbar.Controls.Add(fWidth); fbar.Controls.Add(fPctLbl); fbar.Controls.Add(fPct);

            ShotTip ft = new ShotTip();
            ft.SetToolTip(fFont, "Font of the selected words"); ft.SetToolTip(fSize, "Size of the selected words");
            ft.SetToolTip(fBold, "Bold"); ft.SetToolTip(fItalic, "Italic"); ft.SetToolTip(fUnder, "Underline");
            ft.SetToolTip(fColor, "Color of the selected mark"); ft.SetToolTip(fWidth, "Thickness of the selected line or shape");

            fFont.SelectedIndexChanged += delegate { if (!FmtReady(LayerKind.Text)) return; selItem.FontName = (string)fFont.SelectedItem; defFont = selItem.FontName; FormatChanged(); };
            fSize.ValueChanged += delegate { if (!FmtReady(LayerKind.Text)) return; selItem.Size = (float)fSize.Value; defSize = selItem.Size; FormatChanged(); };
            fBold.Click += delegate { if (!FmtReady(LayerKind.Text)) return; selItem.Bold = !selItem.Bold; defBold = selItem.Bold; FormatChanged(); SyncFormat(); };
            fItalic.Click += delegate { if (!FmtReady(LayerKind.Text)) return; selItem.Italic = !selItem.Italic; defItalic = selItem.Italic; FormatChanged(); SyncFormat(); };
            fUnder.Click += delegate { if (!FmtReady(LayerKind.Text)) return; selItem.Underline = !selItem.Underline; defUnderline = selItem.Underline; FormatChanged(); SyncFormat(); };
            fColor.Click += delegate
            {
                if (selItem == null || suppressFmt || selItem.Kind == "image") return;
                using (ColorDialog cd = new ColorDialog())
                {
                    cd.Color = selItem.Col; cd.FullOpen = true;
                    if (cd.ShowDialog(this) == DialogResult.OK) { ApplyColor(cd.Color); }
                }
            };
            fWidth.ValueChanged += delegate { if (!FmtReady(LayerKind.Shape)) return; selItem.W = (float)fWidth.Value; FormatChanged(); };
            fPct.ValueChanged += delegate { if (!FmtReady(LayerKind.Image)) return; { RectangleF bb = ItemBounds(selItem); SetContentScale(selItem, (float)fPct.Value / 100f, new PointF(bb.X + bb.Width / 2f, bb.Y + bb.Height / 2f)); } FormatChanged(); };
            SyncFormat();
        }

        enum LayerKind { Text, Shape, Image }

        bool FmtReady(LayerKind k)
        {
            if (suppressFmt || selItem == null) return false;
            if (k == LayerKind.Text) return selItem.Kind == "text";
            if (k == LayerKind.Image) return selItem.Kind == "image";
            return selItem.Kind != "text" && selItem.Kind != "image";
        }

        void ApplyColor(Color c)
        {
            if (selItem == null) return;
            selItem.Col = c;
            penColor = c;                              // the next new marks use it too
            if (bColor != null) { bColor.BackColor = c; bColor.ForeColor = (c.GetBrightness() > 0.6f) ? Dark : Color.White; }
            FormatChanged(); SyncFormat();
        }

        // after any change in the bar: the picture, the layer's "last changed by", the thumbnails
        void FormatChanged()
        {
            if (selItem == null || selLayer == null) return;
            Touch(selLayer);
            if (editor != null && editingItem == selItem)
            {
                editor.Font = MakeTextFont(selItem, canvas.Zoom);      // the words being edited change look while typing
                editor.ForeColor = selItem.Col;
            }
            canvas.Invalidate(); ShowLayerInfo();
            UpdateThumb(); RaiseEditorsChanged();
        }

        // the bar shows the controls that fit the selected mark and their values; greyed text when nothing is selected
        void SyncFormat()
        {
            if (fbar == null) return;
            suppressFmt = true;
            try
            {
                LayerItem it = selItemField;
                bool text = it != null && it.Kind == "text", image = it != null && it.Kind == "image", shape = it != null && !text && !image;
                fbar.Visible = it != null;      // the bar is there only while something is selected
                fLbl.Visible = false;
                fFont.Visible = fSize.Visible = fBold.Visible = fItalic.Visible = fUnder.Visible = text;
                fWidthLbl.Visible = fWidth.Visible = shape;
                fPctLbl.Visible = fPct.Visible = image;
                fColor.Visible = it != null && !image;
                if (text)
                {
                    int idx = fFont.Items.IndexOf(it.FontName);
                    fFont.SelectedIndex = idx >= 0 ? idx : fFont.Items.IndexOf("Segoe UI");
                    fSize.Value = (decimal)Math.Max(6f, Math.Min(400f, it.Size));
                    SetToggle(fBold, it.Bold); SetToggle(fItalic, it.Italic); SetToggle(fUnder, it.Underline);
                }
                if (shape) fWidth.Value = (decimal)Math.Max(1f, Math.Min(80f, it.W));
                if (image) fPct.Value = (decimal)Math.Max(5f, Math.Min(1600f, it.Scale * 100f));
                if (it != null && !image) { fColor.BackColor = it.Col; fColor.ForeColor = (it.Col.GetBrightness() > 0.6f) ? Dark : Color.White; }
            }
            finally { suppressFmt = false; }
            PlaceFormatBar();
        }

        static void SetToggle(Button b, bool on)
        {
            b.BackColor = on ? Gold : Color.FromArgb(40, 43, 52);
            b.ForeColor = on ? Dark : Color.White;
        }

        // the bar goes along the top of the picture, or along the bottom when the selected mark is up there (so it never covers it)
        void PlaceFormatBar()
        {
            if (fbar == null) return;
            DockStyle want = DockStyle.Top;
            if (selItemField != null && canvas != null)
            {
                RectangleF b = ItemBounds(selItemField);
                Point tl = canvas.ToScreen(new PointF(b.Left, b.Top));
                if (tl.Y < fbar.Height + 12) want = DockStyle.Bottom;
            }
            if (fbar.Dock != want) fbar.Dock = want;
        }

        // tests only: a real mouse gesture on the picture (down, move, up) with the given tool, through the canvas's own handlers
        public string TestMouse(string tool, int x1, int y1, int x2, int y2)
        {
            SetTool(tool);
            string before = TestMarkCounts();
            Type t = typeof(ZoomCanvas);
            System.Reflection.BindingFlags fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            t.GetMethod("OnMouseDown", fl).Invoke(canvas, new object[] { new MouseEventArgs(MouseButtons.Left, 1, x1, y1, 0) });
            if (x2 != x1 || y2 != y1)
            {
                int steps = 6;
                for (int i = 1; i <= steps; i++)
                    t.GetMethod("OnMouseMove", fl).Invoke(canvas, new object[] { new MouseEventArgs(MouseButtons.Left, 0, x1 + (x2 - x1) * i / steps, y1 + (y2 - y1) * i / steps, 0) });
            }
            t.GetMethod("OnMouseUp", fl).Invoke(canvas, new object[] { new MouseEventArgs(MouseButtons.Left, 1, x2, y2, 0) });
            return "marks " + before + " -> " + TestMarkCounts() + "; selected: " + (selItem == null ? "nothing" : selItem.Kind) + "; format bar " + (fbar.Visible ? "shown (" + fbar.Dock + ")" : "hidden");
        }
        public bool TestBarVisible { get { return fbar.Visible; } }
        public void TestSetTool(string t) { SetTool(t); }

        // tests only: change the look through the bar's own controls, so its real event handlers run
        public void TestFormat(string font, float size, bool bold, bool italic, bool underline, int argb)
        {
            if (selItem == null || selItem.Kind != "text") return;
            int idx = fFont.Items.IndexOf(font); if (idx >= 0) fFont.SelectedIndex = idx;
            fSize.Value = (decimal)size;
            if (selItem.Bold != bold) fBold.PerformClick();
            if (selItem.Italic != italic) fItalic.PerformClick();
            if (selItem.Underline != underline) fUnder.PerformClick();
            ApplyColor(Color.FromArgb(argb));
        }
        public string TestSelectedLook()
        {
            if (selItem == null) return "(nothing selected)";
            return selItem.Kind + ": font=" + selItem.FontName + " size=" + selItem.Size + " bold=" + selItem.Bold + " italic=" + selItem.Italic + " underline=" + selItem.Underline + " color=" + selItem.Col.R + "," + selItem.Col.G + "," + selItem.Col.B + " width=" + selItem.W + " scale=" + selItem.Scale;
        }
        public string TestBarShows()
        {
            return "font=" + fFont.Visible + " size=" + fSize.Visible + " B/I/U=" + fBold.Visible + " color=" + fColor.Visible + " width=" + fWidth.Visible + " size%=" + fPct.Visible + " hint=" + fLbl.Visible;
        }

        bool NeedsSave()
        {
            if (keepOriginal && !dirty && lastBase == BaseName()) return false;   // a phone photo already saved as it came: closing it unchanged makes no second copy
            // 3.19: an untitled shot's name carries the time, so an unchanged, already saved one must not be saved a second time
            if (!dirty && lastPath != null && File.Exists(lastPath) && title.Text.Trim().Length == 0) return false;
            return lastPath == null || dirty || lastBase != BaseName() || !File.Exists(lastPath);
        }

        // ---- the pictures panel: everything saved in the Show Amit folder, newest first, click one to open it here ----
        void BuildSidePanel()
        {
            side = new Panel(); side.Dock = DockStyle.Right; side.Width = 232; side.BackColor = Dark; side.Visible = false;
            Label sh = new Label(); sh.Text = "Live Shots"; sh.Dock = DockStyle.Top; sh.Height = 30; sh.ForeColor = Gold;
            sh.Font = new Font("Segoe UI", 10f, FontStyle.Bold); sh.TextAlign = ContentAlignment.MiddleLeft; sh.Padding = new Padding(10, 0, 0, 0);
            thumbs = new ImageList(); thumbs.ImageSize = new Size(160, 100); thumbs.ColorDepth = ColorDepth.Depth32Bit;
            list = new ListView(); list.Dock = DockStyle.Fill; list.View = View.LargeIcon; list.LargeImageList = thumbs;
            list.BackColor = Color.FromArgb(24, 26, 32); list.ForeColor = Color.White; list.BorderStyle = BorderStyle.None;
            list.MultiSelect = false; list.HideSelection = false; list.Font = new Font("Segoe UI", 8.5f);
            gOpen = new ListViewGroup("Open now: click one to go to it"); gSaved = new ListViewGroup("Saved in the Show Amit folder (click to open)");
            list.Groups.Add(gOpen); list.Groups.Add(gSaved);
            Label sh2 = new Label(); sh2.Text = "Only the windows open right now are here. Saved shots: Open folder."; sh2.Dock = DockStyle.Bottom; sh2.Height = 46; sh2.ForeColor = Color.FromArgb(170, 170, 180);
            sh2.Font = new Font("Segoe UI", 8.5f); sh2.Padding = new Padding(10, 4, 8, 0);
            side.Controls.Add(list); side.Controls.Add(sh2); side.Controls.Add(sh);
            list.SelectedIndexChanged += delegate
            {
                if (suppressPick || list.SelectedItems.Count == 0) return;
                object tag = list.SelectedItems[0].Tag;
                ShowAmitForm other = tag as ShowAmitForm;
                if (other != null)
                {
                    // a window that is open right now: bring it to the front (the click is not left selected)
                    if (other != this) other.BringFront();
                    suppressPick = true; list.SelectedItems.Clear(); suppressPick = false;
                    CloseSideSoon();
                    return;
                }
                OpenPicture((string)tag);
                CloseSideSoon();
            };
            bPics.Click += delegate { ToggleSide(); };
            ShotTip pt = new ShotTip();
            pt.SetToolTip(bPics, "Live Shots: the Show Amit windows open right now; click one to go to it (the panel then closes)");
        }

        // once a shot is chosen the panel folds away again until the button is pressed (done after the click has finished)
        void CloseSideSoon()
        {
            try { BeginInvoke(new Action(delegate { if (sideOpen) ToggleSide(); })); } catch { }
        }

        void ToggleSide()
        {
            sideOpen = !sideOpen;
            side.Visible = sideOpen;
            bPics.BackColor = sideOpen ? Gold : Color.FromArgb(40, 43, 52);
            bPics.ForeColor = sideOpen ? Dark : Color.White;
            // the window grows by the width of the panel (when there is room) so the picture keeps its size
            if (sideOpen)
            {
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                if (WindowState == FormWindowState.Normal && Right + 232 <= wa.Right) { Width += 232; widened = true; }
                RefreshList();
            }
            else if (widened) { Width -= 232; widened = false; }
        }

        void RefreshListSoon()
        {
            if (!sideOpen) return;
            try { BeginInvoke(new Action(RefreshList)); } catch { }
        }

        static Bitmap ThumbFrom(Image src)
        {
            try
            {
                Bitmap t = new Bitmap(160, 100);
                using (Graphics g = Graphics.FromImage(t))
                {
                    g.Clear(Color.FromArgb(34, 36, 44));
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    float s = Math.Min(160f / src.Width, 100f / src.Height);
                    int w = Math.Max(1, (int)(src.Width * s)), h = Math.Max(1, (int)(src.Height * s));
                    g.DrawImage(src, (160 - w) / 2, (100 - h) / 2, w, h);
                }
                return t;
            }
            catch { return null; }
        }

        static Bitmap MakeThumb(string path)
        {
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image src = Image.FromStream(fs, false, false)) { return ThumbFrom(src); }
            }
            catch { return null; }
        }

        // fills the panel: the newest 60 pictures, thumbnails made in the background so the window never waits
        public void RefreshList()
        {
            if (!sideOpen) return;
            int gen = ++loadGen;
            string dir = ShowAmitFolder();
            list.BeginUpdate(); list.Items.Clear(); thumbs.Images.Clear();
            // the windows open right now come first (this one marked), including captures that are not saved yet
            List<ShowAmitForm> eds;
            lock (editorsLock) { eds = new List<ShowAmitForm>(openEditors); }
            foreach (ShowAmitForm ed in eds)
            {
                Bitmap tb = ed.ThumbClone();
                if (tb == null) continue;
                thumbs.Images.Add(tb); tb.Dispose();
                ListViewItem oi = new ListViewItem("#" + ed.Seq + " " + ed.displayName + (ed == this ? " (this window)" : ""), thumbs.Images.Count - 1);
                oi.Group = gOpen; oi.Tag = ed;
                list.Items.Add(oi);
            }
            list.EndUpdate();
            if (!liveShotsShowSaved) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (!Directory.Exists(dir)) return;
                    List<string> files = new List<string>();
                    files.AddRange(Directory.GetFiles(dir, "*.png"));
                    files.AddRange(Directory.GetFiles(dir, "*.jpg"));
                    files.Sort(delegate (string a, string b) { return File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a)); });
                    int n = 0;
                    foreach (string f in files)
                    {
                        if (n++ >= 60) break;
                        if (gen != loadGen) return;
                        Bitmap th = MakeThumb(f);
                        if (th == null) continue;
                        string fp = f;
                        try
                        {
                            BeginInvoke(new Action(delegate
                            {
                                if (gen != loadGen || IsDisposed) { th.Dispose(); return; }
                                thumbs.Images.Add(th); th.Dispose();
                                bool here = lastPath != null && string.Equals(fp, lastPath, StringComparison.OrdinalIgnoreCase);
                                ListViewItem it = new ListViewItem(Path.GetFileNameWithoutExtension(fp) + (here ? "  (open here)" : ""), thumbs.Images.Count - 1);
                                it.Tag = fp; it.Group = gSaved;
                                list.Items.Add(it);   // (not selected: selecting would scroll the list away from the "Open now" section)
                            }));
                        }
                        catch { th.Dispose(); return; }
                    }
                }
                catch (Exception ex) { Log("Show Amit: pictures panel (" + ex.Message + ")"); }
            });
        }

        // open another saved picture in this window; the picture being left is saved first (the same rule as closing) so nothing is lost
        public void OpenPicture(string path)
        {
            try
            {
                CommitEditor();
                if (lastPath != null && string.Equals(path, lastPath, StringComparison.OrdinalIgnoreCase)) return;
                if (NeedsSave()) { DoSave(); Log("Show Amit: saved before opening another picture"); }
                Bitmap n;
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image src = Image.FromStream(fs)) { n = new Bitmap(src); }
                Bitmap old = img;
                img = n; canvas.Img = n;
                foreach (ShotLayer ol in layers) foreach (LayerItem oi in ol.Items) if (oi.Img != null) oi.Img.Dispose();
                layers.Clear(); active = null; selItem = null; selLayer = null; delItem = null; delLayer = null; RefreshLayerList();   // a different picture: the layers belonged to the old one
                canvas.ResetView();
                if (old != null) old.Dispose();
                title.Text = Path.GetFileNameWithoutExtension(path);
                lastPath = path; lastBase = BaseName(); dirty = false;
                status.Text = "Opened: " + path;
                Log("Show Amit: opened " + path);
                UpdateThumb(); RaiseEditorsChanged();
            }
            catch (Exception ex) { status.Text = "Could not open that picture: " + ex.Message; Log("Show Amit: could not open a picture (" + ex.Message + ")"); }
        }

        public int PanelCount { get { return list.Items.Count; } }
        public int OpenNowCount { get { int n = 0; foreach (ListViewItem it in list.Items) if (it.Group == gOpen) n++; return n; } }
        public void TestToggleSide() { ToggleSide(); }
        public void BringFrontTest() { BringFront(); }

        // Save View: what is on screen right now (the zoomed part, as it looks) saved as its own picture next to the others, named
        // "<title> zoom". It does not replace the full picture and does not change what closing the window saves.
        public void DoSaveView()
        {
            CommitEditor();
            Bitmap bm = null;
            try
            {
                bm = canvas.RenderView();
                if (bm == null) { status.Text = "Nothing of the picture is showing to save."; return; }
                string dir = ShowAmitFolder();
                Directory.CreateDirectory(dir);
                string path = UniqueFilePath(dir, BaseName() + " zoom", ".png");
                bm.Save(path, ImageFormat.Png);
                lastViewPath = path;
                Log("Show Amit: saved view " + path);
                // the whole shot with its layers is saved too (picture + .amitshot), so the folder always matches what is on screen
                DoSave();
                // the clipboard gets the zoomed view (what is on screen), so Ctrl+V pastes exactly that
                bool onClip = CopyToClipboard(bm);
                status.Text = "Saved the view (" + bm.Width + " x " + bm.Height + "): " + path + "  |  whole shot with layers: " + lastPath + (onClip ? "  |  view is on the clipboard (Ctrl+V)" : "");
                RefreshListSoon();
            }
            catch (Exception ex) { status.Text = "Could not save the view: " + ex.Message; Log("Show Amit: could not save the view (" + ex.Message + ")"); }
            finally { if (bm != null) bm.Dispose(); }
        }

        void DoSaveAs()
        {
            CommitEditor();
            try
            {
                string dir = ShowAmitFolder();
                Directory.CreateDirectory(dir);
                using (SaveFileDialog d = new SaveFileDialog())
                {
                    d.Title = "Save the picture";
                    d.Filter = "PNG picture (*.png)|*.png|JPEG picture (*.jpg)|*.jpg";
                    d.DefaultExt = "png"; d.AddExtension = true; d.OverwritePrompt = true;
                    d.InitialDirectory = dir; d.FileName = BaseName();
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    SaveImage(d.FileName);
                    lastPath = d.FileName; lastBase = BaseName(); dirty = false;
                    status.Text = "Saved: " + d.FileName;
                    Log("Show Amit: saved " + d.FileName); RefreshListSoon();
                }
            }
            catch (Exception ex) { status.Text = "Could not save: " + ex.Message; Log("Show Amit: could not save as (" + ex.Message + ")"); }
        }

        // Open folder: Explorer, with the last saved picture selected; before anything is saved, the folder pictures go to
        void DoOpenFolder()
        {
            try
            {
                if (lastPath != null && File.Exists(lastPath)) Process.Start("explorer.exe", "/select,\"" + lastPath + "\"");
                else
                {
                    string dir = ShowAmitFolder();
                    Directory.CreateDirectory(dir);
                    Process.Start("explorer.exe", "\"" + dir + "\"");
                }
            }
            catch (Exception ex) { status.Text = "Could not open the folder: " + ex.Message; }
        }
    }

    static int PixDiff(string a, string b)
    {
        using (Bitmap x = new Bitmap(a))
        using (Bitmap y = new Bitmap(b))
        {
            if (x.Width != y.Width || x.Height != y.Height) return -1;
            int n = 0;
            for (int j = 0; j < x.Height; j += 1) for (int i = 0; i < x.Width; i += 1) if (x.GetPixel(i, j).ToArgb() != y.GetPixel(i, j).ToArgb()) n++;
            return n;
        }
    }

    // tests only: real mouse gestures through the canvas (drawing tools: a drag draws, a click selects), the bar showing and hiding
    public static string GestureTest(string srcPng, string outDir, string windowPng)
    { ShowAmitForm.SkipClipboard = true;
        showAmitFolderOverride = outDir;
        StringBuilder res = new StringBuilder();
        try
        {
            using (ShowAmitForm f = new ShowAmitForm(new Bitmap(srcPng)))
            {
                f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-32000, -32000); f.Show(); Application.DoEvents();
                res.Append("pen, drag                       : " + f.TestMouse("pen", 600, 400, 700, 460) + "\n");
                res.Append("pen, click on that stroke       : " + f.TestMouse("pen", 650, 430, 650, 430) + "\n");
                res.Append("pen, click on empty space       : " + f.TestMouse("pen", 900, 900, 900, 900) + "\n");
                res.Append("box, drag                       : " + f.TestMouse("box", 300, 200, 420, 300) + "\n");
                res.Append("box, click on its edge          : " + f.TestMouse("box", 300, 250, 300, 250) + "\n");
                res.Append("Move tool, click on the stroke  : " + f.TestMouse("move", 650, 430, 650, 430) + "\n");
                using (Bitmap pb = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(pb, new Rectangle(0, 0, f.Width, f.Height)); pb.Save(windowPng, ImageFormat.Png); }
                f.TestDeleteSelected();
                res.Append("after Delete                    : " + f.TestMarkCounts() + "; bar " + (f.TestBarVisible ? "shown" : "hidden") + "\n");
                res.Append("Move tool, click on empty space : " + f.TestMouse("move", 900, 900, 900, 900) + "\n");
            }
        }
        finally { showAmitFolderOverride = null; }
        return res.ToString();
    }

    // tests only: the format bar end to end (off-screen, clipboard untouched)
    public static string FormatTest(string srcPng, string outDir, string windowPng)
    { ShowAmitForm.SkipClipboard = true;
        showAmitFolderOverride = outDir;
        StringBuilder res = new StringBuilder();
        string before = Path.Combine(outDir, "f_before.png"), after = Path.Combine(outDir, "f_after.png"), back = Path.Combine(outDir, "f_back.png");
        try
        {
            using (ShowAmitForm f = new ShowAmitForm(new Bitmap(srcPng)))
            {
                f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-32000, -32000); f.Show(); Application.DoEvents();
                f.SetTitle("format test");
                f.TestAddText("Is there plumbing here?", 40, 60);
                f.TestAddShape("box", 300, 200, 520, 320);
                res.Append("nothing selected, the bar shows: " + f.TestBarShows() + "\n");
                f.TestSelectAt(60, 75);
                res.Append("words selected, the bar shows:   " + f.TestBarShows() + "\n");
                res.Append("look before: " + f.TestSelectedLook() + "\n");
                f.TestComposite(before);
                f.TestFormat("Times New Roman", 40f, false, true, true, Color.FromArgb(30, 90, 220).ToArgb());
                res.Append("look after:  " + f.TestSelectedLook() + "\n");
                f.TestComposite(after);
                res.Append("picture changed: " + PixDiff(before, after) + " pixels differ\n");
                f.TestSelectAt(300, 260);
                res.Append("box selected, the bar shows:     " + f.TestBarShows() + "\n");
                Application.DoEvents();
                f.TestSelectAt(60, 75);
                using (Bitmap pb = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(pb, new Rectangle(0, 0, f.Width, f.Height)); pb.Save(windowPng, ImageFormat.Png); }
                f.DoSave();
            }
            string shot = Directory.GetFiles(outDir, "*.amitshot")[0];
            Bitmap b; List<ShotLayer> ls; string cr; DateTime at;
            ShowAmitForm.ReadShotFile(shot, out b, out ls, out cr, out at);
            using (ShowAmitForm g2 = new ShowAmitForm(b, ls, cr, at, Path.ChangeExtension(shot, ".png")))
            {
                g2.StartPosition = FormStartPosition.Manual; g2.Location = new Point(-32000, -32000); g2.Show(); Application.DoEvents();
                g2.TestSelectAt(60, 75);
                res.Append("after save and reopen: " + g2.TestSelectedLook() + "\n");
                g2.TestComposite(back);
                res.Append("reopened picture vs saved picture: " + PixDiff(back, Path.ChangeExtension(shot, ".png")) + " pixels differ\n");
            }
        }
        finally { showAmitFolderOverride = null; }
        return res.ToString();
    }

    // tests only: selecting, editing, deleting and bringing back marks, off-screen, clipboard untouched
    public static string SelectTest(string srcPng, string outDir, string windowPng)
    { ShowAmitForm.SkipClipboard = true;
        showAmitFolderOverride = outDir;
        StringBuilder res = new StringBuilder();
        try
        {
            using (ShowAmitForm f = new ShowAmitForm(new Bitmap(srcPng)))
            {
                f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-32000, -32000); f.Show(); Application.DoEvents();
                f.TestAddText("Is there plumbing here?", 40, 60);
                f.TestAddShape("box", 300, 200, 520, 320);
                f.TestAddShape("arrow", 700, 400, 560, 330);
                f.TestAddShape("oval", 800, 100, 960, 180);
                res.Append("marks: " + f.TestMarkCounts() + "\n");
                res.Append("Text tool on, click on the existing words -> " + f.TestClickWith("text", 60, 75) + "\n");
                res.Append("Text tool on, click on the box edge        -> " + f.TestClickWith("text", 300, 260) + "\n");
                res.Append("Text tool on, click on empty space         -> " + f.TestClickWith("text", 1500, 700) + "\n");
                res.Append("Move tool, click on the existing words     -> " + f.TestClickWith("move", 60, 75) + "\n");
                res.Append("click on the text            -> " + f.TestSelectAt(60, 75) + "\n");
                res.Append("click on the box's edge      -> " + f.TestSelectAt(300, 260) + "\n");
                res.Append("click INSIDE the box (empty) -> " + f.TestSelectAt(410, 260) + "\n");
                res.Append("click on the arrow           -> " + f.TestSelectAt(630, 365) + "\n");
                res.Append("click on the oval's edge     -> " + f.TestSelectAt(800, 140) + "\n");
                res.Append("click on empty space        -> " + f.TestSelectAt(1500, 700) + "\n");
                f.TestSelectAt(60, 75);
                f.TestEditSelectedText("Is there a drain here?");
                res.Append("after editing the text: " + f.TestSelectedText() + "\n");
                f.TestSelectAt(300, 260);
                string withSel = Path.Combine(outDir, "v_selected.png"), noSel = Path.Combine(outDir, "v_unselected.png");
                f.TestRenderView(withSel); f.TestClearSelection(); f.TestRenderView(noSel);
                res.Append("saved view with a mark selected vs unselected: " + PixDiff(withSel, noSel) + " pixels differ (0 = the outline never reaches a saved picture)\n");
                f.TestSelectAt(300, 260);
                using (Bitmap pb = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(pb, new Rectangle(0, 0, f.Width, f.Height)); pb.Save(windowPng, ImageFormat.Png); }
                f.TestDeleteSelected();
                res.Append("after Delete on the box: " + f.TestMarkCounts() + "\n");
                f.TestUndo();
                res.Append("after Ctrl+Z (brings it back): " + f.TestMarkCounts() + "\n");
            }
        }
        finally { showAmitFolderOverride = null; }
        return res.ToString();
    }

    // tests only: layers end to end, off-screen, clipboard untouched (the windows are never closed)
    public static string LayersTest(string srcPng, string outDir, string windowPng)
    { ShowAmitForm.SkipClipboard = true;
        showAmitFolderOverride = outDir;
        StringBuilder res = new StringBuilder();
        string all = Path.Combine(outDir, "c_all.png"), noDraw = Path.Combine(outDir, "c_nodrawing.png"), none = Path.Combine(outDir, "c_none.png"), back = Path.Combine(outDir, "c_back.png");
        try
        {
            using (ShowAmitForm f = new ShowAmitForm(new Bitmap(srcPng)))
            {
                f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-32000, -32000); f.Show(); Application.DoEvents();
                f.SetTitle("plumbing test");
                f.TestAddText("Is there plumbing here?", 40, 60);
                f.TestAddShape("box", 30, 40, 420, 120);
                f.TestAddShape("arrow", 500, 250, 330, 125);
                f.TestAddShape("oval", 600, 300, 760, 380);
                f.TestRename(1, "Plumbing question");
                f.TestToggleLayers(); Application.DoEvents();
                res.Append("layers:\n" + f.TestLayerInfo());
                f.TestComposite(all);
                f.TestSetVisible(1, false); f.TestComposite(noDraw);
                f.TestSetVisible(0, false); f.TestComposite(none);
                res.Append("pixels that differ: all vs drawing hidden = " + PixDiff(all, noDraw) + ", all vs both hidden = " + PixDiff(all, none) + ", both hidden vs the original capture = " + PixDiff(none, srcPng) + "\n");
                f.TestSetVisible(0, true); f.TestSetVisible(1, true);
                f.TestUndo();
                res.Append("after one Undo:\n" + f.TestLayerInfo());
                f.TestAddShape("oval", 600, 300, 760, 380);
                Application.DoEvents();
                using (Bitmap pb = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(pb, new Rectangle(0, 0, f.Width, f.Height)); pb.Save(windowPng, ImageFormat.Png); }
                f.DoSave();
                res.Append("saved: " + f.StatusText + "\n");
            }
            string[] shots = Directory.GetFiles(outDir, "*.amitshot");
            res.Append("files in the folder: " + string.Join(", ", Array.ConvertAll(Directory.GetFiles(outDir, "plumbing*"), delegate (string s) { return Path.GetFileName(s); })) + "\n");
            Bitmap b; List<ShotLayer> ls; string cr; DateTime at;
            bool ok = ShowAmitForm.ReadShotFile(shots[0], out b, out ls, out cr, out at);
            res.Append("read back: ok=" + ok + ", made by " + cr + ", " + ls.Count + " layer(s)\n");
            foreach (ShotLayer L in ls) res.Append("  \"" + L.Name + "\" " + L.Type + " " + (L.Visible ? "shown" : "hidden") + ", " + L.Items.Count + " mark(s), by " + L.Author + ", last changed by " + L.LastBy + "\n");
            using (ShowAmitForm g2 = new ShowAmitForm(b, ls, cr, at, Path.ChangeExtension(shots[0], ".png")))
            {
                g2.StartPosition = FormStartPosition.Manual; g2.Location = new Point(-32000, -32000); g2.Show(); Application.DoEvents();
                g2.TestComposite(back);
                res.Append("reopened shot, its picture vs the saved picture: " + PixDiff(back, Path.ChangeExtension(shots[0], ".png")) + " pixels differ\n");
            }
        }
        finally { showAmitFolderOverride = null; }
        return res.ToString();
    }

    // tests only: opens the editor off-screen on one picture of a folder, opens the pictures panel, switches to another picture, and draws the window to a picture file; never closed (the clipboard is untouched)
    public static string SidePanelTest(string dir, string firstPng, string secondPng, string outPng)
    { ShowAmitForm.SkipClipboard = true;
        showAmitFolderOverride = dir;
        StringBuilder res = new StringBuilder();
        try
        {
            using (ShowAmitForm f = new ShowAmitForm(new Bitmap(firstPng)))
            {
                f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-32000, -32000);
                f.Show(); Application.DoEvents();
                f.SetTitle("first one");
                f.TestToggleSide();
                for (int i = 0; i < 40; i++) { Application.DoEvents(); Thread.Sleep(50); }
                res.Append("pictures in the panel: " + f.PanelCount + ", open windows listed: " + f.OpenNowCount + "\n");
                using (ShowAmitForm f2 = new ShowAmitForm(new Bitmap(secondPng)))
                {
                    f2.StartPosition = FormStartPosition.Manual; f2.Location = new Point(-32000, -32000); f2.Show(); f2.SetTitle("second window");
                    for (int i = 0; i < 30; i++) { Application.DoEvents(); Thread.Sleep(50); }
                    res.Append("after a second window opened, open windows listed in the first: " + f.OpenNowCount + "\n");
                    f.BringFrontTest();
                    for (int i = 0; i < 6; i++) { Application.DoEvents(); Thread.Sleep(50); }
                }
                for (int i = 0; i < 20; i++) { Application.DoEvents(); Thread.Sleep(50); }
                res.Append("after the second window closed, open windows listed in the first: " + f.OpenNowCount + "\n");
                f.OpenPicture(secondPng);
                res.Append("status after opening: " + f.StatusText + "\n");
                for (int i = 0; i < 40; i++) { Application.DoEvents(); Thread.Sleep(50); }
                res.Append("pictures in the panel after the switch (the first one was saved before leaving): " + f.PanelCount + "\n");
                using (Bitmap pb = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(pb, new Rectangle(0, 0, f.Width, f.Height)); pb.Save(outPng, ImageFormat.Png); }
            }
        }
        finally { showAmitFolderOverride = null; }
        return res.ToString();
    }

    // tests only: opens the editor off-screen on a real picture, zooms in, presses Save View into saveDir, and draws the window to a picture file; never closes it (the clipboard is untouched)
    public static string SaveViewTest(string srcPng, string saveDir, string outPng)
    { ShowAmitForm.SkipClipboard = true;
        showAmitFolderOverride = saveDir;
        try
        {
            using (ShowAmitForm f = new ShowAmitForm(new Bitmap(srcPng)))
            {
                f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-32000, -32000);
                f.Show(); Application.DoEvents();
                f.SetTitle("view test");
                f.TestView(new Point(300, 200), 5, -60, -20);
                f.DoSaveView();
                string s = f.StatusText;
                using (Bitmap pb = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(pb, new Rectangle(0, 0, f.Width, f.Height)); pb.Save(outPng, ImageFormat.Png); }
                return s;
            }
        }
        finally { showAmitFolderOverride = null; }
    }

    // tests only: draws a real picture file zoomed in the same way the editor does, to a picture file (no window shown, clipboard untouched)
    public static string ZoomPictureTest(string srcPng, string outPng, int wheelClicks, int atX, int atY, int w, int h)
    {
        using (Bitmap src = new Bitmap(srcPng))
        using (ZoomCanvas c = new ZoomCanvas(new Bitmap(src)))
        {
            c.Size = new Size(w, h);
            IntPtr hh = c.Handle;
            c.ZoomAt(new Point(atX, atY), wheelClicks * 120);
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            using (Bitmap o = new Bitmap(w, h)) { c.DrawToBitmap(o, new Rectangle(0, 0, w, h)); o.Save(outPng, ImageFormat.Png); }
            float zz = c.Zoom; return "zoom " + zz.ToString("0.00") + ", drawn in " + sw.ElapsedMilliseconds + " ms";
        }
    }

    // tests only: builds the editor on a made-up picture WITHOUT showing it, writes on it, saves it into saveDir, and draws the window to a picture file
    public static string ShowAmitSelfTest(string pngPath, string saveDir, string title)
    {
        showAmitFolderOverride = saveDir;
        StringBuilder res = new StringBuilder();
        Bitmap src = new Bitmap(520, 300, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(src))
        {
            using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, 0, 520, 300), Color.FromArgb(40, 90, 160), Color.FromArgb(230, 230, 210), 45f)) g.FillRectangle(lg, 0, 0, 520, 300);
            g.FillEllipse(Brushes.Orange, 60, 60, 120, 120);
        }
        using (ShowAmitForm f = new ShowAmitForm(src))
        {
            f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-32000, -32000);
            f.Show(); Application.DoEvents();   // far off the screen: only so the buttons exist when the window is drawn to a picture
            f.SetTitle(title);
            f.DrawText("This is a test: hey, I need a picture of a dog", 30, 220);
            f.DoSave();
            res.Append("status: " + f.StatusText + "\n");
            f.DoSave();
            res.Append("status again: " + f.StatusText + "\n");
            f.SetTitle(title + "x");
            f.DoSave();
            res.Append("new title: " + f.StatusText + "\n");
            using (Bitmap pb = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(pb, new Rectangle(0, 0, f.Width, f.Height)); pb.Save(pngPath, ImageFormat.Png); }
            f.TestView(new Point(200, 220), 3, -40, -30);       // three wheel clicks in around (200,220), then moved by (-40,-30)
            res.Append("zoom after 3 wheel clicks: " + f.ZoomNow.ToString("0.00") + "\n");
            using (Bitmap pz = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(pz, new Rectangle(0, 0, f.Width, f.Height)); pz.Save(pngPath.Replace(".png", ".zoom.png"), ImageFormat.Png); }
            f.TestView(new Point(200, 220), -3, 0, 0);
            res.Append("zoom after 3 wheel clicks back out: " + f.ZoomNow.ToString("0.00") + "\n");
            f.DrawText("added after the last save", 30, 150);   // changed since the last save, so closing must save again
            f.Close();                                          // closing = auto-save + clipboard
            res.Append("files in the folder after close: " + Directory.GetFiles(saveDir).Length + "\n");
        }
        res.Append("safe name of [" + title + "] = [" + SafeFileBase(title) + "]\n");
        res.Append("safe name of [a<b>c:d|e?.. ] = [" + SafeFileBase("a<b>c:d|e?.. ") + "]\n");
        res.Append("safe name of [CON] = [" + SafeFileBase("CON") + "]\n");
        res.Append("safe name of [] = [" + SafeFileBase("") + "]\n");
        showAmitFolderOverride = null;
        return res.ToString();
    }

    // tests only: draws the ring to a picture file (on a dark grey backdrop so the see-through parts show)
    public static string MenuSelfTest(string pngPath, string icon, int n, int hover)
    {
        try
        {
            iconPath = icon;
            List<LiveItem> items = new List<LiveItem>();
            for (int i = 0; i < n; i++) items.Add(i == 0 ? new LiveItem("dictate", "Dictate", "Talk to type") : i == 1 ? new LiveItem("showamit", "Show Amit", "Show an area") : i == 2 ? new LiveItem("voice", "Voice", "Say what to do") : i == 3 ? new LiveItem("talk", "Read", "Read it aloud") : new LiveItem("item" + i, "Choice " + (i + 1), "Example"));
            using (Bitmap b = RenderLive(items, hover, false))
            using (Bitmap outp = new Bitmap(b.Width, b.Height))
            using (Graphics g = Graphics.FromImage(outp))
            {
                g.Clear(Color.FromArgb(70, 80, 100));
                g.DrawImage(b, 0, 0);
                outp.Save(pngPath, ImageFormat.Png);
            }
            return "ok";
        }
        catch (Exception ex) { return "error: " + ex.Message; }
    }

    // tests only: shows the real see-through ring on screen for a few seconds (no mouse watching is started)
    public static string MenuShowTest(string icon, int cx, int cy, int hover, int ms)
    {
        try
        {
            iconPath = icon;
            EnsureLiveForm();
            menuCx = cx; menuCy = cy; liveOpen = true; menuReady = true; liveHover = hover;
            ShowLive(hover);
            Thread.Sleep(ms);
            HideMenuUi();
            Thread.Sleep(300);
            return "ok";
        }
        catch (Exception ex) { return "error: " + ex.Message; }
    }

    // =====================================================================================================
    //  Settings, status, log (the bridge's /api/whisper/* calls these)
    // =====================================================================================================
    static void LoadSettings()
    {
        try
        {
            if (!File.Exists(settingsPath)) return;
            foreach (string line in File.ReadAllLines(settingsPath))
            {
                int eq = line.IndexOf('=');
                if (eq < 1) continue;
                string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                if (k == "enabled") enabled = v != "0";
                else if (k == "button" && (v == "right" || v == "middle" || v == "x1" || v == "x2")) button = v;
                else if (k == "holdMs") { int n; if (Int32.TryParse(v, out n) && n >= 150 && n <= 1500) holdMs = n; }
                else if (k == "micOk") micOk = v == "1";
                else if (k == "setupShown") setupShown = v == "1";
                else if (k == "sendEnter") sendEnter = v == "1";
                else if (k == "textOnly") textOnly = v != "0";
                else if (k == "latch") latchMode = v != "0";
                else if (k == "live") liveMenu = v != "0";
                else if (k == "keepReady" && (v == "press" || v == "30s" || v == "5" || v == "10" || v == "30" || v == "never")) keepReady = v;
            }
        }
        catch { }
    }
    static void SaveSettings()
    {
        try { File.WriteAllText(settingsPath, "enabled=" + (enabled ? "1" : "0") + "\r\nbutton=" + button + "\r\nholdMs=" + holdMs + "\r\nmicOk=" + (micOk ? "1" : "0") + "\r\nsetupShown=" + (setupShown ? "1" : "0") + "\r\nsendEnter=" + (sendEnter ? "1" : "0") + "\r\nkeepReady=" + keepReady + "\r\ntextOnly=" + (textOnly ? "1" : "0") + "\r\nlatch=" + (latchMode ? "1" : "0") + "\r\nlive=" + (liveMenu ? "1" : "0") + "\r\n"); } catch { }
    }

    // enabledStr "1"/"0" or empty to leave alone; holdStr milliseconds or empty
    public static string Configure(string enabledStr, string holdStr, string buttonStr)
    {
        if (!String.IsNullOrEmpty(enabledStr)) enabled = enabledStr != "0";
        int n;
        if (!String.IsNullOrEmpty(holdStr) && Int32.TryParse(holdStr, out n) && n >= 150 && n <= 1500) holdMs = n;
        if (buttonStr == "right" || buttonStr == "middle" || buttonStr == "x1" || buttonStr == "x2") button = buttonStr;
        SaveSettings();
        if (!enabled) { lock (sync) { if (state == ST_PENDING) { state = ST_IDLE; token++; } } }
        return StatusJson();
    }

    // "1" turns on pressing Enter when the button is let go; "0" turns it off
    public static string SetSendEnter(string v) { sendEnter = v == "1"; SaveSettings(); return StatusJson(); }

    // "1" = only type into a text box (default); "0" = type wherever the focus is
    public static string SetTextOnly(string v) { textOnly = v != "0"; SaveSettings(); return StatusJson(); }

    // Opens the Amit Hub in the person's own default browser (so their existing sign-in is used). The address is fixed here on purpose.
    // v1.27: Windows keeps the program the person was in (VS Code) in front when a new browser window starts, so the Amit Live window came up behind it.
    // Wait for the window (its title is "Amit Live", owned by Edge or Chrome), then make it topmost for a moment, give it the focus, and let it down to a normal window.
    // v1.31: is an Amit Live window already open? Its title is "Ask Amit" (or "Ask Amit - ...", or the first page's "Amit Live"), owned by Edge or Chrome. Returns its handle, or zero.
    static int chatOpenedAt = 0;
    static IntPtr FindAmitLiveWindowNow()
    {
        IntPtr found = IntPtr.Zero;
        try
        {
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                StringBuilder sb = new StringBuilder(256);
                GetWindowText(h, sb, 256);
                string t = sb.ToString().Trim();
                if (t != "Ask Amit" && !t.StartsWith("Ask Amit - ") && t != "Amit Live") return true;
                try
                {
                    uint pid; GetWindowThreadProcessId(h, out pid);
                    string pn = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant();
                    if (pn == "msedge" || pn == "chrome") { found = h; return false; }
                }
                catch { }
                return true;
            }, IntPtr.Zero);
        }
        catch { }
        return found;
    }
    // bring an already open Amit Live window to the front (also from the taskbar if it was minimized) and give it the focus
    static void FrontWindow(IntPtr found)
    {
        try
        {
            SetWindowPos(found, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);
            FocusWindow(found);
            Thread.Sleep(300);
            if (GetForegroundWindow() != found) FocusWindow(found);
            SetWindowPos(found, (IntPtr)(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);
        }
        catch (Exception ex) { Log("FrontWindow: " + ex.Message); }
    }
    static void BringAmitLiveFront()
    {
        try
        {
            IntPtr found = IntPtr.Zero;
            for (int i = 0; i < 50 && found == IntPtr.Zero; i++)          // up to about 10 seconds
            {
                Thread.Sleep(200);
                EnumWindows(delegate (IntPtr h, IntPtr l)
                {
                    if (!IsWindowVisible(h)) return true;
                    StringBuilder sb = new StringBuilder(256);
                    GetWindowText(h, sb, 256);
                    string t = sb.ToString().Trim();
                    if (t != "Ask Amit" && !t.StartsWith("Ask Amit - ") && t != "Amit Live") return true;      // the page's title (also what the taskbar shows); "Amit Live" is the title the first published page had
                    try
                    {
                        uint pid; GetWindowThreadProcessId(h, out pid);
                        string pn = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant();
                        if (pn == "msedge" || pn == "chrome") { found = h; return false; }
                    }
                    catch { }
                    return true;
                }, IntPtr.Zero);
            }
            if (found == IntPtr.Zero) { Log("Amit Live window: not found to bring in front"); return; }
            SetWindowPos(found, (IntPtr)(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);      // topmost, no move, no resize, show
            FocusWindow(found);
            Thread.Sleep(600);
            if (GetForegroundWindow() != found) FocusWindow(found);
            SetWindowPos(found, (IntPtr)(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);      // back to a normal window (it stays in front because it is active)
            Log("Amit Live window in front = " + (GetForegroundWindow() == found));
        }
        catch (Exception ex) { Log("BringAmitLiveFront: " + ex.Message); }
    }
    // v1.29: is the internet reachable? Any answer from the Amit site counts (even an error page); no answer in 3 seconds means no.
    static bool InternetUp()
    {
        try
        {
            System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072;     // TLS 1.2
            System.Net.HttpWebRequest r = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://ask-amit.github.io/Amit/ComputerHealth/amit_helper_manifest.json");
            r.Method = "HEAD"; r.Timeout = 3000; r.ReadWriteTimeout = 3000;
            using (System.Net.WebResponse w = r.GetResponse()) { return true; }
        }
        catch (System.Net.WebException wex) { return wex.Response != null; }
        catch { return false; }
    }

    // The page the Amit Live window shows when there is no internet. The bridge serves it at /amit-live-offline (it lives inside this file so no new file has to be installed).
    // It tells the person plainly, offers the Windows network settings and a Try again, and keeps the two tabs that only need the helper (My Computer, Computer Health).
    // Plain ASCII, no double quotes (this is a C# verbatim string).
    public static string OfflinePage()
    {
        return @"<!DOCTYPE html><html lang='en'><head><meta charset='UTF-8'><meta name='viewport' content='width=device-width, initial-scale=1.0'><title>Ask Amit</title><link rel='icon' type='image/x-icon' href='/amit-icon.ico'>
<style>
:root{--bg:#09141f;--surface:#0f2338;--line:rgba(201,168,76,.55);--gold:#c9a84c;--text:#f0e8d0;--dim:rgba(240,232,208,.55)}
*{box-sizing:border-box}html,body{height:100%;margin:0;background:var(--bg);color:var(--text);font:14px/1.5 'Segoe UI',system-ui,sans-serif}
#head{position:fixed;top:0;left:0;right:0;height:64px;display:flex;align-items:center;gap:12px;padding:0 16px;background:var(--bg);border-bottom:1px solid var(--line)}
#head .brand{font-size:26px;font-weight:700;color:var(--gold);white-space:nowrap}#head .mid{flex:1;text-align:center;min-width:0}
#head .t{font-size:14px;font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}#head .n{font-size:12px;color:var(--dim)}
#tabs{position:fixed;top:64px;left:0;right:0;height:38px;display:flex;gap:2px;padding:4px 8px 0;background:var(--bg);border-bottom:1px solid var(--line)}
.tab{flex:1;border:1px solid transparent;border-bottom:none;background:transparent;color:var(--dim);font:inherit;font-size:13px;font-weight:600;cursor:pointer;border-radius:8px 8px 0 0;padding:0 4px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.tab.on{background:var(--surface);color:var(--gold);border-color:var(--line)}
.pane{position:fixed;top:102px;left:0;right:0;bottom:0;display:none;overflow:auto;padding:16px;background:var(--surface)}.pane.on{display:block}
h2{margin:0 0 8px;font-size:16px;color:var(--gold)}p{margin:8px 0}.dim{color:var(--dim)}
.btn{display:inline-block;border:1px solid var(--line);background:transparent;color:var(--gold);padding:8px 12px;border-radius:8px;font:inherit;font-weight:600;cursor:pointer;text-decoration:none;margin:4px 6px 4px 0}.btn:hover{background:rgba(201,168,76,.12)}
.row{display:flex;justify-content:space-between;gap:10px;padding:6px 0;border-bottom:1px solid var(--line)}
.good{color:#5fbf7a}.bad{color:#e07a6a}.warn{color:#e0b44a}
.verdict{font-size:15px;font-weight:600;margin:4px 0 12px}.tiles{display:grid;grid-template-columns:1fr 1fr;gap:8px}
.tile{border:1px solid var(--line);border-radius:10px;padding:10px 12px}.tile .big{font-size:22px;font-weight:700;line-height:1.2}.tile .lbl{color:var(--dim);font-size:12px}
iframe{width:100%;height:430px;border:1px solid var(--line);border-radius:8px;background:#fff;margin-top:8px}
</style></head><body>
<div id='head'><div class='brand'>Amit Helper</div><div class='mid'><div class='t'>Your personal computer configuration</div><div class='n' id='pcName'>&nbsp;</div></div></div>
<div id='tabs'><button class='tab on' data-t='ask'>Ask Amit</button><button class='tab' data-t='pc'>My Computer</button><button class='tab' data-t='words'>My Words</button><button class='tab' data-t='health'>Computer Health</button></div>
<div class='pane on' id='pane-ask'>
 <h2>We could not connect to your internet service</h2>
 <p>Amit needs the internet to talk with you. We would love to get you connected.</p>
 <p class='dim'>A few things to try: make sure Wi-Fi is on or the network cable is plugged in, then wait a minute. If it still does not work, turn your router off and on again.</p>
 <p><a class='btn' href='ms-settings:network-status'>Open Windows network settings</a> <a class='btn' href='ms-settings:troubleshoot'>Windows troubleshooters</a></p>
 <p><button class='btn' id='again'>Try again</button> <span id='state' class='dim'></span></p>
 <p class='dim'>This window checks again by itself every 15 seconds. The My Computer and Computer Health tabs still work without the internet.</p>
</div>
<div class='pane' id='pane-pc'><h2>My Computer</h2><div id='pcStatus'><p class='dim'>Checking the helper on this computer...</p></div><p><a class='btn' href='/whisper' target='_blank'>Open the full settings page</a></p><div id='pcFrame'></div></div>
<div class='pane' id='pane-words'><h2>My Words</h2><p>Your own fixes for how Amit hears you, spoken shortcuts, and your voice, key and mouse commands are kept with your Amit account, so they need the internet.</p><p class='dim'>They will be here again as soon as you are connected.</p></div>
<div class='pane' id='pane-health'><h2>Computer Health</h2><div id='chVerdict' class='verdict dim'>Looking at how this computer is doing...</div><div id='chTiles' class='tiles'></div><div id='chTop'></div><p class='dim' id='chStamp'></p><p class='dim'>The full Computer Health dashboard needs the internet.</p></div>
<script>
var cur='ask',frameMade=false,timer=null;
fetch('/api/device').then(function(r){return r.json();}).then(function(j){if(j&&j.deviceName)document.getElementById('pcName').textContent=j.deviceName;}).catch(function(){});
function row(a,b){return '<div class=\'row\'><span>'+a+'</span><span>'+b+'</span></div>';}
function show(t){cur=t;document.querySelectorAll('.tab').forEach(function(b){b.classList.toggle('on',b.getAttribute('data-t')===t);});
 ['ask','pc','words','health'].forEach(function(n){document.getElementById('pane-'+n).classList.toggle('on',n===t);});
 if(t==='pc')pc(); if(t==='health')health();}
document.querySelectorAll('.tab').forEach(function(b){b.addEventListener('click',function(){show(b.getAttribute('data-t'));});});
function again(){var s=document.getElementById('state');s.textContent='Checking...';
 fetch('https://ask-amit.github.io/Amit/ComputerHealth/amit_helper_manifest.json',{mode:'no-cors',cache:'no-store'}).then(function(){location.href='https://ask-amit.github.io/Amit/ComputerHealth/AmitLive.html';}).catch(function(){s.textContent='Still not connected.';});}
document.getElementById('again').addEventListener('click',again);
setInterval(function(){if(cur==='ask')again();},15000);
function pc(){var box=document.getElementById('pcStatus');
 fetch('/api/helper/status').then(function(r){return r.json();}).then(function(j){
  box.innerHTML=row('Amit helper on this computer','<span class=\'good\'>running</span>')+row('Helper version',j.helperVersion||'unknown')+row('Can update itself',j.canUpdate?'<span class=\'good\'>yes</span>':'no');
  if(!frameMade){frameMade=true;var f=document.createElement('iframe');f.src='/whisper';document.getElementById('pcFrame').appendChild(f);}
 }).catch(function(){box.innerHTML=row('Amit helper on this computer','<span class=\'bad\'>not reachable</span>');});}
function tile(l,v,c,s){return '<div class=\'tile\'><div class=\'lbl\'>'+l+'</div><div class=\'big '+c+'\'>'+v+'</div><div class=\'lbl\'>'+(s||'')+'</div></div>';}
function health(){if(!timer){timer=setInterval(function(){if(cur==='health')health();},10000);}
 var vd=document.getElementById('chVerdict');
 fetch('/api/health-snapshot').then(function(r){return r.json();}).then(function(j){
  if(j.error)throw new Error(j.error);
  var cc=j.cpuPct>=90?'bad':j.cpuPct>=70?'warn':'good',rc=j.ramPct>=90?'bad':j.ramPct>=80?'warn':'good',dc=j.diskFreePct<10?'bad':j.diskFreePct<20?'warn':'good';
  var rk={good:0,warn:1,bad:2},w=Math.max(rk[cc],rk[rc],rk[dc]),n=[];
  if(cc!=='good')n.push('the processor is busy'); if(rc!=='good')n.push('memory is getting full'); if(dc!=='good')n.push('the main drive is running low on space');
  vd.className='verdict '+['good','warn','bad'][w];
  vd.textContent=w===0?'This computer is doing well right now.':(w===1?'Worth watching: ':'Needs attention: ')+n.join(', ')+'.';
  var up=j.uptimeHours>=48?Math.round(j.uptimeHours/24)+' days':Math.round(j.uptimeHours)+' hours';
  document.getElementById('chTiles').innerHTML=tile('Processor busy',j.cpuPct+'%',cc,'right now')+tile('Memory in use',j.ramPct+'%',rc,'of '+j.ramTotalGb+' GB')+tile('Main drive free',j.diskFreePct+'%',dc,j.diskFreeGb+' GB free')+tile('On for',up,'','since last restart');
  var top=(j.top||[]).map(function(x){return row(x.name,x.mb>=1024?(x.mb/1024).toFixed(1)+' GB':x.mb+' MB');}).join('');
  document.getElementById('chTop').innerHTML=top?'<h2 style=\'margin-top:14px\'>Using the most memory</h2>'+top:'';
  document.getElementById('chStamp').textContent='Updated '+new Date().toLocaleTimeString();
 }).catch(function(){vd.className='verdict bad';vd.textContent='Could not read this computer.';document.getElementById('chTiles').innerHTML='';document.getElementById('chTop').innerHTML='';});}
var lf=Date.now();setInterval(function(){if(document.hasFocus()){lf=Date.now();}else if(Date.now()-lf>=60000){try{window.close();}catch(e){}}},5000);
</script></body></html>";
    }

    public static string OpenHub() { return OpenHub(""); }
    // Ask Amit from the ring: the Amit Live window (ComputerHealth\AmitLive.html: tabs Ask Amit / My Computer / My Words, Ask Amit first) in a small window of its own (Edge/Chrome app mode: its own title bar and taskbar icon, movable and resizable).
    // It uses the browser's normal profile, so the person's existing Hub sign-in applies; the helper holds no login. Under 700 px wide the chat box fills the window.
    // No Edge or Chrome found: the Hub opens in the default browser instead.
    public static string OpenChatWindow()
    {
        try
        {
            // v1.31: one Amit Live window only. Already open: bring it to the front and stop (a second press used to open another one). Started a moment ago and still loading: start nothing.
            IntPtr already = FindAmitLiveWindowNow();
            if (already != IntPtr.Zero) { FrontWindow(already); Log("Amit Live window was already open: brought it to the front"); return "{\"ok\":true,\"already\":true}"; }
            if (chatOpenedAt != 0 && Environment.TickCount - chatOpenedAt < 12000) { Log("Amit Live window is still opening: no second one started"); return "{\"ok\":true,\"already\":true}"; }
            string exe = FindBrowser();
            if (exe == null) return OpenHub("?ask=amit");
            // v1.29: with no internet the live page cannot load at all (the browser would show its own error), so the helper opens its own offline page instead
            bool up = InternetUp();
            string url = up ? "https://ask-amit.github.io/Amit/ComputerHealth/AmitLive.html" : "http://localhost:" + bridgePort + "/amit-live-offline";
            if (!up) Log("No internet: opened the offline Amit Live page");
            // v1.30: a quarter of the screen's width and half its height (the screen the pointer was on), but never smaller than 480 x 520
            int w = 640, h = 720;
            try { Rectangle wa = Screen.FromPoint(new Point(menuOpenX, menuOpenY)).WorkingArea; w = Math.Max(480, wa.Width / 4); h = Math.Max(520, wa.Height / 2); } catch { }
            ProcessStartInfo psi = new ProcessStartInfo(exe, "--app=" + url + " --window-size=" + w + "," + h);
            psi.UseShellExecute = false;
            chatOpenedAt = Environment.TickCount;
            Process.Start(psi);
            Log("Opened the Ask Amit chat window");
            ThreadPool.QueueUserWorkItem(delegate { BringAmitLiveFront(); });   // v1.27: it opened BEHIND VS Code; put it in front
            return "{\"ok\":true}";
        }
        catch (Exception ex) { Log("OpenChatWindow: " + ex.Message); return OpenHub("?ask=amit"); }
    }
    // v1.49: "preview" (said in Voice): Amit Preview, a window with a paste box on the left and the picture of the pasted HTML on the right
    // (page AmitPreview.html). Opened the same way as the Ask Amit window: Edge/Chrome app mode, one window only, brought in front.
    // It opens the copy kept in the helper's own folder (no internet needed); only when that file is missing does it use the copy on the Amit site.
    // What is pasted into the page stays in the window (the preview frame is sandboxed).
    static int previewOpenedAt = 0;
    static IntPtr FindPreviewWindowNow()
    {
        IntPtr found = IntPtr.Zero;
        try
        {
            EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                StringBuilder sb = new StringBuilder(256);
                GetWindowText(h, sb, 256);
                string t = sb.ToString().Trim();
                if (t != "Amit Preview" && !t.StartsWith("Amit Preview - ")) return true;
                try
                {
                    uint pid; GetWindowThreadProcessId(h, out pid);
                    string pn = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant();
                    if (pn == "msedge" || pn == "chrome") { found = h; return false; }
                }
                catch { }
                return true;
            }, IntPtr.Zero);
        }
        catch { }
        return found;
    }
    // AMIT-MENU: amit-preview
    public static string OpenPreviewWindow()
    {
        try
        {
            IntPtr already = FindPreviewWindowNow();
            if (already != IntPtr.Zero) { FrontWindow(already); Log("Amit Preview window was already open: brought it to the front"); return "{\"ok\":true,\"already\":true}"; }
            if (previewOpenedAt != 0 && Environment.TickCount - previewOpenedAt < 12000) { Log("Amit Preview window is still opening: no second one started"); return "{\"ok\":true,\"already\":true}"; }
            string exe = FindBrowser();
            if (exe == null) { ShowOverlay("Amit Preview\nNo Edge or Chrome was found on this computer."); HideOverlayLater(4000); return "{\"ok\":false}"; }
            // the copy of the page in the helper's own folder opens at once and needs no internet; without it, the copy on the Amit site is used
            string localPage = "";
            try { localPage = Path.Combine(Path.GetDirectoryName(iconPath), "AmitPreview.html"); } catch { }
            string url;
            if (localPage.Length > 0 && File.Exists(localPage)) url = new Uri(localPage).AbsoluteUri;
            else
            {
                if (!InternetUp()) { ShowOverlay("Amit Preview\nIt needs the internet to open. Try again when you are connected."); HideOverlayLater(5000); return "{\"ok\":false}"; }
                url = "https://ask-amit.github.io/Amit/AmitCoder/AmitPreview.html";
            }
            // most of the screen: 70% of its width and 80% of its height (the screen the pointer was on), never smaller than 800 x 560
            int w = 1100, ht = 760;
            try { Rectangle wa = Screen.FromPoint(new Point(menuOpenX, menuOpenY)).WorkingArea; w = Math.Max(800, wa.Width * 7 / 10); ht = Math.Max(560, wa.Height * 8 / 10); } catch { }
            ProcessStartInfo psi = new ProcessStartInfo(exe, "--app=" + url + " --window-size=" + w + "," + ht);
            psi.UseShellExecute = false;
            previewOpenedAt = Environment.TickCount;
            Process.Start(psi);
            Log("Opened the Amit Preview window");
            ThreadPool.QueueUserWorkItem(delegate { BringPreviewFront(); });
            return "{\"ok\":true}";
        }
        catch (Exception ex) { Log("OpenPreviewWindow: " + ex.Message); return "{\"ok\":false}"; }
    }
    static void BringPreviewFront()
    {
        try
        {
            IntPtr found = IntPtr.Zero;
            for (int i = 0; i < 50 && found == IntPtr.Zero; i++) { Thread.Sleep(200); found = FindPreviewWindowNow(); }      // up to about 10 seconds
            if (found == IntPtr.Zero) { Log("Amit Preview window: not found to bring in front"); return; }
            FrontWindow(found);
        }
        catch (Exception ex) { Log("BringPreviewFront: " + ex.Message); }
    }
    // AMIT-MENU: amit-question
    // 2.47: opens AmitQuestionPopup.html with its question/request data, the same way OpenPreviewWindow opens AmitPreview.html.
    // Not reused like the Preview window - each call is its own short-lived window, closed by the page itself once every item is answered.
    public static string OpenQuestionWindow(string dataJson)
    {
        try
        {
            string exe = FindBrowser();
            if (exe == null) { ShowOverlay("Amit Question\nNo Edge or Chrome was found on this computer."); HideOverlayLater(4000); return "{\"ok\":false}"; }
            string localPage = "";
            try { localPage = Path.Combine(Path.GetDirectoryName(iconPath), "AmitQuestionPopup.html"); } catch { }
            if (localPage.Length == 0 || !File.Exists(localPage)) { Log("OpenQuestionWindow: AmitQuestionPopup.html not found"); return "{\"ok\":false}"; }
            string url = new Uri(localPage).AbsoluteUri;
            if (!String.IsNullOrEmpty(dataJson)) url += "?data=" + Uri.EscapeDataString(dataJson);
            int w = 460, ht = 300;   // a small starting size; the page itself resizes to fit its real content once rendered (fitWindowToContent)
            ProcessStartInfo psi = new ProcessStartInfo(exe, "--app=" + url + " --window-size=" + w + "," + ht);
            psi.UseShellExecute = false;
            IntPtr inFront = GetForegroundWindow(); if (inFront != IntPtr.Zero && !IsQuestionWindow(inFront) && !IsListeningWindow(inFront)) questionReturn = inFront;
            questionOpened++;
            if (coderMic)   // 2.53: the Coder microphone goes off first, so the window starts with the microphone to itself
            {
                Log("Question window: the Coder microphone is switched off first");
                coderMic = false;
                DictatePause();
            }
            questionPendingUntil = DateTime.UtcNow.AddSeconds(15);
            Process.Start(psi);
            { int gen = ++questionDressGen; ThreadPool.QueueUserWorkItem(delegate { DressQuestionWindow(gen); }); }   // 2.51: on top and with the Amit icon (no sound)
            Log("Opened the Amit Question window");
            return "{\"ok\":true}";
        }
        catch (Exception ex) { Log("OpenQuestionWindow: " + ex.Message); return "{\"ok\":false}"; }
    }
    // v1.32: the Show Amit button hands a saved picture to the Amit Live window, which posts it into the person's chat for today under their own sign-in
    // (the helper holds no login). The window asks /api/showamit/pending for it; it is offered for 5 minutes, then forgotten.
    static string shotPath, shotTitle = "", shotText = "", shotId = "", shotNote = "";
    static bool shotMobile = false;      // 1.58: a photo from the phone: the window opens a NEW numbered "Mobile #N" chat for it instead of today's chat, and primes Amit with the person's note
    static DateTime shotAt = DateTime.MinValue;
    public static string SendShotToAmit(string pngPath, string title, string text) { return SendShotToAmit(pngPath, title, text, false, null); }
    public static string SendShotToAmit(string pngPath, string title, string text, bool mobile, string note) { return SendShotToAmit(pngPath, title, text, mobile, note, ""); }
    static string shotOrigin = "";      // 2.11: the page that opened Show Amit from its picture button; only that page takes the picture, and the Amit Live window is not opened
    public static string SendShotToAmit(string pngPath, string title, string text, bool mobile, string note, string origin)
    {
        try
        {
            if (String.IsNullOrEmpty(pngPath) || !File.Exists(pngPath)) return "{\"ok\":false,\"error\":\"no picture\"}";
            if (new FileInfo(pngPath).Length > 25 * 1024 * 1024) return "{\"ok\":false,\"error\":\"the picture is too large\"}";
            shotPath = pngPath; shotTitle = (title ?? "").Trim(); shotText = (text ?? "").Trim();
            shotMobile = mobile; shotNote = (note ?? "").Trim(); if (shotNote.Length > 400) shotNote = shotNote.Substring(0, 400);
            if (shotText.Length > 600) shotText = shotText.Substring(0, 600);
            shotId = ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds).ToString(); shotAt = DateTime.UtcNow;
            shotOrigin = (origin ?? "").Trim(); if (shotOrigin.Length > 80) shotOrigin = shotOrigin.Substring(0, 80);
            if (shotOrigin.Length > 0) { Log("Show Amit: picture offered to the page that opened it (" + Path.GetFileName(pngPath) + ")"); return "{\"ok\":true}"; }
            Log("Show Amit: picture handed to the Amit Live window (" + Path.GetFileName(pngPath) + ")");
            ThreadPool.QueueUserWorkItem(delegate { OpenChatWindow(); });
            return "{\"ok\":true}";
        }
        catch (Exception ex) { return "{\"ok\":false,\"error\":\"" + JsonEsc(ex.Message) + "\"}"; }
    }
    public static string ShotPendingJson()
    {
        try
        {
            if (shotPath == null || !File.Exists(shotPath) || (DateTime.UtcNow - shotAt).TotalMinutes > 5) return "{\"id\":\"\"}";
            return "{\"id\":\"" + shotId + "\",\"name\":\"" + JsonEsc(Path.GetFileName(shotPath)) + "\",\"title\":\"" + JsonEsc(shotTitle) + "\",\"text\":\"" + JsonEsc(shotText) + "\",\"origin\":\"" + JsonEsc(shotOrigin) + "\",\"mobile\":" + (shotMobile ? "true" : "false") + ",\"note\":\"" + JsonEsc(shotNote) + "\",\"bytes\":" + new FileInfo(shotPath).Length + "}";
        }
        catch { return "{\"id\":\"\"}"; }
    }
    // 3.04: the receipts Show Amit returned to AmitBooks (see "Back to the books" in ShowAmitForm)
    public static string BooksWaiting(string book) { try { return ShowAmitForm.BooksWaitingJson(ShowAmitForm.BooksRoot(), book); } catch (Exception ex) { Log("Books waiting: " + ex.Message); return "{\"ok\":false,\"items\":[]}"; } }
    public static byte[] BooksPictureOf(string number) { try { return ShowAmitForm.BooksPicture(ShowAmitForm.BooksRoot(), number); } catch (Exception ex) { Log("Books picture: " + ex.Message); return null; } }
    public static string BooksMark(string book, string number, string how) { try { return ShowAmitForm.BooksDone(ShowAmitForm.BooksRoot(), book, number, how) ? "{\"ok\":true}" : "{\"ok\":false}"; } catch (Exception ex) { Log("Books mark: " + ex.Message); return "{\"ok\":false}"; } }
    public static byte[] ShotPendingBytes(string id)
    {
        try { if (shotPath == null || id != shotId || (DateTime.UtcNow - shotAt).TotalMinutes > 5 || !File.Exists(shotPath)) return null; return File.ReadAllBytes(shotPath); }
        catch { return null; }
    }
    // query: "" for the plain Hub, "?ask=amit" to have the Hub open the Ask Amit chat box once the person is signed in (the browser's own login is used; the helper holds none)
    public static string OpenHub(string query)
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("https://ask-amit.github.io/Amit/Hub/amit-hub.html" + query);
            psi.UseShellExecute = true;
            Process.Start(psi);
            Log("Opened the Amit Hub in the default browser");
            return "{\"ok\":true}";
        }
        catch (Exception ex) { return "{\"error\":\"" + ex.Message.Replace("\"", "'").Replace("\\", "/") + "\"}"; }
    }
    // seconds unused before the listening window is closed (0 = never). "press" = only started when the button is pressed, closed after 2 minutes;
    // "30s" = 30 seconds; "5", "10", "30" = that many minutes.
    static int CloseAfterSeconds()
    {
        if (keepReady == "press") return 120;
        if (keepReady == "never") return 0;
        if (keepReady == "30s") return 30;
        int m; return Int32.TryParse(keepReady, out m) && m > 0 ? m * 60 : 600;
    }

    // "press", "5", "10", "30" or "never"
    public static string SetKeepReady(string v)
    {
        if (v == "press" || v == "30s" || v == "5" || v == "10" || v == "30" || v == "never")
        {
            keepReady = v; SaveSettings();
            lastUse = DateTime.UtcNow;
            // asked to keep it ready: have it ready now
            if (v != "press" && enabled && micOk && HostGone()) ThreadPool.QueueUserWorkItem(delegate { EnsureHost(); });
        }
        return StatusJson();
    }

    // how many Show Amit windows are open (the updater never restarts the helper while one is, so nothing unsaved is lost)
    static int OpenEditorCount() { lock (editorsLock) { return openEditors.Count; } }

    public static string StartLearn() { learning = true; return StatusJson(); }
    public static string CancelLearn() { learning = false; return StatusJson(); }

    public static string StatusJson()
    {
        string st;
        lock (sync) { st = state == ST_IDLE ? "idle" : state == ST_PENDING ? "pending" : state == ST_LISTEN ? "listening" : state == ST_FINISH ? "finishing" : state == ST_STOPPEND ? "stopping" : state == ST_MENU ? "menu" : "drag"; }
        return "{\"version\":\"" + Version + "\",\"enabled\":" + (enabled ? "true" : "false") + ",\"button\":\"" + button + "\",\"holdMs\":" + holdMs
            + ",\"sendEnter\":" + (sendEnter ? "true" : "false") + ",\"keepReady\":\"" + keepReady + "\",\"textOnly\":" + (textOnly ? "true" : "false") + ",\"hook\":" + (hookOk ? "true" : "false") + ",\"page\":" + (PageAlive() ? "true" : "false") + ",\"micOk\":" + (micOk ? "true" : "false")
            + ",\"live\":" + (liveMenu ? "true" : "false") + ",\"hotkeyWarn\":\"" + JsonEsc(hotkeyWarn) + "\",\"editors\":" + OpenEditorCount() + ",\"learning\":" + (learning ? "true" : "false") + ",\"state\":\"" + st + "\",\"browser\":\"" + browserUsed + "\"}";
    }

    // =====================================================================================================
    //  My Words and Voice commands (v1.23)
    //  The person's list (mishearing fixes, spoken shortcuts, voice / key / mouse commands) is kept in the database under their Hub login.
    //  This computer keeps only a small plain-text copy, my_words.txt, loaded into memory once: matching a phrase never touches the
    //  disk or the network, and nothing here polls. The Hub (which has the login) sends the list down and collects any local changes
    //  (/api/words/sync, /api/words/ack). Escaped one-line-per-row format: kind|id|f1|f2|f3|f4|f5|f6|updated|pending
    //    fix      f1 = what it comes out as, f2 = what was meant
    //    shortcut f1 = the phrase said, f2 = the longer instruction it stands for
    //    command  f1 = trigger type (voice | key | mouse), f2 = the trigger (a phrase, a key such as pause, a mouse button),
    //             f3 = the action (dictate, showamit, openhub, cancel, voice, ring), f4 = label, f5 = 1 if it asks first, f6 = 1 if on
    // =====================================================================================================
    class WordRow
    {
        public string Kind = "", Id = "", F1 = "", F2 = "", F3 = "", F4 = "", F5 = "", F6 = "", Updated = "", Pending = "";
    }
    class VoiceCand
    {
        public string Phrase = "", Action = "", Label = "", Kind = "command", Text = "";
        public bool Confirm = false;
        public double Score = 0;
    }
    class VoiceResult
    {
        public string Mode = "none";     // run | pick | none
        public VoiceCand Chosen;
        public List<VoiceCand> Options = new List<VoiceCand>();
        public string Heard = "";
    }

    static readonly object wordsLock = new object();
    static List<WordRow> wordRows = new List<WordRow>();
    static string wordsPathOverride = null;
    static string hotkeyWarn = "";
    const int MaxWordRows = 2000;
    const int VoiceListenSeconds = 12;
    static readonly string[] KnownActions = new string[] { "dictate", "showamit", "openhub", "cancel", "voice", "ring", "preview", "mobile" };

    static string WordsPath()
    {
        if (wordsPathOverride != null) return wordsPathOverride;
        return Path.Combine(Path.GetDirectoryName(settingsPath), "my_words.txt");
    }

    static string WEsc(string s) { if (s == null) return ""; return s.Replace("\\", "\\\\").Replace("|", "\\p").Replace("\r", "").Replace("\n", "\\n"); }
    static string WUnesc(string s)
    {
        if (s == null) return "";
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '\\' && i + 1 < s.Length)
            {
                char n = s[i + 1];
                if (n == 'p') { sb.Append('|'); i++; continue; }
                if (n == 'n') { sb.Append('\n'); i++; continue; }
                if (n == '\\') { sb.Append('\\'); i++; continue; }
            }
            sb.Append(c);
        }
        return sb.ToString();
    }
    static string WClean(string s, int max)
    {
        if (s == null) return "";
        StringBuilder sb = new StringBuilder();
        foreach (char c in s) sb.Append(c == '\n' ? '\n' : (c < ' ' ? ' ' : c));
        string t = sb.ToString().Trim();
        return t.Length > max ? t.Substring(0, max) : t;
    }
    static string JsonEsc(string s)
    {
        if (s == null) return "";
        StringBuilder sb = new StringBuilder();
        foreach (char c in s)
        {
            if (c == '\\') sb.Append("\\\\");
            else if (c == '"') sb.Append("\\\"");
            else if (c == '\n') sb.Append("\\n");
            else if (c == '\r') { }
            else if (c == '\t') sb.Append("\\t");
            else if (c < ' ') sb.Append(' ');
            else sb.Append(c);
        }
        return sb.ToString();
    }

    static string WordsLine(WordRow r, bool withPending)
    {
        string s = WEsc(r.Kind) + "|" + WEsc(r.Id) + "|" + WEsc(r.F1) + "|" + WEsc(r.F2) + "|" + WEsc(r.F3) + "|" + WEsc(r.F4) + "|" + WEsc(r.F5) + "|" + WEsc(r.F6) + "|" + WEsc(r.Updated);
        return withPending ? s + "|" + WEsc(r.Pending) : s;
    }

    static WordRow ParseWordLine(string line, bool hasPending)
    {
        if (String.IsNullOrEmpty(line)) return null;
        string[] p = line.Split('|');
        if (p.Length < 9) return null;
        WordRow r = new WordRow();
        r.Kind = WClean(WUnesc(p[0]), 12).ToLowerInvariant();
        if (r.Kind != "fix" && r.Kind != "shortcut" && r.Kind != "command") return null;
        r.Id = WClean(WUnesc(p[1]), 64);
        if (r.Id.Length == 0) return null;
        r.F1 = WClean(WUnesc(p[2]), 120);
        r.F2 = WClean(WUnesc(p[3]), 1000);
        r.F3 = WClean(WUnesc(p[4]), 200);
        r.F4 = WClean(WUnesc(p[5]), 200);
        r.F5 = WClean(WUnesc(p[6]), 4);
        r.F6 = WClean(WUnesc(p[7]), 4);
        r.Updated = WClean(WUnesc(p[8]), 40);
        if (hasPending && p.Length > 9) { string pd = WClean(WUnesc(p[9]), 8); if (pd == "new" || pd == "edit" || pd == "del") r.Pending = pd; }
        if (r.F1.Length == 0) return null;
        return r;
    }

    static void WordsLoad()
    {
        lock (wordsLock)
        {
            wordRows = new List<WordRow>();
            try
            {
                string path = WordsPath();
                if (!File.Exists(path)) return;
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    WordRow r = ParseWordLine(line, true);
                    if (r != null && wordRows.Count < MaxWordRows) wordRows.Add(r);
                }
            }
            catch (Exception ex) { Log("Words: could not read my_words.txt (" + ex.Message + ")"); }
        }
    }

    // caller holds wordsLock
    static void WordsSave()
    {
        try
        {
            StringBuilder sb = new StringBuilder();
            foreach (WordRow r in wordRows) sb.Append(WordsLine(r, true)).Append("\r\n");
            string path = WordsPath();
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
        catch (Exception ex) { Log("Words: could not save my_words.txt (" + ex.Message + ")"); }
    }

    // THE AMIT SITE'S ADDRESSES (2026-11-17): askamit.org is the new home; ask-amit.github.io stays trusted during the move. Add or retire an address HERE only.
    public static readonly string[] AmitSiteOrigins = new string[] { "https://askamit.org", "https://www.askamit.org", "https://ask-amit.github.io" };

    // A web page can only reach these calls from the Amit site (or this computer): the browser fills in the Origin and a page cannot change it.
    public static bool OriginAllowed(string origin)
    {
        if (String.IsNullOrEmpty(origin)) return true;     // not a web page: a program on this computer (it could edit the file itself anyway)
        foreach (string site in AmitSiteOrigins) if (origin == site) return true;
        if (origin.StartsWith("http://localhost") || origin.StartsWith("http://127.0.0.1")) return true;
        return false;
    }

    // ---------- the Hub sends the whole list; local changes not yet in the database are kept and handed back ----------
    // body: one row per line (kind|id|f1..f6|updated). Reply: "ok|<rows>|<warning>" then the rows still waiting to be saved to the database.
    public static string WordsSync(string body)
    {
        List<WordRow> incoming = new List<WordRow>();
        if (body != null)
            foreach (string line in body.Split('\n'))
            {
                WordRow r = ParseWordLine(line.TrimEnd('\r'), false);
                if (r != null && incoming.Count < MaxWordRows) incoming.Add(r);
            }
        string reply;
        lock (wordsLock)
        {
            List<WordRow> keep = new List<WordRow>();
            foreach (WordRow r in wordRows) if (r.Pending != "") keep.Add(r);
            List<WordRow> merged = new List<WordRow>();
            foreach (WordRow r in incoming)
            {
                bool shadow = false;
                foreach (WordRow k in keep) if (k.Id == r.Id) { shadow = true; break; }
                if (!shadow) merged.Add(r);
            }
            merged.AddRange(keep);
            wordRows = merged;
            WordsSave();
            StringBuilder sb = new StringBuilder();
            foreach (WordRow k in keep) sb.Append("\n").Append(WordsLine(k, true));
            reply = "ok|" + wordRows.Count + "|" + WEsc(hotkeyWarn) + sb.ToString();
        }
        Log("Words: the Hub sent " + incoming.Count + " rows");
        ApplyBindings();
        return reply;
    }

    // body: lines "id|newid" for rows the Hub has now saved to the database (a deleted row is removed, others become ordinary rows)
    public static string WordsAck(string body)
    {
        int n = 0;
        lock (wordsLock)
        {
            if (body != null)
                foreach (string line in body.Split('\n'))
                {
                    string[] p = line.TrimEnd('\r').Split('|');
                    if (p.Length < 1 || p[0].Length == 0) continue;
                    string id = WClean(WUnesc(p[0]), 64), newId = p.Length > 1 ? WClean(WUnesc(p[1]), 64) : "";
                    for (int i = 0; i < wordRows.Count; i++)
                    {
                        if (wordRows[i].Id != id || wordRows[i].Pending == "") continue;
                        if (wordRows[i].Pending == "del") wordRows.RemoveAt(i);
                        else { wordRows[i].Pending = ""; if (newId.Length > 0) wordRows[i].Id = newId; }
                        n++;
                        break;
                    }
                }
            WordsSave();
        }
        return "ok|" + n;
    }

    // a change made on this computer (not yet in the database). Used by Amit Live itself; the Hub collects it on its next sync.
    public static void WordsAddLocal(string kind, string f1, string f2)
    {
        if ((kind != "fix" && kind != "shortcut") || String.IsNullOrEmpty(f1)) return;
        lock (wordsLock)
        {
            WordRow r = new WordRow();
            r.Kind = kind; r.Id = "L" + DateTime.UtcNow.Ticks; r.F1 = WClean(f1, 120); r.F2 = WClean(f2, 1000);
            r.Updated = DateTime.UtcNow.ToString("o"); r.Pending = "new";
            wordRows.Add(r);
            WordsSave();
        }
    }

    public static string WordsGet()
    {
        lock (wordsLock)
        {
            StringBuilder sb = new StringBuilder();
            foreach (WordRow r in wordRows) sb.Append(WordsLine(r, true)).Append("\n");
            return "{\"ok\":true,\"count\":" + wordRows.Count + ",\"text\":\"" + JsonEsc(sb.ToString()) + "\"}";
        }
    }

    // ---------- turning the list into what can be said ----------
    static bool IsFiller(string w) { return w == "um" || w == "uh" || w == "er" || w == "erm" || w == "please" || w == "hey" || w == "okay" || w == "ok" || w == "the"; }

    static string NormPhrase(string s)
    {
        if (s == null) return "";
        StringBuilder sb = new StringBuilder();
        foreach (char ch in s.ToLowerInvariant()) sb.Append(Char.IsLetterOrDigit(ch) ? ch : ' ');
        string[] w = sb.ToString().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        StringBuilder o = new StringBuilder();
        foreach (string x in w) { if (IsFiller(x)) continue; if (o.Length > 0) o.Append(' '); o.Append(x); }
        return o.ToString();
    }

    static string ReplaceWords(string s, string from, string to)
    {
        if (from.Length == 0) return s;
        string p = " " + s + " ";
        p = p.Replace(" " + from + " ", " " + to + " ");
        return p.Trim();
    }

    static readonly string[] AmitSoundsLike = new string[] { "a meet", "emmet", "ammit", "a mitt", "hammett", "a mit", "amate", "ammet", "ah meet" };

    // the person's own mishearing fixes (and the common ways the speech engine writes "Amit") applied to what was heard
    static string ApplyFixes(string norm)
    {
        string s = norm;
        foreach (string a in AmitSoundsLike) s = ReplaceWords(s, a, "amit");
        lock (wordsLock)
        {
            foreach (WordRow r in wordRows)
            {
                if (r.Kind != "fix" || r.Pending == "del") continue;
                s = ReplaceWords(s, NormPhrase(r.F1), NormPhrase(r.F2));
            }
        }
        return s;
    }

    // 3.36 (Ryan, 2026-12-31): the person's My Words fixes are put into DICTATED words too, not only Voice commands. Whole words only, any capitals, no question asked.
    // Only the person's own list: the built-in sounds-like list stays with Voice, where a wrong swap cannot change their writing.
    static string SwapMyWords(string text)
    {
        try
        {
            if (String.IsNullOrEmpty(text)) return text;
            lock (wordsLock)
            {
                foreach (WordRow r in wordRows)
                {
                    if (r.Kind != "fix" || r.Pending == "del") continue;
                    string from = (r.F1 ?? "").Trim(), to = (r.F2 ?? "").Trim();
                    if (from.Length == 0 || to.Length == 0) continue;
                    string rx = "(?<![\\p{L}\\p{N}])" + System.Text.RegularExpressions.Regex.Escape(from).Replace("\\ ", "\\s+") + "(?![\\p{L}\\p{N}])";
                    string put = to;
                    text = System.Text.RegularExpressions.Regex.Replace(text, rx, delegate (System.Text.RegularExpressions.Match m) { return put; }, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                }
            }
        }
        catch (Exception ex) { Log("My Words in dictation: " + ex.Message); }
        return text;
    }

    static void AddBuiltIn(List<VoiceCand> l, string action, string label, bool confirm, params string[] phrases)
    {
        foreach (string p in phrases)
        {
            VoiceCand c = new VoiceCand();
            c.Phrase = NormPhrase(p); c.Action = action; c.Label = label; c.Confirm = confirm;
            l.Add(c);
        }
    }

    static List<VoiceCand> BuiltInCommands()
    {
        List<VoiceCand> l = new List<VoiceCand>();
        AddBuiltIn(l, "dictate", "Dictate", false, "dictate", "dictation", "start dictation", "talk to type", "type for me");
        AddBuiltIn(l, "showamit", "Show Amit", false, "show amit", "snapshot", "screenshot", "show an area");
        AddBuiltIn(l, "openhub", "Open the Amit Hub", false, "open amit hub", "open hub", "amit hub", "open my hub", "go to hub");
        AddBuiltIn(l, "preview", "Amit Preview", false, "preview", "open preview", "amit preview", "html preview", "previewer", "open previewer");
        AddBuiltIn(l, "mobile", "Mobile", false, "mobile", "phone photo", "photo from my phone", "from my phone", "check my phone");
        AddBuiltIn(l, "cancel", "Cancel", false, "cancel", "never mind", "stop", "close");
        return l;
    }

    // everything that can be said: the person's own rows first (so theirs win), then the built-in ones
    static List<VoiceCand> VoiceCands()
    {
        List<VoiceCand> l = new List<VoiceCand>();
        lock (wordsLock)
        {
            foreach (WordRow r in wordRows)
            {
                if (r.Pending == "del") continue;
                if (r.Kind == "command" && r.F1 == "voice" && r.F6 != "0")
                {
                    VoiceCand c = new VoiceCand();
                    c.Phrase = NormPhrase(r.F2); c.Action = r.F3.ToLowerInvariant(); c.Label = r.F4.Length > 0 ? r.F4 : r.F3; c.Confirm = r.F5 == "1";
                    if (c.Phrase.Length > 0) l.Add(c);
                }
                else if (r.Kind == "shortcut")
                {
                    VoiceCand c = new VoiceCand();
                    c.Phrase = NormPhrase(r.F1); c.Action = "shortcut"; c.Kind = "shortcut"; c.Label = r.F1; c.Text = r.F2;
                    if (c.Phrase.Length > 0) l.Add(c);
                }
            }
        }
        l.AddRange(BuiltInCommands());
        l.AddRange(BarButtonCands());
        return l;
    }

    // Every button on the Amit bar can be said by its title; nothing is set up per button. The bar keeps bar_buttons.txt (profile TAB title, one per line)
    // up to date, and it is read here only at the moment someone speaks, so a button made a minute ago is already on the list.
    static List<VoiceCand> BarButtonCands()
    {
        List<VoiceCand> l = new List<VoiceCand>();
        try
        {
            string f = Path.Combine(Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "", "AmitComputerHealth"), "bar_buttons.txt");
            if (!File.Exists(f)) return l;
            Dictionary<string, int> count = new Dictionary<string, int>();
            List<string[]> rows = new List<string[]>();
            foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
            {
                string[] a = line.Split(new char[] { '\t' }, 2); if (a.Length < 2 || a[1].Trim().Length == 0) continue;
                rows.Add(a); string k = NormPhrase(a[1]); count[k] = (count.ContainsKey(k) ? count[k] : 0) + 1;
            }
            foreach (string[] a in rows)
            {
                VoiceCand c = new VoiceCand();
                c.Phrase = NormPhrase(a[1]); if (c.Phrase.Length == 0) continue;
                c.Action = "barbutton"; c.Text = a[0] + "\t" + a[1];
                c.Label = count[c.Phrase] > 1 ? a[1] + " (" + a[0] + ")" : a[1];
                l.Add(c);
            }
        }
        catch { }
        return l;
    }

    // the bar program keeps the buttons and carries out their steps. If it is not running, start it (hidden) and wait a few seconds for it to be ready.
    static EventWaitHandle OpenBarRunEvent()
    {
        try { return EventWaitHandle.OpenExisting("Local\\AmitBarRun"); } catch (Exception) { }
        try
        {
            string exe = Path.Combine(barDir ?? "", "AmitBar.exe");
            if (File.Exists(exe)) { ProcessStartInfo psi = new ProcessStartInfo(exe); psi.UseShellExecute = false; Process.Start(psi); Log("Bar: the bar program was not running, so it was started"); }
        }
        catch (Exception ex) { Log("Bar: could not start the bar program: " + ex.Message); }
        for (int i = 0; i < 20; i++) { Thread.Sleep(250); try { return EventWaitHandle.OpenExisting("Local\\AmitBarRun"); } catch (Exception) { } }
        return null;
    }
    static void RunBarButton(VoiceCand c) { RunBarButton(c, false); }
    static void RunBarButton(VoiceCand c, bool quiet)
    {
        try
        {
            EventWaitHandle ev = OpenBarRunEvent();
            if (ev == null) { ShowOverlay(c.Label + "\nThe Amit bar is not running and could not be started. Press Ctrl+Alt+B or Update and reload."); HideOverlayLater(4000); return; }
            string f = Path.Combine(Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "", "AmitComputerHealth"), "bar_run.txt");
            File.WriteAllText(f, c.Text, new UTF8Encoding(false));
            ev.Set(); ev.Close();
            if (!quiet) { ShowOverlay("Pressing " + c.Label); HideOverlayLater(1500); }
        }
        catch (Exception) { ShowOverlay(c.Label + "\nCould not press that button."); HideOverlayLater(3500); }
    }

    static int Lev(string a, string b)
    {
        int[] prev = new int[b.Length + 1], cur = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) prev[j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            int[] t = prev; prev = cur; cur = t;
        }
        return prev[b.Length];
    }

    static double Similarity(string a, string b)
    {
        int m = Math.Max(a.Length, b.Length);
        if (m == 0) return 0;
        double s = 1.0 - (double)Lev(a, b) / m;
        string pa = " " + a + " ", pb = " " + b + " ";
        if ((pa.Contains(pb) || pb.Contains(pa)) && Math.Min(a.Length, b.Length) >= 4) s = Math.Max(s, 0.8);
        return s;
    }

    static string CandKey(VoiceCand c) { return c.Action + "|" + c.Label + "|" + c.Text; }

    // exact match to one command = run it; unclear or several = a numbered list; nothing close = none
    static VoiceResult ResolveVoice(string heard)
    {
        VoiceResult r = new VoiceResult();
        r.Heard = heard ?? "";
        string n = ApplyFixes(NormPhrase(heard));
        if (n.Length == 0) return r;
        List<VoiceCand> cands = VoiceCands();
        List<VoiceCand> exact = new List<VoiceCand>();
        Dictionary<string, bool> seen = new Dictionary<string, bool>();
        foreach (VoiceCand c in cands)
            if (c.Phrase == n && !seen.ContainsKey(CandKey(c))) { seen[CandKey(c)] = true; exact.Add(c); }
        if (exact.Count == 1) { r.Mode = "run"; r.Chosen = exact[0]; return r; }
        if (exact.Count > 1) { r.Mode = "pick"; r.Options = exact; if (r.Options.Count > 5) r.Options.RemoveRange(5, r.Options.Count - 5); return r; }
        Dictionary<string, VoiceCand> best = new Dictionary<string, VoiceCand>();
        foreach (VoiceCand c in cands)
        {
            double s = Similarity(n, c.Phrase);
            if (s < 0.55) continue;
            string key = CandKey(c);
            if (best.ContainsKey(key) && best[key].Score >= s) continue;
            VoiceCand cp = new VoiceCand();
            cp.Phrase = c.Phrase; cp.Action = c.Action; cp.Label = c.Label; cp.Kind = c.Kind; cp.Text = c.Text; cp.Confirm = c.Confirm; cp.Score = s;
            best[key] = cp;
        }
        List<VoiceCand> list = new List<VoiceCand>(best.Values);
        list.Sort(delegate (VoiceCand a, VoiceCand b) { return b.Score.CompareTo(a.Score); });
        if (list.Count > 5) list.RemoveRange(5, list.Count - 5);
        if (list.Count > 0) { r.Mode = "pick"; r.Options = list; }
        return r;
    }

    // a spoken number or answer: 1..max = that choice, 0 = cancel / no, -1 = not understood
    static int ParseChoice(string heard, int max)
    {
        string s = NormPhrase(heard);
        if (s.StartsWith("number ")) s = s.Substring(7);
        if (s.Length == 0) return -1;
        string w = s.Split(' ')[0];
        if (w == "1" || w == "one" || w == "won" || w == "yes" || w == "yeah" || w == "yep" || w == "sure" || w == "confirm") return max >= 1 ? 1 : -1;
        if (w == "2" || w == "two" || w == "to" || w == "too" || w == "tu") return max >= 2 ? 2 : -1;
        if (w == "3" || w == "three" || w == "tree") return max >= 3 ? 3 : -1;
        if (w == "4" || w == "four" || w == "for" || w == "fore") return max >= 4 ? 4 : -1;
        if (w == "5" || w == "five") return max >= 5 ? 5 : -1;
        if (w == "no" || w == "nope" || w == "cancel" || w == "none" || w == "nothing" || w == "stop" || w == "never") return 0;
        return -1;
    }

    // ---------- Voice: one press, one phrase (a number or yes/no is the one follow-up) ----------
    static volatile bool voiceMode = false;
    static int voicePhase = 0;                 // 1 = a command, 2 = a number from a list, 3 = yes or no
    static List<VoiceCand> voiceOptions = new List<VoiceCand>();
    static VoiceCand voicePending = null;
    static int voiceX = 0, voiceY = 0;

    static string VoiceHelpText()
    {
        StringBuilder sb = new StringBuilder("Amit is listening\nYou can say: Dictate, Show Amit, Preview, Open the Hub, Cancel, or the name of any button on your bar");
        int extra = 0;
        lock (wordsLock)
        {
            foreach (WordRow r in wordRows)
                if (r.Kind == "command" && r.F1 == "voice" && r.F6 != "0" && r.Pending != "del" && extra < 3) { sb.Append(", ").Append(r.F4.Length > 0 ? r.F4 : r.F2); extra++; }
        }
        return sb.ToString();
    }

    static void StartVoice()
    {
        POINT p; int x = 0, y = 0;
        if (GetCursorPos(out p)) { x = p.x; y = p.y; }
        StartVoiceListen(x, y, 1);
    }

    static void StartVoiceListen(int x, int y, int phase)
    {
        long t;
        lock (sync)
        {
            if (state != ST_IDLE) { Log("Voice: not started, Amit is busy (state " + state + ")"); return; }
            state = ST_LISTEN; t = ++token;
            voiceMode = true; voicePhase = phase; voiceX = x; voiceY = y;
            latched = false; placing = false; lastSpeech = DateTime.UtcNow;
            if (silenceTimer != null) { silenceTimer.Dispose(); silenceTimer = null; }
            lock (holdLock) { holdBuf.Length = 0; }
            startSent = false; typedAny = false; audioStarted = false; segTyped = 0; lastInterim = ""; endedEvt.Reset();
            correctionOk = false; curTyped = ""; phraseStarted = false; typingAborted = false; fgAtStart = IntPtr.Zero; lastTargetName = ""; modeReady.Reset(); typeModeDecided = false; typeMode = 0; targetChecked = false; abortMsg = "";
            if (capTimer != null) capTimer.Dispose();
            capTimer = new System.Threading.Timer(delegate { VoiceTimeout(t); }, null, VoiceListenSeconds * 1000, Timeout.Infinite);
        }
        lastUse = DateTime.UtcNow;
        Log("Voice: listening (phase " + phase + ")");
        ThreadPool.QueueUserWorkItem(delegate { BeginDictation(x, y, t, false); });
    }

    // =====================================================================================================
    //  v1.63: the Voice menu. While Voice is listening (however it was started: the middle click, Aurora, a key, saying it), turning the wheel
    //  opens a menu of everything Voice understands. The wheel moves, a middle click or a left click chooses, a click anywhere else closes it.
    //  Speaking still works at the same time. If the wheel is never turned, Voice works exactly as before.
    // =====================================================================================================
    class VMRow { public bool Header; public string Text = "", Say = "", Dot = "b"; public int Item = -1; public string Kind = ""; public bool On; }   // v1.87: Kind "toggle" draws an ON/OFF switch, "open" draws an Open button
    static volatile bool vmOpen = false, vmOpening = false;
    static volatile bool vmStandalone = false;   // v1.74: the menu was opened by the middle click with Voice OFF (nothing is listening)
    static int vmOpenX = 0, vmOpenY = 0;
    static int vmSel = 0, vmTop = 0;
    static List<VoiceCand> vmItems = new List<VoiceCand>();
    static List<VMRow> vmRows = new List<VMRow>();
    static Rectangle vmRect = Rectangle.Empty;
    static volatile VoiceCand voiceChosen = null;
    static volatile bool vmSwallowUp = false;
    static int vmSwallowUpTick = 0;
    const int VmW = 400, VmRowH = 28, VmHeadH = 84, VmFootH = 30, VmMaxRows = 11;
    // v1.66: three tabs. 0 = Voice (everything Voice understands), 1 = Mouse (the mouse's sets), 2 = Keyboard (the keyboard's sets). The mouse picks the tab.
    static volatile int vmTab = 0;
    static List<VoiceCand> vmVoiceItems = new List<VoiceCand>();
    static List<VMRow> vmVoiceRows = new List<VMRow>();
    static readonly string[] VmTabNames = new string[] { "Voice", "Mouse", "Keyboard" };
    static Rectangle VmTabRect(int i) { int w = (VmW - 28) / 3; return new Rectangle(14 + i * w, 54, w - 6, 24); }

    class VoiceMenuForm : Form
    {
        public VoiceMenuForm()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true;
            Text = "Amit Voice menu"; BackColor = Color.FromArgb(16, 22, 29); Size = new Size(VmW, 200);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x00000080 | 0x00000008; return cp; }   // no focus, tool window, topmost
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Color gold = Color.FromArgb(230, 184, 74), teal = Color.FromArgb(47, 196, 178), purple = Color.FromArgb(180, 140, 242);
            Color mute = Color.FromArgb(141, 153, 168), txt = Color.FromArgb(232, 237, 242);
            g.Clear(BackColor);
            using (Pen pb = new Pen(gold, 2f)) { g.DrawRectangle(pb, 1, 1, Width - 3, Height - 3); }
            using (Font fT = new Font("Segoe UI Semibold", 11.5f))
            using (Font fS = new Font("Segoe UI", 8.5f))
            using (Font fR = new Font("Segoe UI", 10.5f))
            using (Font fH = new Font("Segoe UI Semibold", 8f))
            using (Font fTab = new Font("Segoe UI Semibold", 9.5f))
            using (SolidBrush bGold = new SolidBrush(gold))
            using (SolidBrush bMute = new SolidBrush(mute))
            using (SolidBrush bTxt = new SolidBrush(txt))
            using (SolidBrush bSel = new SolidBrush(Color.FromArgb(46, 47, 196, 178)))
            using (Pen pSel = new Pen(teal, 1.5f))
            using (StringFormat sfL = new StringFormat())
            using (StringFormat sfR = new StringFormat())
            {
                sfL.Trimming = StringTrimming.EllipsisCharacter; sfL.FormatFlags = StringFormatFlags.NoWrap;
                sfR.Alignment = StringAlignment.Far; sfR.Trimming = StringTrimming.EllipsisCharacter; sfR.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString("Amit menu", fT, bGold, 14, 8);
                g.DrawString(vmStandalone ? "Voice is off. Choose Voice to talk. Click a tab to switch." : "Click a tab to switch. The wheel scrolls inside the tab. Speaking still works.", fS, bMute, 14, 32);
                for (int ti = 0; ti < 3; ti++)
                {
                    Rectangle tr = VmTabRect(ti); bool on = (ti == vmTab);
                    if (on) g.FillRectangle(bSel, tr);
                    using (Pen pt = new Pen(on ? gold : Color.FromArgb(70, 80, 92), on ? 1.5f : 1f)) { g.DrawRectangle(pt, tr.X, tr.Y, tr.Width, tr.Height); }
                    using (StringFormat sfC = new StringFormat())
                    {
                        sfC.Alignment = StringAlignment.Center; sfC.LineAlignment = StringAlignment.Center;
                        using (SolidBrush bt = new SolidBrush(on ? gold : txt)) { g.DrawString(VmTabNames[ti], fTab, bt, new RectangleF(tr.X, tr.Y, tr.Width, tr.Height), sfC); }
                    }
                }
                if (vmTab == 1 && vmRows.Count == 0) g.DrawString("No mouse sets are set up yet. Open Amit Mouse in the Hub (Communications, then Amit Mouse) to set them up. They will show here, and the wheel will switch between them.", fR, bMute, new RectangleF(16, VmHeadH + 10, Width - 32, 150));
                if (vmTab == 2 && vmRows.Count == 0) g.DrawString("No keyboard sets are set up yet. Open Amit Keyboard in the Hub (Communications, then Amit Keyboard) to set them up. They will show here.", fR, bMute, new RectangleF(16, VmHeadH + 10, Width - 32, 150));
                List<VMRow> rows = vmRows; int top = vmTop; int vis = Math.Min(VmMaxRows, rows.Count);
                for (int i = 0; i < vis; i++)
                {
                    int ri = top + i; if (ri >= rows.Count) break;
                    VMRow r = rows[ri]; int ry = VmHeadH + i * VmRowH;
                    if (r.Header) { g.DrawString(r.Text.ToUpperInvariant(), fH, bMute, 14, ry + 9); continue; }
                    if (r.Item == vmSel)
                    {
                        g.FillRectangle(bSel, 8, ry + 1, Width - 16, VmRowH - 2);
                        g.DrawRectangle(pSel, 8, ry + 1, Width - 17, VmRowH - 3);
                    }
                    Color dc = r.Dot == "h" ? teal : (r.Dot == "m" ? purple : gold);
                    using (SolidBrush bd = new SolidBrush(dc)) { g.FillEllipse(bd, 17, ry + 10, 9, 9); }
                    if (r.Kind == "toggle")
                    {
                        // v1.87 (Ryan chose design A in the preview, 2026-11-08): a real ON/OFF switch you can see is a switch
                        g.DrawString(r.Text, fR, bTxt, new RectangleF(34, ry + 4, Width - 120, 22), sfL);
                        Rectangle sw = new Rectangle(Width - 14 - 58, ry + 3, 58, 22);
                        using (GraphicsPath gp = new GraphicsPath())
                        {
                            gp.AddArc(sw.X, sw.Y, 22, 22, 90, 180); gp.AddArc(sw.Right - 22, sw.Y, 22, 22, 270, 180); gp.CloseFigure();
                            using (SolidBrush bf = new SolidBrush(r.On ? teal : Color.FromArgb(58, 69, 83))) g.FillPath(bf, gp);
                            using (Pen pw = new Pen(r.On ? teal : Color.FromArgb(85, 96, 109), 1.2f)) g.DrawPath(pw, gp);
                        }
                        int kx = r.On ? sw.Right - 20 : sw.X + 4;
                        using (SolidBrush bk = new SolidBrush(r.On ? Color.FromArgb(11, 15, 20) : Color.FromArgb(223, 229, 236))) g.FillEllipse(bk, kx, sw.Y + 4, 14, 14);
                        using (StringFormat sfT = new StringFormat())
                        using (SolidBrush bt2 = new SolidBrush(r.On ? Color.FromArgb(11, 15, 20) : Color.FromArgb(207, 214, 222)))
                        {
                            sfT.LineAlignment = StringAlignment.Center; sfT.Alignment = r.On ? StringAlignment.Near : StringAlignment.Far;
                            g.DrawString(r.On ? "ON" : "OFF", fH, bt2, new RectangleF(r.On ? sw.X + 8 : sw.X, sw.Y, r.On ? 30 : sw.Width - 8, sw.Height), sfT);
                        }
                        continue;
                    }
                    if (r.Kind == "open")
                    {
                        g.DrawString(r.Text, fR, bTxt, new RectangleF(34, ry + 4, Width - 130, 22), sfL);
                        Rectangle bb = new Rectangle(Width - 14 - 74, ry + 3, 74, 22);
                        using (Pen pbtn = new Pen(gold, 1.5f)) g.DrawRectangle(pbtn, bb);
                        using (StringFormat sfB = new StringFormat())
                        {
                            sfB.Alignment = StringAlignment.Center; sfB.LineAlignment = StringAlignment.Center;
                            g.DrawString("Open  >", fH, bGold, new RectangleF(bb.X, bb.Y, bb.Width, bb.Height), sfB);
                        }
                        continue;
                    }
                    if (r.Say.Length == 0) { g.DrawString(r.Text, fR, bTxt, new RectangleF(34, ry + 4, Width - 48, 22), sfL); continue; }   // Mouse tab rows: nothing to say, the text gets the whole row
                    g.DrawString(r.Text, fR, bTxt, new RectangleF(34, ry + 4, 210, 22), sfL);
                    g.DrawString("say: " + r.Say, fS, bMute, new RectangleF(246, ry + 7, Width - 260, 18), sfR);
                }
                g.DrawString("Tabs: click     Wheel: move     Middle or left click: choose     Esc: close", fS, bMute, 14, Height - VmFootH + 9);
            }
        }
    }
    static VoiceMenuForm vmForm;
    static Thread vmThread;
    static readonly ManualResetEvent vmReady = new ManualResetEvent(false);

    static IntPtr vmHandle = IntPtr.Zero;
    // v1.67: is the point really over the Voice menu's own window? Only then may the menu take a click. Everywhere else a click always goes through.
    static bool VoiceMenuWindowAt(int x, int y)
    {
        try
        {
            IntPtr hf = vmHandle;
            if (hf == IntPtr.Zero || !IsWindowVisible(hf)) return false;
            POINT p = new POINT(); p.x = x; p.y = y;
            IntPtr h = WindowFromPoint(p);
            if (h == IntPtr.Zero) return false;
            IntPtr root = GetAncestor(h, 2);   // GA_ROOT
            if (root == IntPtr.Zero) root = h;
            return root == hf;
        }
        catch { return false; }
    }

    static void EnsureVoiceMenuForm()
    {
        EnsureOverlay();   // the live-words box takes the "first window of a hidden process" quirk (see EnsureOverlay) so this one never does
        if (vmThread != null) { vmReady.WaitOne(2000); return; }
        lock (sync)
        {
            if (vmThread != null) return;
            vmThread = new Thread(delegate ()
            {
                try
                {
                    vmForm = new VoiceMenuForm();
                    IntPtr h = vmForm.Handle;
                    vmHandle = h;
                    vmReady.Set();
                    Application.Run();
                }
                catch (Exception ex) { Log("Voice menu window: " + ex.Message); }
            });
            vmThread.IsBackground = true;
            vmThread.SetApartmentState(ApartmentState.STA);
            vmThread.Start();
        }
        vmReady.WaitOne(3000);
    }

    static bool VoiceMenuAction(string a)
    {
        return a == "dictate" || a == "showamit" || a == "openhub" || a == "mobile" || a == "preview" || a == "cancel" || a == "barbutton";
    }

    // everything Voice understands, once each: the built-in commands, the person's Helper bar buttons, the person's own commands
    static void BuildVoiceMenu()
    {
        List<VoiceCand> all = VoiceCands();
        HashSet<string> builtLabels = new HashSet<string>();
        foreach (VoiceCand b in BuiltInCommands()) builtLabels.Add(b.Label);
        List<VoiceCand> bi = new List<VoiceCand>(), bar = new List<VoiceCand>(), mine = new List<VoiceCand>();
        HashSet<string> seen = new HashSet<string>();
        foreach (VoiceCand c in all)
        {
            if (c.Kind == "shortcut" || !VoiceMenuAction(c.Action)) continue;
            string key = c.Action + "|" + c.Label + "|" + c.Text;
            if (!seen.Add(key)) continue;
            if (c.Action == "barbutton") bar.Add(c);
            else if (builtLabels.Contains(c.Label)) bi.Add(c);
            else mine.Add(c);
        }
        // v1.74: Voice is the first choice, Dictate the second, then the rest
        VoiceCand dic = null;
        foreach (VoiceCand b in bi) if (b.Action == "dictate") { dic = b; break; }
        if (dic != null) { bi.Remove(dic); bi.Insert(0, dic); }
        VoiceCand vc = new VoiceCand(); vc.Phrase = "voice"; vc.Action = "voice"; vc.Label = "Voice";
        bi.Insert(0, vc);
        List<VoiceCand> items = new List<VoiceCand>(); List<VMRow> rows = new List<VMRow>();
        AddVoiceMenuGroup(rows, items, "Built in", "b", bi);
        AddVoiceMenuGroup(rows, items, "Your Helper bar buttons", "h", bar);
        AddVoiceMenuGroup(rows, items, "Your own commands", "m", mine);
        vmItems = items; vmRows = rows; vmSel = 0; vmTop = 0;
        vmVoiceItems = items; vmVoiceRows = rows; vmTab = 0;
    }

    // v1.66: the mouse picked a tab. The Voice tab shows the commands; the Mouse and Keyboard tabs show a note until their sets exist.
    static void VoiceMenuSetTab(int tab)
    {
        if (tab < 0 || tab > 2 || tab == vmTab) return;
        vmTab = tab; vmSel = 0; vmTop = 0;
        if (tab == 0) { vmItems = vmVoiceItems; vmRows = vmVoiceRows; }
        else if (tab == 1)
        {
            // v1.86 (Ryan, 2026-11-08): the Mouse tab lists the sets of THE MOUSE THAT OPENED THE MENU; the wheel scrolls, a click or the middle button chooses
            List<VoiceCand> it = new List<VoiceCand>(); List<VMRow> rw = new List<VMRow>(); int sel = 0;
            try { sel = VmBuildMouse(it, rw); } catch (Exception ex) { Log("Mouse tab: " + ex.Message); }
            vmItems = it; vmRows = rw; vmSel = sel;
            int ri = VoiceMenuRowOf(sel), vis = Math.Min(VmMaxRows, rw.Count);
            vmTop = (sel > 0 && ri >= vis) ? ri - vis + 1 : 0;
        }
        else
        {
            // v1.88: the Keyboard tab lists the sets of THE KEYBOARD LAST USED (Windows raw input names it); a click or the middle button chooses
            List<VoiceCand> it = new List<VoiceCand>(); List<VMRow> rw = new List<VMRow>(); int sel = 0;
            try { sel = VmBuildKeyboard(it, rw); } catch (Exception ex) { Log("Keyboard tab: " + ex.Message); }
            vmItems = it; vmRows = rw; vmSel = sel;
            int ri = VoiceMenuRowOf(sel), vis = Math.Min(VmMaxRows, rw.Count);
            vmTop = (sel > 0 && ri >= vis) ? ri - vis + 1 : 0;
        }
        VoiceMenuRepaint();
    }

    // ---- v1.86: the Mouse tab of the Amit menu ----
    static string vmMouseDev = "";   // the mouse that opened the menu (Windows raw input names it with every press); "" = not known
    static void VmCaptureMouse()
    {
        int age = unchecked(Environment.TickCount - msLastTick);
        vmMouseDev = (msLastDev != null && msLastDev.Length > 0 && age < 2500) ? msLastDev : "";   // a press older than about 2.5 seconds is not trusted: the tab asks which mouse
    }
    static void VmAddMouseRow(List<VoiceCand> items, List<VMRow> rows, string text, string cmd, string dot, string kind = "", bool on = false)
    {
        VoiceCand c = new VoiceCand(); c.Label = text; c.Text = cmd; c.Action = "mousetab"; c.Phrase = "";
        VMRow r = new VMRow(); r.Text = text; r.Say = ""; r.Dot = dot; r.Item = items.Count; r.Kind = kind; r.On = on;
        items.Add(c); rows.Add(r);
    }
    static void VmAddHeader(List<VMRow> rows, string text) { VMRow h = new VMRow(); h.Header = true; h.Text = text; rows.Add(h); }
    // fills the Mouse tab; returns the item to select first (the set in use)
    static int VmBuildMouse(List<VoiceCand> items, List<VMRow> rows)
    {
        List<MsDev> all; MsDev d = null; bool master;
        lock (msLock) { all = new List<MsDev>(msDevs); master = msMaster; foreach (MsDev x in all) if (vmMouseDev.Length > 0 && x.key == vmMouseDev) d = x; }
        if (d == null)
        {
            if (vmMouseDev.Length == 0 && all.Count > 0)
            {
                VmAddHeader(rows, "Which mouse opened this menu? Choose one");
                foreach (MsDev x in all) VmAddMouseRow(items, rows, x.name + (x.primary ? " (main mouse)" : ""), "pick|" + x.key, "m");
            }
            else VmAddHeader(rows, vmMouseDev.Length > 0 ? "This mouse is not set up yet" : "No mouse sets are set up yet");
            VmAddMouseRow(items, rows, "Amit Mouse settings in the Hub", "hub", "b", "open");
            return 0;
        }
        VmAddHeader(rows, d.name + (d.primary ? " (main mouse)" : "") + ": choose a set");
        int sel = 0;
        lock (msLock)
        {
            foreach (MsSet s in d.sets)
            {
                bool on = s.id == d.active;
                if (on) sel = items.Count;
                VmAddMouseRow(items, rows, "Set " + s.num + (s.label.Length > 0 ? ": " + s.label : "") + (on ? "   (in use)" : ""), "set|" + d.key + "|" + s.id, on ? "h" : "b");
            }
        }
        VmAddHeader(rows, "This mouse");
        VmAddMouseRow(items, rows, "Mouse sets", "master", "m", "toggle", master);
        VmAddMouseRow(items, rows, "Amit Mouse settings in the Hub", "hub", "b", "open");
        return sel;
    }
    // a choice on the Mouse tab
    static void VmMouseChoose(VoiceCand c)
    {
        string[] p = (c.Text ?? "").Split(new char[] { '|' }, 3);
        if (p[0] == "pick" && p.Length > 1) { vmMouseDev = p[1]; vmTab = 0; VoiceMenuSetTab(1); return; }   // the menu stays open: this only says which mouse
        if (p[0] == "master")   // v1.87: the switch flips and the menu stays open, so the person SEES it change
        {
            MsToggleMaster(false); vmTab = 0; VoiceMenuSetTab(1);
            for (int i = 0; i < vmItems.Count; i++) if (vmItems[i].Text == "master") { vmSel = i; break; }
            VoiceMenuRepaint(); return;
        }
        if (vmStandalone) VoiceMenuClose(false); else VoiceMenuDismiss();   // nothing listening: just close; Voice was listening: it ends with the menu
        if (p[0] == "set" && p.Length > 2)
        {
            MsDev d = MsDevByKey(p[1]);
            if (d != null) { MsSwitchSet(d, p[2]); Log("Amit menu: mouse " + d.name + " switched to a set from the Mouse tab"); }
        }
        else if (p[0] == "master") MsToggleMaster(false);
        else if (p[0] == "hub") ThreadPool.QueueUserWorkItem(delegate { try { OpenHub(); } catch (Exception ex) { Log("Amit menu: " + ex.Message); } });
    }

    // ---- v1.88: the Keyboard tab of the Amit menu ----
    static string vmKbDev = "";   // the keyboard last used (Windows raw input names it with every key); "" = not known
    static void VmCaptureKeyboard()
    {
        int age = unchecked(Environment.TickCount - kbLastTick);
        vmKbDev = (kbLastDev != null && kbLastDev.Length > 0 && age < 120000) ? kbLastDev : "";   // a key older than two minutes is not trusted: the tab asks which keyboard
    }
    static void VmAddKbRow(List<VoiceCand> items, List<VMRow> rows, string text, string cmd, string dot, string kind, bool on)
    {
        VoiceCand c = new VoiceCand(); c.Label = text; c.Text = cmd; c.Action = "kbtab"; c.Phrase = "";
        VMRow r = new VMRow(); r.Text = text; r.Say = ""; r.Dot = dot; r.Item = items.Count; r.Kind = kind; r.On = on;
        items.Add(c); rows.Add(r);
    }
    static int VmBuildKeyboard(List<VoiceCand> items, List<VMRow> rows)
    {
        List<KbDev> all; KbDev d = null; bool master;
        lock (kbLock) { all = new List<KbDev>(kbDevs); master = kbMaster; foreach (KbDev x in all) if (vmKbDev.Length > 0 && x.key == vmKbDev) d = x; }
        if (d == null)
        {
            if (all.Count > 0)
            {
                VmAddHeader(rows, vmKbDev.Length == 0 ? "Which keyboard? Choose one" : "This keyboard is not set up yet. Choose one");
                foreach (KbDev x in all) VmAddKbRow(items, rows, x.name + (x.primary ? " (main keyboard)" : ""), "pick|" + x.key, "m", "", false);
            }
            else VmAddHeader(rows, "No keyboard sets are set up yet");
            VmAddKbRow(items, rows, "Amit Keyboard settings in the Hub", "hub", "b", "open", false);
            return 0;
        }
        VmAddHeader(rows, d.name + (d.primary ? " (main keyboard)" : "") + ": choose a set");
        int sel = 0;
        lock (kbLock)
        {
            foreach (KbSet s in d.sets)
            {
                bool on = s.id == d.active;
                if (on) sel = items.Count;
                VmAddKbRow(items, rows, "Set " + s.num + (s.label.Length > 0 ? ": " + s.label : "") + (on ? "   (in use)" : ""), "set|" + d.key + "|" + s.id, on ? "h" : "b", "", false);
            }
        }
        VmAddHeader(rows, "This computer");
        VmAddKbRow(items, rows, "Keyboard sets", "master", "m", "toggle", master);
        VmAddKbRow(items, rows, "Amit Keyboard settings in the Hub", "hub", "b", "open", false);
        return sel;
    }
    static void VmKbChoose(VoiceCand c)
    {
        string[] p = (c.Text ?? "").Split(new char[] { '|' }, 3);
        if (p[0] == "pick" && p.Length > 1) { vmKbDev = p[1]; vmTab = 0; VoiceMenuSetTab(2); return; }
        if (p[0] == "master")   // the switch flips and the menu stays open, so the person SEES it change
        {
            KbEmergency(!kbMaster); vmTab = 0; VoiceMenuSetTab(2);
            for (int i = 0; i < vmItems.Count; i++) if (vmItems[i].Text == "master") { vmSel = i; break; }
            VoiceMenuRepaint(); return;
        }
        if (vmStandalone) VoiceMenuClose(false); else VoiceMenuDismiss();
        if (p[0] == "set" && p.Length > 2)
        {
            KbDev d = KbDevByKey(p[1]);
            if (d != null) { KbSwitchSet(d, p[2]); Log("Amit menu: keyboard " + d.name + " switched to a set from the Keyboard tab"); }
        }
        else if (p[0] == "hub") ThreadPool.QueueUserWorkItem(delegate { try { OpenHub(); } catch (Exception ex) { Log("Amit menu: " + ex.Message); } });
    }

    // which tab is at this screen point (-1 = none)
    static int VoiceMenuTabHit(int x, int y)
    {
        Rectangle r = vmRect;
        if (!vmOpen || !r.Contains(x, y)) return -1;
        for (int i = 0; i < 3; i++)
        {
            Rectangle t = VmTabRect(i); t.Offset(r.Left, r.Top);
            if (t.Contains(x, y)) return i;
        }
        return -1;
    }

    static void AddVoiceMenuGroup(List<VMRow> rows, List<VoiceCand> items, string title, string dot, List<VoiceCand> list)
    {
        if (list.Count == 0) return;
        VMRow h = new VMRow(); h.Header = true; h.Text = title; rows.Add(h);
        foreach (VoiceCand c in list)
        {
            VMRow r = new VMRow(); r.Text = c.Label; r.Say = c.Phrase; r.Dot = dot; r.Item = items.Count;
            items.Add(c); rows.Add(r);
        }
    }

    static void OpenVoiceMenu(int x, int y)
    {
        try
        {
            long t;
            lock (sync)
            {
                if (state != ST_LISTEN || !voiceMode || voicePhase != 1) { vmOpening = false; return; }
                t = token;
                // the person is choosing now: give them time (the usual short listening window would close Voice under their hand)
                if (capTimer != null) capTimer.Dispose();
                capTimer = new System.Threading.Timer(delegate { VoiceTimeout(t); }, null, 60000, Timeout.Infinite);
            }
            VmCaptureMouse();   // v1.86: the wheel that opened the menu names the mouse
            VmCaptureKeyboard();
            BuildVoiceMenu();
            if (vmItems.Count == 0) { vmOpening = false; return; }
            EnsureVoiceMenuForm();
            int vis = Math.Min(VmMaxRows, vmRows.Count);
            int w = VmW, h = VmHeadH + vis * VmRowH + VmFootH;
            Rectangle wa = Screen.FromPoint(new Point(x, y)).WorkingArea;
            int px = Math.Max(wa.Left + 6, Math.Min(x + 16, wa.Right - w - 6));
            int py = Math.Max(wa.Top + 6, Math.Min(y + 16, wa.Bottom - h - 6));
            vmRect = new Rectangle(px, py, w, h);
            VoiceMenuForm f = vmForm;
            if (f == null || !f.IsHandleCreated) { vmOpening = false; return; }
            vmOpen = true;
            // v1.64: Voice may have ended while the menu was being built: then the menu must not appear at all
            if (!(voiceMode && state == ST_LISTEN)) { VoiceMenuClose(false); return; }
            PostKbd(true);   // watch for Esc while the menu is open
            HideOverlay();
            f.BeginInvoke(new Action(delegate { f.SetBounds(px, py, w, h); f.Show(); f.Invalidate(); }));
            Log("Voice menu: opened with " + vmItems.Count + " choices");
        }
        catch (Exception ex) { Log("Voice menu open: " + ex.Message); vmOpening = false; vmOpen = false; }
    }

    // v1.74: the menu opened by the middle click, with nothing listening. Same window, same tabs; only Voice's own state is left alone.
    // AMIT-MENU: amit-menu
    static void OpenVoiceMenuStandalone(int x, int y)
    {
        try
        {
            lock (sync) { if ((state != ST_IDLE && !MouseFreeDuringDictation()) || vmOpen || vmOpening) return; vmOpening = true; }
            VmCaptureMouse();   // v1.86: remember which mouse opened the menu (the Mouse tab lists THAT mouse's sets)
            VmCaptureKeyboard();
            BuildVoiceMenu();
            EnsureVoiceMenuForm();
            int vis = Math.Min(VmMaxRows, vmRows.Count);
            int w = VmW, h = VmHeadH + vis * VmRowH + VmFootH;
            Rectangle wa = Screen.FromPoint(new Point(x, y)).WorkingArea;
            int px = Math.Max(wa.Left + 6, Math.Min(x + 16, wa.Right - w - 6));
            int py = Math.Max(wa.Top + 6, Math.Min(y + 16, wa.Bottom - h - 6));
            vmRect = new Rectangle(px, py, w, h);
            vmOpenX = x; vmOpenY = y;
            VoiceMenuForm f = vmForm;
            if (f == null || !f.IsHandleCreated) { vmOpening = false; return; }
            vmStandalone = true; vmOpen = true; vmOpening = false;
            PostKbd(true);   // watch for Esc while the menu is open
            f.BeginInvoke(new Action(delegate { f.SetBounds(px, py, w, h); f.Show(); f.Invalidate(); }));
            Log("Amit menu: opened by the middle click, Voice off, " + vmItems.Count + " choices");
        }
        catch (Exception ex) { Log("Amit menu open: " + ex.Message); vmOpening = false; vmOpen = false; vmStandalone = false; }
    }

    static void VoiceMenuClose(bool reshow)
    {
        bool was = vmOpen;
        vmOpen = false; vmOpening = false; vmStandalone = false;
        if (!was) return;
        PostKbd(false);
        try { VoiceMenuForm f = vmForm; if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { f.Hide(); })); } catch { }
        if (reshow && voiceMode) ShowOverlay("Amit is listening");
    }

    static void VoiceMenuRepaint()
    {
        try { VoiceMenuForm f = vmForm; if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { f.Invalidate(); })); } catch { }
    }

    static int VoiceMenuRowOf(int item)
    {
        for (int i = 0; i < vmRows.Count; i++) if (vmRows[i].Item == item) return i;
        return 0;
    }

    static void VoiceMenuMove(int d)
    {
        int n = vmItems.Count; if (n == 0) return;
        vmSel = (vmSel + d + n) % n;
        int ri = VoiceMenuRowOf(vmSel), vis = Math.Min(VmMaxRows, vmRows.Count);
        if (vmSel == 0) vmTop = 0;
        else
        {
            if (ri < vmTop) vmTop = ri;
            if (ri >= vmTop + vis) vmTop = ri - vis + 1;
        }
        VoiceMenuRepaint();
    }

    // which choice is at this screen point (-1 = none)
    static int VoiceMenuHit(int x, int y)
    {
        Rectangle r = vmRect;
        if (!vmOpen || !r.Contains(x, y)) return -1;
        int rel = y - r.Top - VmHeadH; if (rel < 0) return -1;
        int vis = Math.Min(VmMaxRows, vmRows.Count);
        int slot = rel / VmRowH; if (slot >= vis) return -1;
        int row = vmTop + slot; if (row < 0 || row >= vmRows.Count) return -1;
        VMRow vr = vmRows[row];
        return vr.Header ? -1 : vr.Item;
    }

    // a choice made with the mouse: Voice stops listening and that command runs, exactly as if it had been spoken
    static void VoiceMenuChoose(int idx)
    {
        if (idx < 0 || idx >= vmItems.Count) return;
        VoiceCand c = vmItems[idx];
        if (c.Action == "kbtab") { VmKbChoose(c); return; }   // v1.88: a choice on the Keyboard tab
        if (c.Action == "mousetab") { VmMouseChoose(c); return; }   // v1.86: a choice on the Mouse tab is handled here, never run as a spoken command
        if (vmStandalone)   // v1.74: nothing is listening: close the menu and run the choice
        {
            int cx = vmOpenX, cy = vmOpenY;
            VoiceMenuClose(false);
            Log("Amit menu: chose " + c.Label);
            ThreadPool.QueueUserWorkItem(delegate { try { RunVoice(c, "", cx, cy); } catch (Exception ex) { Log("Amit menu: " + ex.Message); } });
            return;
        }
        long t = 0; bool go = false;
        lock (sync) { if (state == ST_LISTEN && voiceMode) { state = ST_FINISH; t = token; go = true; } }
        VoiceMenuClose(false);
        if (!go) return;
        voiceChosen = c;
        Log("Voice menu: chose " + c.Label);
        ThreadPool.QueueUserWorkItem(delegate { EndVoice(t, ""); });
    }

    // v1.68: once the wheel has opened the menu, Voice lives inside the menu. Closing the menu any other way (a click away, Esc) turns Voice off too,
    // quietly: nothing is run and no "did not hear" box shows.
    static volatile bool voiceSilentEnd = false;
    static void VoiceMenuDismiss()
    {
        if (vmStandalone) { VoiceMenuClose(false); Log("Amit menu: closed"); return; }   // v1.74: nothing was listening, so nothing to turn off
        long t = 0; bool go = false;
        lock (sync) { if (state == ST_LISTEN && voiceMode) { state = ST_FINISH; t = token; go = true; } }
        VoiceMenuClose(false);
        if (!go) return;
        voiceSilentEnd = true;
        Log("Voice menu: closed, so Voice was turned off too");
        ThreadPool.QueueUserWorkItem(delegate { EndVoice(t, ""); });
    }

    // the wheel while Voice is listening: opens the menu, then moves through it. Returns true when the turn is used (not passed on).
    static bool VoiceWheel(int delta, int x, int y)
    {
        if (vmOpen) { VoiceMenuMove(delta > 0 ? -1 : 1); return true; }
        if (vmOpening) return true;   // the menu is being built: this wheel tick belongs to it
        // v1.85: while Voice is listening (not dictation, not idle) the wheel opens the menu, so a command can be chosen as well as spoken. With nothing listening the middle click opens it.
        if (state == ST_LISTEN && voiceMode && voicePhase == 1)
        {
            vmOpening = true; int ox = x, oy = y;
            ThreadPool.QueueUserWorkItem(delegate { OpenVoiceMenu(ox, oy); });
            return true;
        }
        return false;
    }

    static void VoiceTimeout(long t)
    {
        lock (sync) { if (state != ST_LISTEN || token != t || !voiceMode) return; state = ST_FINISH; }
        EndVoice(t, "");
    }

    static void VoiceInterim(string text)
    {
        long t;
        lock (sync) { lastInterim = text; t = token; }
        if (text.Length > 0)
        {
            lastSpeech = DateTime.UtcNow;
            // Ryan 2026-11-21: a pause of about 0.8 s after words ends the phrase at once; no waiting for the engine's own slow "final"
            if (voicePauseTimer != null) voicePauseTimer.Dispose();
            // v2.17: words that already match ONE command exactly (or a clear 1/2/yes/no answer) run after only 0.15 s; anything else waits the 0.5 s pause
            int wait = VoiceWait(text);
            voicePauseTimer = new System.Threading.Timer(delegate { VoicePause(t); }, null, wait, Timeout.Infinite);
        }
    }

    const int VoicePauseMs = 500;
    const int VoiceExactMs = 150;
    const int VoicePartMs = 1500;   // 3.31: only the START of a longer name has been heard ("music" of "Music Messianic"): give the rest time to arrive

    // how long a pause must be, after these words, before Voice acts on them
    static int VoiceWait(string text)
    {
        try
        {
            if (voicePhase == 2) return ParseChoice(text, voiceOptions.Count) >= 0 ? VoiceExactMs : VoicePauseMs;
            if (voicePhase == 3) return ParseChoice(text, 2) >= 0 ? VoiceExactMs : VoicePauseMs;
            if (StartsLongerCommand(text)) return VoicePartMs;
            return ResolveVoice(text).Mode == "run" ? VoiceExactMs : VoicePauseMs;
        }
        catch { return VoicePauseMs; }
    }

    static bool StartsLongerCommand(string heard)
    {
        string n = ApplyFixes(NormPhrase(heard));
        if (n.Length == 0) return false;
        foreach (VoiceCand c in VoiceCands())
            if (c.Phrase.Length > n.Length && c.Phrase.StartsWith(n + " ", StringComparison.Ordinal)) return true;
        return false;
    }
    static System.Threading.Timer voicePauseTimer;
    static void VoicePause(long t)
    {
        string txt;
        lock (sync) { if (state != ST_LISTEN || token != t || !voiceMode) return; state = ST_FINISH; txt = lastInterim; }
        ThreadPool.QueueUserWorkItem(delegate { EndVoice(t, txt); });
    }

    static void VoiceFinal(string text)
    {
        long t = 0; bool go = false;
        lock (sync) { if (state == ST_LISTEN && voiceMode) { state = ST_FINISH; t = token; go = true; } }
        if (!go) return;
        ThreadPool.QueueUserWorkItem(delegate { EndVoice(t, text); });
    }

    static void EndVoice(long t, string phrase)
    {
        int phase, x, y;
        VoiceMenuClose(false);   // v1.63: the Voice menu never outlives Voice
        try
        {
            if (voicePauseTimer != null) { voicePauseTimer.Dispose(); voicePauseTimer = null; }
            if (capTimer != null) { capTimer.Dispose(); capTimer = null; }
            if (startSent)
            {
                Command("stop");
                endedEvt.WaitOne(2500);
                startSent = false;
            }
            if (String.IsNullOrEmpty(phrase)) { lock (sync) { phrase = lastInterim; } }
            lock (sync) { lastInterim = ""; }
        }
        catch (Exception ex) { Log("EndVoice: " + ex.Message); }
        phase = voicePhase; x = voiceX; y = voiceY;
        voiceMode = false;
        lock (sync) { if (token == t && state == ST_FINISH) state = ST_IDLE; }
        if (voiceSilentEnd) { voiceSilentEnd = false; voiceChosen = null; HideOverlay(); return; }   // v1.68: closed with the menu: nothing runs, nothing shows
        VoiceCand chosenC = voiceChosen; voiceChosen = null;
        if (chosenC != null)   // v1.63: chosen from the Voice menu with the mouse: run it as if it had been spoken
        {
            try { RunVoice(chosenC, "", x, y); }
            catch (Exception ex3) { Log("Voice: " + ex3.Message); }
            return;
        }
        try { HandleVoicePhrase(phrase == null ? "" : phrase.Trim(), phase, x, y); }
        catch (Exception ex2) { Log("Voice: " + ex2.Message); }
    }

    static string VoiceListText(List<VoiceCand> opts)
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < opts.Count; i++) sb.Append("\n").Append(i + 1).Append("   ").Append(opts[i].Label);
        return sb.ToString();
    }

    static void HandleVoicePhrase(string phrase, int phase, int x, int y)
    {
        Log("Voice: heard \"" + phrase + "\" (phase " + phase + ")");
        if (phase == 2)
        {
            int n = ParseChoice(phrase, voiceOptions.Count);
            if (n > 0) { RunVoice(voiceOptions[n - 1], phrase, x, y); return; }
            ShowOverlay(n == 0 ? "Cancelled" : "Amit did not catch that number\nNothing was run.");
            HideOverlayLater(2200);
            return;
        }
        if (phase == 3)
        {
            int n = ParseChoice(phrase, 2);
            if (n == 1 && voicePending != null) { VoiceCand c = voicePending; voicePending = null; RunVoice(c, phrase, x, y, true); return; }
            voicePending = null;
            ShowOverlay("Cancelled\nNothing was run.");
            HideOverlayLater(2200);
            return;
        }
        if (phrase.Length == 0)
        {
            ShowOverlay("Amit did not hear anything\nPress the key and try again.");
            HideOverlayLater(2600);
            return;
        }
        VoiceResult r = ResolveVoice(phrase);
        if (r.Mode == "run")
        {
            if (r.Chosen.Confirm)
            {
                voicePending = r.Chosen;
                voiceQuestion = "Run " + r.Chosen.Label + "?\n1   Yes\n2   No\nSay the number";
                ShowOverlay(voiceQuestion);
                StartVoiceListen(x, y, 3);
                return;
            }
            RunVoice(r.Chosen, phrase, x, y);
            return;
        }
        if (r.Mode == "pick")
        {
            voiceOptions = r.Options;
            voiceQuestion = "Did you mean" + VoiceListText(r.Options) + "\nSay the number";
            ShowOverlay(voiceQuestion);
            StartVoiceListen(x, y, 2);
            return;
        }
        ShowOverlay("Amit did not catch that\nHeard: " + Tail(phrase) + "\nYou can say: Dictate, Show Amit, Preview, Open the Hub, Cancel, or the name of any button on your bar");
        HideOverlayLater(6000);
    }

    static void RunVoice(VoiceCand c, string heard, int x, int y) { RunVoice(c, heard, x, y, false); }
    static void RunVoice(VoiceCand c, string heard, int x, int y, bool confirmed)
    {
        Log("Voice: running " + c.Action + " (" + c.Label + ")");
        if (c.Kind == "shortcut")
        {
            string txt = c.Text.Length > 90 ? c.Text.Substring(0, 90) + "..." : c.Text;
            ShowOverlay("Shortcut: " + c.Label + "\n" + txt + "\nSending shortcuts to Amit is not connected yet.");
            HideOverlayLater(7000);
            return;
        }
        // Ryan 2026-11-21: "Activating <name>" for half a second, then gone
        if (c.Action != "voice" && c.Action != "cancel") { ShowOverlay("Activating " + c.Label); HideOverlayLater(500); }
        if (c.Action == "dictate") { HideOverlay(); StartDictationFromMenu(x, y); return; }
        if (c.Action == "showamit") { HideOverlay(); StartShowAmit(); return; }
        if (c.Action == "openhub") { OpenHub(); return; }
        if (c.Action == "mobile") { HideOverlay(); StartMobile(); return; }
        if (c.Action == "preview") { ThreadPool.QueueUserWorkItem(delegate { OpenPreviewWindow(); }); return; }
        if (c.Action == "cancel") { ShowOverlay("Cancelled"); HideOverlayLater(500); return; }
        if (c.Action == "barbutton") { RunBarButton(c); return; }
        if (c.Action == "voice") { StartVoiceListen(x, y, 1); return; }
        ShowOverlay(c.Label + "\nThat command is not available on this computer yet.");
        HideOverlayLater(3500);
    }

    // ---------- keys and the mouse: what the person set up in the Hub ----------
    // keys are registered with Windows (RegisterHotKey): nothing is watching the keyboard, so it costs nothing while idle, and Windows
    // refuses a key another program already holds (the warning below, shown in the Hub)
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

    class HotkeyWindow : NativeWindow
    {
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312) { OnHotkey(m.WParam.ToInt32()); return; }
            if (m.Msg == 0x8010) { ReapplyKeys(this.Handle); return; }
            base.WndProc(ref m);
        }
    }
    static HotkeyWindow hotWin;
    static Thread hotThread;
    static readonly List<int> hotIds = new List<int>();
    static readonly Dictionary<int, string> hotActions = new Dictionary<int, string>();
    static int hotNext = 100;

    // "pause", "f9", "scrolllock", "ctrl+alt+v" ... Not allowed: the Windows key, Caps Lock, or a modifier on its own.
    static bool ParseKey(string spec, out uint mods, out uint vk)
    {
        mods = 0; vk = 0;
        if (String.IsNullOrEmpty(spec)) return false;
        string[] parts = spec.ToLowerInvariant().Replace(" ", "").Split('+');
        foreach (string p0 in parts)
        {
            string p = p0;
            if (p == "ctrl" || p == "control") { mods |= 2; continue; }
            if (p == "alt") { mods |= 1; continue; }
            if (p == "shift") { mods |= 4; continue; }
            if (p == "win" || p == "windows" || p == "capslock" || p == "caps") return false;
            if (vk != 0) return false;
            if (p == "pause" || p == "break" || p == "pausebreak") vk = 0x13;
            else if (p == "scrolllock" || p == "scroll") vk = 0x91;
            else if (p == "insert") vk = 0x2D;
            else if (p == "home") vk = 0x24;
            else if (p == "end") vk = 0x23;
            else if (p == "pageup") vk = 0x21;
            else if (p == "pagedown") vk = 0x22;
            else if (p.Length >= 2 && p[0] == 'f')
            {
                int n;
                if (Int32.TryParse(p.Substring(1), out n) && n >= 1 && n <= 24) vk = (uint)(0x70 + n - 1); else return false;
            }
            else if (p.Length == 1 && ((p[0] >= 'a' && p[0] <= 'z') || (p[0] >= '0' && p[0] <= '9'))) vk = (uint)Char.ToUpperInvariant(p[0]);
            else return false;
        }
        return vk != 0;
    }

    static List<string[]> KeyBindings()
    {
        List<string[]> l = new List<string[]>();
        bool hasVoice = false;
        lock (wordsLock)
        {
            foreach (WordRow r in wordRows)
            {
                if (r.Kind != "command" || r.F1 != "key" || r.F6 == "0" || r.Pending == "del") continue;
                string a = r.F3.ToLowerInvariant();
                if (Array.IndexOf(KnownActions, a) < 0) continue;
                l.Add(new string[] { r.F2, a });
                if (a == "voice") hasVoice = true;
            }
        }
        if (!hasVoice) l.Add(new string[] { "pause", "voice" });     // the default way to start Voice (Pause/Break)
        return l;
    }

    static void StartHotkeys()
    {
        if (hotThread != null) return;
        hotThread = new Thread(delegate ()
        {
            try
            {
                hotWin = new HotkeyWindow();
                hotWin.CreateHandle(new CreateParams());
                ReapplyKeys(hotWin.Handle);
                Application.Run();
            }
            catch (Exception ex) { Log("Hotkeys: " + ex.Message); }
        });
        hotThread.IsBackground = true;
        hotThread.SetApartmentState(ApartmentState.STA);
        hotThread.Start();
    }

    static void ReapplyKeys(IntPtr h)
    {
        foreach (int id in hotIds) { try { UnregisterHotKey(h, id); } catch { } }
        hotIds.Clear(); hotActions.Clear();
        StringBuilder warn = new StringBuilder();
        foreach (string[] kb in KeyBindings())
        {
            uint mods, vk;
            if (!ParseKey(kb[0], out mods, out vk)) { warn.Append("The key \"" + kb[0] + "\" cannot be used. "); continue; }
            int id = ++hotNext;
            if (RegisterHotKey(h, id, mods | 0x4000, vk)) { hotIds.Add(id); hotActions[id] = kb[1]; Log("Hotkey registered: " + kb[0] + " -> " + kb[1]); }
            else warn.Append("Windows would not give Amit the key \"" + kb[0] + "\" (another program is using it). ");
        }
        hotkeyWarn = warn.ToString();
        if (hotkeyWarn.Length > 0) Log("Hotkey warning: " + hotkeyWarn);
    }

    static void OnHotkey(int id)
    {
        string a;
        if (!hotActions.TryGetValue(id, out a)) return;
        if (!enabled) return;
        if (KbSuspended()) { Log("Key " + a + " ignored: the Amit Keyboard setup is being edited"); return; }   // 2.10: pressing Pause while setting up the keyboard started Voice over the setup page
        ThreadPool.QueueUserWorkItem(delegate { RunAction(a); });
    }

    static void RunAction(string a)
    {
        POINT p; int x = 0, y = 0;
        if (GetCursorPos(out p)) { x = p.x; y = p.y; }
        Log("Key: " + a);
        if (a == "voice") StartVoice();
        else if (a == "dictate") StartDictationFromMenu(x, y);
        else if (a == "showamit") StartShowAmit();
        else if (a == "openhub") OpenHub();
        else if (a == "preview") OpenPreviewWindow();
        else if (a == "mobile") StartMobile();
        else if (a == "cancel") { HideOverlay(); }
    }

    // after the list changes: the ring's trigger button follows the person's mouse row, and the keys are registered again
    static void ApplyBindings()
    {
        try
        {
            string newButton = null, newVoice = null;
            lock (wordsLock)
            {
                foreach (WordRow r in wordRows)
                {
                    if (r.Kind != "command" || r.F1 != "mouse" || r.F6 == "0" || r.Pending == "del") continue;
                    string b = r.F2.ToLowerInvariant();
                    bool okBtn = (b == "right" || b == "middle" || b == "x1" || b == "x2");
                    if (r.F3.ToLowerInvariant() == "ring" && okBtn) newButton = b;
                    else if (r.F3.ToLowerInvariant() == "voice" && okBtn) newVoice = b;
                    else if (r.F3.Length > 0) Log("Mouse row kept but not applied yet: " + b + " -> " + r.F3);
                }
            }
            voiceButton = (newVoice != null) ? newVoice : "middle";
            if (newButton != null && newButton != button) { button = newButton; SaveSettings(); Log("The ring's mouse button is now " + button + " (from the person's list)"); }
            if (hotWin != null && hotWin.Handle != IntPtr.Zero) PostMessage(hotWin.Handle, 0x8010, IntPtr.Zero, IntPtr.Zero);
        }
        catch (Exception ex) { Log("ApplyBindings: " + ex.Message); }
    }

    // ---------- test helpers (used only from a throwaway process, never by the running helper) ----------
    public static void UseWordsFile(string path) { wordsPathOverride = path; WordsLoad(); }
    public static string VoiceSelfTest(string heard)
    {
        VoiceResult r = ResolveVoice(heard);
        StringBuilder sb = new StringBuilder(r.Mode);
        if (r.Chosen != null) sb.Append(":").Append(r.Chosen.Action).Append(":").Append(r.Chosen.Label);
        foreach (VoiceCand c in r.Options) sb.Append(" [").Append(c.Label).Append(" ").Append(c.Score.ToString("0.00")).Append("]");
        return sb.ToString();
    }
    public static string ChoiceSelfTest(string heard, int max) { return ParseChoice(heard, max).ToString(); }
    public static string MouseSelfTest(string ringBtn, string voiceBtn, int msg, uint md) { string b0 = button, v0 = voiceButton; button = ringBtn; voiceButton = voiceBtn; bool r = IsVoiceDown(msg, md); button = b0; voiceButton = v0; return r.ToString(); }
    public static string BindingsSelfTest() { ApplyBindings(); return button + "|" + voiceButton; }
    public static string RingSelfTest(int cx, int cy, int x, int y) { int c0 = menuCx, c1 = menuCy; bool m0 = menuReady; menuCx = cx; menuCy = cy; menuReady = true; bool r = IsOffRing(x, y); menuCx = c0; menuCy = c1; menuReady = m0; return r.ToString(); }
    public static string KeySelfTest(string spec) { uint m, v; bool ok = ParseKey(spec, out m, out v); return ok ? ("ok mods=" + m + " vk=0x" + v.ToString("X")) : "refused"; }

    static void Log(string s)
    {
        try
        {
            if (logPath == null) return;
            lock (logPath)
            {
                FileInfo fi = new FileInfo(logPath);
                if (fi.Exists && fi.Length > 200000) File.Delete(logPath);
                File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + s + "\r\n");
            }
        }
        catch { }
    }

    // =====================================================================================================
    //  AMIT PAD (v1.94, Ryan and Robin, 2026-11-15): a paired phone, tablet or old computer on the HOME network becomes a pad for this computer.
    //  A small listener (port 8722, private home addresses only) serves the pad page (amit_pad.html) and takes messages from it: move,
    //  absolute move (Direct), left and right click, scroll, zoom (Ctrl held for exactly one wheel step and always released) and a photo
    //  that opens in Show Amit. The bridge itself stays on localhost; only these pad routes face the network, and every one of them needs
    //  the device's own key (the key sits in the QR code made on this computer at /pair, which only this computer can open).
    //  Why a listener of its own: the bridge is bound to localhost and a phone cannot reach it; opening the bridge to the network would
    //  expose every route in it. The route layer is kept apart from the message handling so a secure (https) route can replace it later.
    //  SAFETY: the pad has its OWN on/off switch (1.99; on the pairing page at http://localhost:8722/pair, kept in pad_enabled.txt, ON by default);
    //  it no longer follows Ctrl+Alt+Shift+M or the mouse sets master. No button is ever held down by the pad, so
    //  nothing can be left stuck; messages carry an ID and are never run twice.
    // =====================================================================================================
    static class Pad
    {
        public const int Port = 8722;
        public static volatile bool Enabled = true;
        static System.Net.Sockets.TcpListener lis;
        static string devPath, pageDir, enPath;
        static void SetEnabled(bool on)
        {
            Enabled = on;
            try { File.WriteAllText(enPath, on ? "on" : "off"); } catch { }
            Log("Amit Pad: switched " + (on ? "ON" : "OFF") + " from the pairing page");
        }
        static readonly object devLock = new object();
        static readonly object inLock = new object();
        static List<string[]> devs = new List<string[]>();     // token, name, created
        static Queue<string> seenQ = new Queue<string>();
        static Dictionary<string, bool> seen = new Dictionary<string, bool>();

        public static void Start(string home, string dir)
        {
            devPath = Path.Combine(home, "pad_devices.txt"); pageDir = dir;
            enPath = Path.Combine(home, "pad_enabled.txt");
            try { Enabled = !(File.Exists(enPath) && File.ReadAllText(enPath).Trim() == "off"); } catch { Enabled = true; }   // the pad has its OWN switch, on unless it was switched off here
            LoadDevs();
            try { lis = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Any, Port); lis.Start(); }
            catch (Exception ex) { Log("Amit Pad: could not listen on port " + Port + ": " + ex.Message); lis = null; return; }
            Thread th = new Thread(AcceptLoop); th.IsBackground = true; th.Start();
            Log("Amit Pad: listening on port " + Port + " (" + devs.Count + " paired device(s))");
        }

        static void AcceptLoop()
        {
            while (true)
            {
                System.Net.Sockets.TcpClient c = null;
                try { c = lis.AcceptTcpClient(); } catch { if (lis == null) return; Thread.Sleep(200); continue; }
                System.Net.Sockets.TcpClient cc = c;
                ThreadPool.QueueUserWorkItem(delegate (object o)
                {
                    try { HandleConn(cc); } catch (Exception ex) { Log("Amit Pad: " + ex.Message); }
                    finally { try { cc.Close(); } catch { } }
                });
            }
        }

        // 2.06: KEEP-ALIVE. A phone reuses ONE connection for its many small messages (the mouse sends 20 to 35 a second). Before, every reply
        // closed the connection, so every movement was a new connection, and by its .local name the phone can pay a delay on each new one.
        [ThreadStatic] static bool reqRead;      // this connection's current request was read (so the connection is worth keeping)
        [ThreadStatic] static bool wantClose;    // the phone asked for "Connection: close"
        static int openConns;
        static void HandleConn(System.Net.Sockets.TcpClient c)
        {
            if (Interlocked.Increment(ref openConns) > 40) { Interlocked.Decrement(ref openConns); return; }
            try
            {
                c.NoDelay = true; c.SendTimeout = 8000;
                for (int i = 0; i < 5000; i++)
                {
                    reqRead = false; wantClose = false;
                    c.ReceiveTimeout = i == 0 ? 8000 : 20000;          // a quiet phone connection is dropped after 20 seconds and simply reopens
                    try { Handle(c); }
                    catch (IOException) { if (!reqRead) return; throw; }   // an idle connection timing out or closing is normal, not a fault
                    if (!reqRead || wantClose) return;
                }
            }
            finally { Interlocked.Decrement(ref openConns); }
        }

        static bool IsPrivate(System.Net.IPAddress a)
        {
            if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
            byte[] b = a.GetAddressBytes();
            if (b.Length != 4) return false;
            if (b[0] == 10) return true;
            if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return true;
            if (b[0] == 192 && b[1] == 168) return true;
            if (b[0] == 169 && b[1] == 254) return true;
            return false;
        }

        static int IndexOfHeaderEnd(byte[] b, int n)
        {
            for (int i = 0; i + 3 < n; i++) if (b[i] == 13 && b[i + 1] == 10 && b[i + 2] == 13 && b[i + 3] == 10) return i;
            return -1;
        }

        static void Reply(Stream s, int code, string type, string text)
        {
            byte[] b = Encoding.UTF8.GetBytes(text);
            string st = code == 200 ? "OK" : (code == 401 ? "Unauthorized" : (code == 403 ? "Forbidden" : (code == 404 ? "Not Found" : "Error")));
            string head = "HTTP/1.1 " + code + " " + st + "\r\nContent-Type: " + type + "; charset=utf-8\r\nContent-Length: " + b.Length + "\r\nCache-Control: no-store\r\nConnection: keep-alive\r\nKeep-Alive: timeout=20\r\n\r\n";
            byte[] hb = Encoding.ASCII.GetBytes(head);
            s.Write(hb, 0, hb.Length); s.Write(b, 0, b.Length);
        }

        static void ReplyBytes(Stream s, string type, byte[] b)
        {
            string head = "HTTP/1.1 200 OK\r\nContent-Type: " + type + "\r\nContent-Length: " + b.Length + "\r\nCache-Control: max-age=3600\r\nConnection: keep-alive\r\nKeep-Alive: timeout=20\r\n\r\n";
            byte[] hb = Encoding.ASCII.GetBytes(head);
            s.Write(hb, 0, hb.Length); s.Write(b, 0, b.Length);
        }
        // the Amit Pad's home-screen icon (180 x 180), drawn here so no new file has to be delivered
        static byte[] padIcon;
        static byte[] PadIcon()
        {
            if (padIcon != null) return padIcon;
            try
            {
                using (Bitmap bm = new Bitmap(180, 180))
                using (Graphics g = Graphics.FromImage(bm))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.FromArgb(22, 32, 43));
                    using (Pen pn = new Pen(Color.FromArgb(224, 189, 106), 7)) g.DrawEllipse(pn, 20, 20, 140, 140);
                    using (Font f = new Font("Segoe UI", 70, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (Brush br = new SolidBrush(Color.FromArgb(224, 189, 106)))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                        g.DrawString("A", f, br, new RectangleF(0, 0, 180, 184), sf);
                    }
                    using (MemoryStream ms = new MemoryStream()) { bm.Save(ms, ImageFormat.Png); padIcon = ms.ToArray(); }
                }
            }
            catch (Exception ex) { Log("Amit Pad: could not draw the icon: " + ex.Message); }
            return padIcon;
        }

        static string Get(Dictionary<string, string> d, string k) { string v; return d.TryGetValue(k, out v) ? v : ""; }
        static int GetI(Dictionary<string, string> d, string k, int def) { int v; return int.TryParse(Get(d, k), out v) ? v : def; }

        static Dictionary<string, string> ParseQs(string q)
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            foreach (string part in q.Split('&'))
            {
                if (part.Length == 0) continue;
                int e = part.IndexOf('=');
                string k = e < 0 ? part : part.Substring(0, e), v = e < 0 ? "" : part.Substring(e + 1);
                try { d[Uri.UnescapeDataString(k.Replace('+', ' '))] = Uri.UnescapeDataString(v.Replace('+', ' ')); } catch { }
            }
            return d;
        }

        static void Handle(System.Net.Sockets.TcpClient c)
        {
            System.Net.IPAddress ra = ((System.Net.IPEndPoint)c.Client.RemoteEndPoint).Address;
            bool loop = System.Net.IPAddress.IsLoopback(ra);
            if (!loop && !IsPrivate(ra)) return;                      // only this computer and the home network
            Stream s = c.GetStream();
            byte[] buf = new byte[16384]; int n = 0, hEnd = -1;
            while (hEnd < 0 && n < buf.Length)
            {
                int r = s.Read(buf, n, buf.Length - n); if (r <= 0) return; n += r;
                hEnd = IndexOfHeaderEnd(buf, n);
            }
            if (hEnd < 0) return;
            string[] lines = Encoding.ASCII.GetString(buf, 0, hEnd).Split(new string[] { "\r\n" }, StringSplitOptions.None);
            string[] rl = lines[0].Split(' '); if (rl.Length < 2) return;
            string method = rl[0], target = rl[1];
            Dictionary<string, string> h = new Dictionary<string, string>();
            for (int i = 1; i < lines.Length; i++) { int k = lines[i].IndexOf(':'); if (k > 0) h[lines[i].Substring(0, k).Trim().ToLowerInvariant()] = lines[i].Substring(k + 1).Trim(); }
            reqRead = true; wantClose = h.ContainsKey("connection") && h["connection"].Trim().ToLowerInvariant() == "close";
            int len = 0; if (h.ContainsKey("content-length")) int.TryParse(h["content-length"], out len);
            if (len < 0 || len > 15000000) { Reply(s, 403, "text/plain", "too big"); return; }
            byte[] body = new byte[len]; int have = n - (hEnd + 4); if (have > len) have = len; if (have < 0) have = 0;
            if (have > 0) Array.Copy(buf, hEnd + 4, body, 0, have);
            while (have < len) { int r = s.Read(body, have, len - have); if (r <= 0) return; have += r; }
            string path = target, query = ""; int q = target.IndexOf('?'); if (q >= 0) { path = target.Substring(0, q); query = target.Substring(q + 1); }
            Dictionary<string, string> qs = ParseQs(query);
            bool post = method == "POST";

            if (path == "/pair" || path.StartsWith("/pair/"))
            {
                string host = Get(h, "host").ToLowerInvariant();
                bool hostOk = host.StartsWith("localhost") || host.StartsWith("127.0.0.1");
                if (!loop || !hostOk) { Reply(s, 403, "text/plain", "pairing is only offered on this computer"); return; }
                if (post && !h.ContainsKey("x-amit-pair")) { Reply(s, 403, "text/plain", "refused"); return; }
                if (path == "/pair") { Reply(s, 200, "text/html", PhonesPage()); return; }
                if (path == "/pair/list") { Reply(s, 200, "application/json", DevJson()); return; }
                if (path == "/pair/switch" && post) { SetEnabled(Get(qs, "on") == "1"); Reply(s, 200, "application/json", DevJson()); return; }
                if (path == "/pair/revoke" && post) { RevokeDev(Get(qs, "token")); Reply(s, 200, "application/json", DevJson()); return; }
                Reply(s, 404, "text/plain", "no such page"); return;
            }

            if (path == "/pad-icon.png" && method == "GET") { byte[] ic = PadIcon(); if (ic == null) { Reply(s, 404, "text/plain", "no icon"); return; } ReplyBytes(s, "image/png", ic); return; }   // the home-screen icon: a drawn picture, nothing private, so no key
            if (path == "/hop" && method == "GET") { HopReply(s, Get(qs, "t"), Get(qs, "n"), Get(qs, "i")); return; }   // 2.07: a phone signed in to the same Amit account, at home, opens the pad with a one-time ticket instead of a QR code
            string tok = Get(qs, "k");
            string dev = DeviceName(tok);
            if (dev == null) { Reply(s, 401, "text/html", "<html><head><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Amit Pad</title></head><body style=\"background:#0f151c;color:#e8eef4;font-family:-apple-system,Arial,sans-serif;text-align:center;padding:40px 24px\"><h2 style=\"color:#e0bd6a\">This phone is not connected</h2><p style=\"font-size:18px;line-height:1.5\">Open Amit Mobile on this phone and tap Mouse and Buttons while you are at home.</p><p><a style=\"color:#9fd0ff;font-size:18px\" href=\"https://askamit.org/AmitMobile/AmitMobile.html\">Open Amit Mobile</a></p></body></html>"); return; }
            TouchDev(tok);
            if (path == "/pad.webmanifest" && method == "GET") { Reply(s, 200, "application/manifest+json", "{\"name\":\"Amit Pad\",\"short_name\":\"Amit Pad\",\"start_url\":\"/pad?k=" + tok + "\",\"scope\":\"/\",\"display\":\"standalone\",\"orientation\":\"portrait\",\"background_color\":\"#0f151c\",\"theme_color\":\"#16202b\",\"icons\":[{\"src\":\"/pad-icon.png\",\"sizes\":\"180x180\",\"type\":\"image/png\"}]}"); return; }
            if (path == "/pad" && method == "GET")
            {
                string file = Path.Combine(pageDir, "amit_pad.html");
                if (!File.Exists(file)) { Reply(s, 404, "text/plain", "the pad page is missing from the Helper folder"); return; }
                string html = File.ReadAllText(file, Encoding.UTF8).Replace("__KEY__", tok).Replace("__NAME__", dev.Replace("<", "").Replace("\"", ""));
                Reply(s, 200, "text/html", html); return;
            }
            if (path == "/ping") { Reply(s, 200, "application/json", "{\"ok\":true,\"enabled\":" + (Enabled ? "true" : "false") + ",\"menu\":" + (vmOpen ? "true" : "false") + ",\"ring\":" + (liveOpen ? "true" : "false") + ",\"version\":\"" + Version + "\"}"); return; }
            if (path == "/buttons" && method == "GET") { Reply(s, 200, "application/json", ButtonsJson()); return; }
            if (path == "/m" && post) { Reply(s, 200, "application/json", Messages(Encoding.UTF8.GetString(body), dev)); return; }
            if (path == "/ask" && post) { Reply(s, 200, "application/json", Ask(Encoding.UTF8.GetString(body), dev, tok)); return; }
            if (path == "/askreply" && method == "GET") { Reply(s, 200, "application/json", AskReply(Get(qs, "id"), tok)); return; }
            if (path == "/photo" && post) { Reply(s, 200, "application/json", Photo(body, dev)); return; }
            Reply(s, 404, "text/plain", "no such page");
        }

        // ---------- the home hop (2.07) ----------
        // The phone (Amit Mobile, signed in, on the same home network) got a one-time ticket from the Amit database (hel_make_hop_ticket) and opened
        // /hop?t=<ticket>. Here the ticket is checked with the Amit database using only the PUBLIC key (hel_use_hop_ticket; no secret is needed or
        // kept on this computer): the answer is the account the ticket belongs to. The phone is let in only if that is the account signed in on THIS
        // computer (mobile_owner.txt). Then it is given a pad key like a QR-paired phone and sent on to /pad.
        const string PubKey = "sb_publishable_0pptfPselXI0V9JmnhXgbA_dAGurCiF";
        static string AnonRpc(string fn, string body)
        {
            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
            System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://hleqtjqojksurvkyqixt.supabase.co/rest/v1/rpc/" + fn);
            rq.Method = "POST"; rq.Timeout = 12000; rq.UserAgent = "amit-helper"; rq.Accept = "application/json"; rq.ContentType = "application/json";
            rq.Headers["apikey"] = PubKey;
            byte[] b = Encoding.UTF8.GetBytes(body); rq.ContentLength = b.Length;
            using (Stream rs = rq.GetRequestStream()) rs.Write(b, 0, b.Length);
            using (System.Net.WebResponse r = rq.GetResponse())
            using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
        }
        static void HopReply(Stream s, string ticket, string nm, string pid)
        {
            string why = null, tok = null;
            try
            {
                string own = SbOwner();
                if (!Enabled) why = "The Amit Pad is switched off on your computer.";
                else if (own == null) why = "Nobody is signed in to Amit on your computer.";
                else if (!System.Text.RegularExpressions.Regex.IsMatch(ticket ?? "", "^[0-9a-f]{32}$")) why = "That link is not valid.";
                else
                {
                    string who = AnonRpc("hel_use_hop_ticket", "{\"p_ticket\":\"" + ticket + "\"}").Trim().Trim('"');
                    if (!System.Text.RegularExpressions.Regex.IsMatch(who, "^[0-9a-fA-F-]{36}$")) why = "That link has expired or was already used. Go back to Amit Mobile and tap Mouse and Buttons again.";
                    else if (!string.Equals(who, own, StringComparison.OrdinalIgnoreCase)) why = "This phone is signed in to a different Amit account than your computer.";
                    else tok = AddDevFor(nm, own, pid);
                }
            }
            catch (Exception ex) { Log("Amit Pad: hop failed: " + ex.Message); why = "Your computer could not check the link just now."; }
            if (tok != null)
            {
                byte[] rb = Encoding.ASCII.GetBytes("HTTP/1.1 302 Found\r\nLocation: /pad?k=" + tok + "\r\nContent-Length: 0\r\nCache-Control: no-store\r\nConnection: keep-alive\r\nKeep-Alive: timeout=20\r\n\r\n");
                s.Write(rb, 0, rb.Length);
                Log("Amit Pad: a phone signed in to this account opened the pad from Amit Mobile");
                return;
            }
            Reply(s, 200, "text/html", "<html><head><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Amit Pad</title></head><body style=\"background:#0f151c;color:#e8eef4;font-family:-apple-system,Arial,sans-serif;text-align:center;padding:40px 24px\"><h2 style=\"color:#e0bd6a\">Could not open the Amit Pad</h2><p style=\"font-size:18px;line-height:1.5\">" + why + "</p><p><a style=\"color:#9fd0ff;font-size:18px\" href=\"https://askamit.org/AmitMobile/AmitMobile.html\">Back to Amit Mobile</a></p></body></html>");
        }

        // ---------- the devices (kept on this computer only, never sent anywhere) ----------
        static void LoadDevs()
        {
            lock (devLock)
            {
                devs.Clear();
                try
                {
                    if (File.Exists(devPath))
                        foreach (string ln in File.ReadAllLines(devPath, Encoding.UTF8)) { string[] p = ln.Split('|'); if (p.Length >= 3 && p[0].Length == 32) devs.Add(new string[] { p[0], p[1], p[2], p.Length >= 4 ? p[3].Trim() : "", p.Length >= 5 ? p[4].Trim() : "", p.Length >= 6 ? p[5].Trim() : "" }); }
                }
                catch { }
            }
        }
        static void SaveDevs()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                foreach (string[] d in devs) sb.Append(d[0] + "|" + d[1] + "|" + d[2] + "|" + d[3] + "|" + d[4] + "|" + d[5] + "\r\n");
                File.WriteAllText(devPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex) { Log("Amit Pad: could not save the device list: " + ex.Message); }
        }
        static string DeviceName(string tok)
        {
            if (tok == null || tok.Length != 32) return null;
            lock (devLock) { foreach (string[] d in devs) if (d[0] == tok) return d[1]; }
            return null;
        }
        // the account a paired phone belongs to: the person signed in on this computer when it was paired (mobile_owner.txt).
        // A phone paired before 1.99 has none saved, so it uses whoever is signed in now, as before.
        static string DeviceOwner(string tok)
        {
            if (tok != null) lock (devLock) { foreach (string[] d in devs) if (d[0] == tok && System.Text.RegularExpressions.Regex.IsMatch(d[3], "^[0-9a-fA-F-]{36}$")) return d[3]; }
            return SbOwner();
        }
        // 2.08: a phone signed in to the same account (the home hop) is found again by its OWN id, so two phones never share a record and a phone can change its name;
        // a phone with no id is found by name, as before. A phone not found is added. nobody is signed in = the hop is refused before this is reached.
        static string AddDevFor(string name, string own, string pid)
        {
            name = (name ?? "").Replace("|", " ").Replace("\r", " ").Replace("\n", " ").Trim();
            bool named = name.Length > 0;
            pid = System.Text.RegularExpressions.Regex.IsMatch(pid ?? "", "^[A-Za-z0-9]{2,16}$") ? pid : "";
            if (name.Length == 0) name = pid.Length > 0 ? "Phone " + pid : "Phone"; if (name.Length > 40) name = name.Substring(0, 40);
            lock (devLock)
            {
                foreach (string[] d in devs)
                {
                    if (!string.Equals(d[3], own, StringComparison.OrdinalIgnoreCase)) continue;
                    bool same = pid.Length > 0 ? (d[4] == pid || (d[4].Length == 0 && d[1] == "Phone " + pid)) : d[1] == name;   // an older record made by this phone before ids were kept is adopted
                    if (!same) continue;
                    bool ch = false;
                    if (pid.Length > 0 && d[4] != pid) { d[4] = pid; ch = true; }
                    if (named && d[1] != name) { d[1] = name; ch = true; }
                    if (ch) SaveDevs();
                    return d[0];
                }
            }
            byte[] tb = new byte[16];
            using (System.Security.Cryptography.RNGCryptoServiceProvider rng = new System.Security.Cryptography.RNGCryptoServiceProvider()) { rng.GetBytes(tb); }
            string tok = BitConverter.ToString(tb).Replace("-", "").ToLowerInvariant();
            lock (devLock) { devs.Add(new string[] { tok, name, DateTime.Now.ToString("yyyy-MM-dd HH:mm"), own, pid, DateTime.Now.ToString("yyyy-MM-dd HH:mm") }); SaveDevs(); }
            Log("Amit Pad: added a phone named " + name);
            return tok;
        }
        // when a phone last used the pad (kept at most every 5 minutes, so the file is not rewritten on every message)
        static void TouchDev(string tok)
        {
            lock (devLock)
            {
                foreach (string[] d in devs)
                {
                    if (d[0] != tok) continue;
                    DateTime last; if (DateTime.TryParse(d[5], out last) && (DateTime.Now - last).TotalMinutes < 5) return;
                    d[5] = DateTime.Now.ToString("yyyy-MM-dd HH:mm"); SaveDevs(); return;
                }
            }
        }
        static void RevokeDev(string tok)
        {
            lock (devLock) { int n = devs.RemoveAll(delegate (string[] d) { return d[0] == tok; }); if (n > 0) { SaveDevs(); Log("Amit Pad: a device was revoked"); } }
        }
        static string JEsc(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\""); }
        // the person's buttons, profile then name, exactly as the bar keeps them (bar_buttons.txt, one "profile TAB name" per line)
        static List<string[]> BarList()
        {
            List<string[]> l = new List<string[]>();
            try
            {
                string f = Path.Combine(Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "", "AmitComputerHealth"), "bar_buttons.txt");
                if (!File.Exists(f)) return l;
                foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
                {
                    string[] a = line.Split(new char[] { '\t' }, 2);
                    if (a.Length == 2 && a[1].Trim().Length > 0) l.Add(new string[] { a[0].Trim(), a[1].Trim() });
                }
            }
            catch { }
            return l;
        }
        static string ButtonsJson()
        {
            StringBuilder sb = new StringBuilder("{\"profiles\":[");
            string cur = null; bool firstP = true, firstB = true;
            foreach (string[] a in BarList())
            {
                if (cur == null || a[0] != cur)
                {
                    if (cur != null) sb.Append("]}");
                    if (!firstP) sb.Append(",");
                    sb.Append("{\"name\":\"" + JEsc(a[0]) + "\",\"buttons\":["); cur = a[0]; firstP = false; firstB = true;
                }
                if (!firstB) sb.Append(",");
                sb.Append("\"" + JEsc(a[1]) + "\""); firstB = false;
            }
            if (cur != null) sb.Append("]}");
            return sb.Append("]}").ToString();
        }
        static string DevJson()
        {
            StringBuilder sb = new StringBuilder("{\"enabled\":" + (Enabled ? "true" : "false") + ",\"signedIn\":" + (SbOwner() != null ? "true" : "false") + ",\"devices\":[");
            lock (devLock) { for (int i = 0; i < devs.Count; i++) { if (i > 0) sb.Append(","); sb.Append("{\"token\":\"" + devs[i][0] + "\",\"name\":\"" + JEsc(devs[i][1]) + "\",\"created\":\"" + JEsc(devs[i][2]) + "\",\"seen\":\"" + JEsc(devs[i][5]) + "\",\"linked\":" + (devs[i][3].Length == 36 ? "true" : "false") + "}"); } }
            return sb.Append("]}").ToString();
        }
        // the phones page (shown in the Hub's Amit Phone tab, this computer only): the list of phones and the pad switch. Nothing is filled in; the page asks /pair/list itself.
        static string PhonesPage()
        {
            string file = Path.Combine(pageDir, "amit_pad_pair.html");
            if (!File.Exists(file)) return "<html><body>The phones page is missing from the Helper folder.</body></html>";
            return File.ReadAllText(file, Encoding.UTF8);
        }

        // ---------- what the messages do ----------
        static INPUT PadMouse(uint flags, int dx, int dy, uint data)
        {
            INPUT i = new INPUT(); i.type = 0;
            i.u.mi.dx = dx; i.u.mi.dy = dy; i.u.mi.dwFlags = flags; i.u.mi.mouseData = data; i.u.mi.dwExtraInfo = MARK;
            return i;
        }
        static INPUT PadKey(ushort vk, bool up)
        {
            INPUT i = new INPUT(); i.type = 1;
            i.u.ki.wVk = vk; i.u.ki.dwFlags = up ? 2u : 0u; i.u.ki.dwExtraInfo = MARK;
            return i;
        }
        static void Send(params INPUT[] a) { SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(INPUT))); }
        static uint Wheel(int n) { return unchecked((uint)(n * 120)); }

        static string Messages(string body, string dev)
        {
            if (!Enabled) return "{\"ok\":false,\"off\":true}";
            int cnt = 0;
            foreach (string line in body.Split('\n'))
            {
                if (cnt++ > 200) break;
                string ln = line.Trim(); if (ln.Length == 0) continue;
                Dictionary<string, string> m = ParseQs(ln);
                string id = Get(m, "i");
                if (id.Length > 0)
                {
                    lock (inLock)
                    {
                        if (seen.ContainsKey(id)) continue;
                        seen[id] = true; seenQ.Enqueue(id);
                        if (seenQ.Count > 2000) seen.Remove(seenQ.Dequeue());
                    }
                }
                try { Apply(m); } catch (Exception ex) { Log("Amit Pad: a message failed: " + ex.Message); }
            }
            return "{\"ok\":true}";
        }

        static void Apply(Dictionary<string, string> m)
        {
            string t = Get(m, "t");
            if (t == "mv") Send(PadMouse(0x0001, GetI(m, "dx", 0), GetI(m, "dy", 0), 0));
            else if (t == "ab")
            {
                int x = Math.Max(0, Math.Min(65535, GetI(m, "x", 0))), y = Math.Max(0, Math.Min(65535, GetI(m, "y", 0)));
                Send(PadMouse(0x0001 | 0x8000, x, y, 0));
            }
            else if (t == "lc")
            {
                // 1.99: with the Aurora ring open, a pad tap chooses what is under the pointer (a pad click carries the Helper's own mark, which the ring's mouse hook ignores)
                POINT cp;
                if (liveOpen && menuReady && GetCursorPos(out cp)) { int hit = LiveHit(cp.x, cp.y); if (hit >= 0) ChooseLive(hit); else CloseMenu("a pad tap away from the ring"); }
                else Send(PadMouse(0x0002, 0, 0, 0), PadMouse(0x0004, 0, 0, 0));
            }
            else if (t == "rc") Send(PadMouse(0x0008, 0, 0, 0), PadMouse(0x0010, 0, 0, 0));
            else if (t == "dc") Send(PadMouse(0x0002, 0, 0, 0), PadMouse(0x0004, 0, 0, 0), PadMouse(0x0002, 0, 0, 0), PadMouse(0x0004, 0, 0, 0));
            else if (t == "menu")
            {
                string mid = Get(m, "id");                                   // only these two Helper menus can be opened from the pad
                if (mid == "amit-menu") { if (vmOpen) VoiceMenuClose(false); else OpenListedMenu(mid); }   // 1.99: the same button closes it again
                else if (mid == "amit-bar") OpenListedMenu(mid);
                else if (mid == "aurora-ring") PadRingToggle();
            }
            else if (t == "run")
            {
                // 1.99: Navigation: press one of the person's own Helper bar buttons by profile and name. Only a button that is on the bar's own list (bar_buttons.txt) can be pressed.
                string pn = Get(m, "p"), bn = Get(m, "n");
                foreach (string[] a in BarList())
                {
                    if (a[0] != pn || a[1] != bn) continue;
                    VoiceCand c = new VoiceCand(); c.Phrase = NormPhrase(bn); c.Action = "barbutton"; c.Text = a[0] + "\t" + a[1]; c.Label = bn;
                    RunBarButton(c, true); Log("Amit Pad: pressed the bar button " + a[1] + " (" + a[0] + ")");
                    break;
                }
            }
            else if (t == "wh") { int n = Math.Max(-60, Math.Min(60, GetI(m, "n", 0))); if (n != 0) Send(PadMouse(0x0800, 0, 0, Wheel(n))); }
            else if (t == "zm")
            {
                int n = Math.Max(-60, Math.Min(60, GetI(m, "n", 0)));
                if (n == 0) return;
                Send(PadKey(0x11, false));                                   // Ctrl down
                try { Send(PadMouse(0x0800, 0, 0, Wheel(n))); }
                finally { Send(PadKey(0x11, true)); }                        // Ctrl up, always
            }
        }

        // ---------- a question for Amit (v1.96): the words go into the same table the Amit Mobile chat uses (amit_mobile_captures, destination
        // 'general'), under THIS computer's owner; the Mobile watcher answers it the way it answers the Amit Mobile chat and the pad page asks for
        // the reply until it arrives. Uses the same local-only key file and mobile_owner.txt as the Mobile ring slice; a computer without them says so.
        static DateTime lastAsk = DateTime.MinValue;
        static string SbOwner()
        {
            try
            {
                string f = Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "", "AmitComputerHealth\\mobile_owner.txt");
                if (!File.Exists(f)) return null;
                string o = File.ReadAllText(f).Trim();
                return System.Text.RegularExpressions.Regex.IsMatch(o, "^[0-9a-fA-F-]{36}$") ? o : null;
            }
            catch { return null; }
        }
        static string SbKey()
        {
            try
            {
                string[] c = new string[] { Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(pageDir)) ?? "", "Database\\supabase_config.md"), Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE") ?? "", "OneDrive\\Documents - onedrive\\Amit\\Database\\supabase_config.md") };
                foreach (string p in c)
                    if (File.Exists(p)) { System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(p), "sb_secret_[A-Za-z0-9_]+"); if (m.Success) return m.Value; }
            }
            catch { }
            return null;
        }
        static string Rest(string method, string pathq, string body, string key)
        {
            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
            System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://hleqtjqojksurvkyqixt.supabase.co/rest/v1/" + pathq);
            rq.Method = method; rq.Timeout = 15000; rq.UserAgent = "supabase-js/2.0"; rq.Accept = "application/json";
            rq.Headers["apikey"] = key; rq.Headers["Authorization"] = "Bearer " + key;
            if (body != null)
            {
                rq.ContentType = "application/json"; rq.Headers["Prefer"] = "return=representation";
                byte[] b = Encoding.UTF8.GetBytes(body); rq.ContentLength = b.Length;
                using (Stream rs = rq.GetRequestStream()) rs.Write(b, 0, b.Length);
            }
            using (System.Net.WebResponse r = rq.GetResponse())
            using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
        }
        static string Ask(string text, string dev, string tok)
        {
            if (!Enabled) return "{\"ok\":false,\"off\":true}";
            text = (text ?? "").Trim();
            if (text.Length == 0) return "{\"ok\":false,\"error\":\"nothing to ask\"}";
            if (text.Length > 2000) text = text.Substring(0, 2000);
            if ((DateTime.Now - lastAsk).TotalSeconds < 3) return "{\"ok\":false,\"error\":\"one question at a time\"}";
            lastAsk = DateTime.Now;
            string owner = DeviceOwner(tok), key = SbKey();
            if (owner == null || key == null) return "{\"ok\":false,\"error\":\"this computer is not connected to your Amit account for the phone yet\"}";
            try
            {
                string resp = Rest("POST", "amit_mobile_captures?select=id", "{\"user_id\":\"" + owner + "\",\"transcript\":" + MsQ(text) + ",\"destination\":\"general\"}", key);
                System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(resp, "\"id\"\\s*:\\s*(\\d+)");
                if (!m.Success) return "{\"ok\":false,\"error\":\"Amit could not save the question\"}";
                Log("Amit Pad: a question from " + dev + " was sent to Amit (row " + m.Groups[1].Value + ")");
                return "{\"ok\":true,\"id\":" + m.Groups[1].Value + "}";
            }
            catch (Exception ex)
            {
                Log("Amit Pad: ask failed: " + ex.Message);
                System.Net.WebException wx = ex as System.Net.WebException;
                if (wx != null && wx.Response != null)
                {
                    try { using (System.IO.StreamReader sr = new System.IO.StreamReader(wx.Response.GetResponseStream())) { if (sr.ReadToEnd().IndexOf("Connect my Claude", StringComparison.OrdinalIgnoreCase) >= 0) return "{\"ok\":false,\"error\":\"You have used your free questions for today. Connect my Claude on your computer to keep asking.\"}"; } }
                    catch (Exception) { }
                }
                return "{\"ok\":false,\"error\":\"Amit could not be reached just now\"}";
            }
        }
        static string AskReply(string id, string tok)
        {
            long n; if (!long.TryParse(id, out n) || n <= 0) return "{\"ok\":false}";
            string owner = DeviceOwner(tok), key = SbKey();
            if (owner == null || key == null) return "{\"ok\":false}";
            try { return "{\"ok\":true,\"rows\":" + Rest("GET", "amit_mobile_captures?id=eq." + n + "&user_id=eq." + owner + "&select=reply", null, key) + "}"; }
            catch (Exception ex) { Log("Amit Pad: reply check failed: " + ex.Message); return "{\"ok\":false}"; }
        }

        static string Photo(byte[] body, string dev)
        {
            if (!Enabled) return "{\"ok\":false,\"off\":true}";
            if (body.Length < 1000 || body[0] != 0xFF || body[1] != 0xD8) return "{\"ok\":false,\"error\":\"not a photo\"}";
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Show Amit");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "phone-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".jpg");
            File.WriteAllBytes(file, body);
            Bitmap bmp;
            using (Bitmap raw = new Bitmap(file)) bmp = new Bitmap(raw);
            Log("Amit Pad: a photo from " + dev + " saved as " + file + " and opened in Show Amit");
            Thread t = new Thread(delegate ()
            {
                try { using (ShowAmitForm ef = new ShowAmitForm(bmp)) { Application.Run(ef); } }
                catch (Exception ex) { Log("Amit Pad: the editor: " + ex.Message); }
            });
            t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
            return "{\"ok\":true}";
        }
    }
}
