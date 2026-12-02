# Amit Helper - Sessions_ToDo.md

Built 2026-11-13 from the old Sessions.md (now in Backups\AmitHelper\Sessions_backup_2026-11-13.md) only (nothing invented). Each item carries the date of the log entry it came from in [brackets]. "(unsure if finished)" means a later entry may have settled it but that was not clear. Open items are numbered so they can be counted. The first Resolved line about Read was added by the 2026-11-15 clean-up (the six Read to-dos it also added, items 64 to 69, were removed again at Ryan's request); 43 dead [hub:] links were removed from the Hub-pursuits section that day (see its note).

## Added 2026-11-26 (Amit Coder session)
- Block a Helper push when the release check fails, and make the check fail if the installer version did not go up. (2026-11-26)

## Added 2026-12-02 (AmitInstall / AmitCoder session)
- FIX - View screen is soft and jerky on a large window (Ryan, 2026-12-02, viewing the accounting computer on his large monitor): (1) SOFT: `amit_cross.cs` caps every picture at `VIEWMAXW = 1280` wide (line 621, was 1600 before 2.68) and saves JPEG at quality 55 (line 977), so a window wider than 1280 stretches the picture (Bilinear, line 1210) and the text is fuzzy. (2) JERKY when the window is large, better when shrunk: likely the viewer's stretching/drawing cost grows with window size (NOT measured). Plan agreed in principle, awaiting Ryan's go: keep the small smooth JPEG while things move; when a screen has been still about a third of a second, capture and send ONE sharp picture (full width up to about 1920; PNG for flat text screens, or JPEG quality about 85 if PNG is too big or slow, to be measured). The receiver already opens any common format (`new Bitmap(stream)`, line 1071), so only the sending side should change. Pictures are never saved to disk (memory only). Not verified: the accounting computer's screen resolution, packet limits for larger pictures, real network speed between the two computers, and what makes the large window jerky. A Helper change: follow HELPER_RELEASE_RULES.md. Workaround meanwhile: shrink the viewer window, or share the other monitor with a different connection.

## Added 2026-12-01 (My Computers: mouse crossing session)
- APP - View screen, inside the same Helper (Ryan, 2026-12-01): the other computer's Helper captures its own whole screen and sends the pictures over the existing encrypted crossing connection; this computer shows them in a window. Ryan's idea to combine it with the crossing: the picture is split per monitor of the other computer, so each of its monitors appears as its own window (or full screen on a real second monitor here), and the mouse crossing then controls it, giving a dual-monitor feel with no display driver. Either computer may watch the other (both are paired); guest codes stay one way, and the watched computer shows an "in use" indicator. Limits to design for: the lock screen, password screen and permission prompts cannot be captured, protected video may come out black; frame rate and network use NOT measured. Dragging this computer's windows onto the other's monitor is a real extra display and is NOT part of this (needs a signed virtual display driver). Not designed or built. (2026-12-01)

- DESIGN - View screen: smoother, then regions and windows (Ryan, 2026-12-01, after View screen 2.67 worked "great, but jerky"). Order: (1) SMOOTHNESS FIRST: keep one connection open instead of a new connection per picture, send only the parts of the picture that changed, measure frame rate and network use (not measured yet). (2) REGIONS: capture a rectangle of a monitor as its own stream and window, so one monitor can be split into several "monitors" (e.g. four websites in four rectangles), each shown separately or sent to a different computer. (3) WINDOWS: share one window instead of a rectangle (a rectangle also shares whatever lands on top of it, such as a notification; a window follows when moved). (4) A red outline around each shared region or window on the sharing computer, like the red bar. (5) Share one region only, as a privacy feature. Not designed or built; a visual preview first for how the regions are chosen. This is NOT a real extra display (no virtual display driver). (2026-12-01)

- RESEARCH DONE, NOT BUILT - Online mode for My Computers: the same mouse, keyboard, clipboard and View screen over the internet instead of the local network (Ryan, 2026-12-01; researched the same day). PLAN: Supabase is the meeting place only (invites, codes; computers connect to Realtime only while an invite is open); the video and the remote keys travel on the browser's own WebRTC connection between the two Hub pages, the Helper on the controlled computer presses the keys (the crossing's input code is reused); the local-network mode stays for computers side by side. COSTS (assumptions mine: 0.2 to 1.35 GB per hour of screen sharing, about 20% of connections need a relay, 4 hours a month per person): Cloudflare relay $0.05/GB after 1,000 GB free = free at 1 and 100 people, about $30 to $490 a month at 10,000, about $1,550 to $10,750 at 200,000; Twilio relay $0.40/GB is 8 times that. LIMITS: Supabase Realtime Free 200 connections / 100 messages a second, Pro 500 / 500, Team or Pro with no spend cap 10,000 / 2,500; over the limit disconnects, far over can suspend the project; Windows permission prompts and the lock screen cannot be controlled or seen unless a signed service with special rights (we are unsigned). ACCOUNTS, in order: a Cloudflare account and a relay key (Ryan does these himself), a Supabase function that hands out short-lived relay passwords (Amit builds), existing Supabase plan and askamit.org. RISKS: the 20% relay figure is old (2015-16 vendor data); abuse by scammers needs owner approval of every session, short-lived codes, a visible indicator and a log; a native library in the Helper (SIPSorcery) has a conflicting license, possibly non-commercial, so use the browser instead; the Hub must be open on both computers and the sharer picks a screen each time. NOT VERIFIED: Ryan's current Supabase plan, whether Cloudflare asks for a card, code-signing cost, self-hosted relay cost, legal and terms review, a recent measurement of the relay share. WORK, rough guesses: Supabase tables and function (small), the invite/video/control page (medium to large), Helper input routes (small to medium), consent screen, indicator and log (medium), testing across two real networks plus the external-facing testing standard (medium); overall more than the crossing and View screen together. NEXT STEP if approved: a visual preview of the pages, then Ryan creates the Cloudflare account and key. (2026-12-01)

- APP - View screen, next steps after area windows (Ryan, 2026-12-01): (a) SAVED LAYOUTS: remember the dragged areas and the window sizes and places per computer, so one click brings back the same windows; (b) DRAW SEVERAL BOXES IN ONE GO before finishing; (c) SHOW AMIT ON THE WATCHED COMPUTER chooses the areas: reuse Show Amit's own picker on the real screen (its picker must also hand back the box position, and a "share this area" choice passes it to the engine in amit_cross.cs), so the person at that computer decides what is shared; this is also the owner's limit ("only these areas") with a red outline around each shared area, important for guests; (d) CLICKING AND TYPING INSIDE a view window controls the other computer (each window as a real monitor); (e) SHARE A WINDOW instead of a rectangle; (f) a speed/data cap setting so a slow Wi-Fi link is never flooded, and measure CPU use on the watched computer (not measured); (g) show the red bar also while the mouse and keyboard are controlling that computer. Area windows themselves (drag a box on the view window) were built in Helper 2.69. (2026-12-01)

- DESIGN - Button panels from profiles, and profiles that follow the program in front (Ryan, 2026-12-01; idea only, NOT designed or built, preview first because it is visual). (1) PROFILE PANEL: in the Hub (Amit Helper tab, where buttons are made) pick a bar profile and a display; that profile's buttons fill the whole display, big and touch-friendly, always on, so a spare monitor becomes a push-button panel (his example: a Chief Architect profile filling a monitor). A profile IS the page; no separate "pages" editor. The panel window must NEVER take keyboard focus (a non-activating window like the bar), or buttons that send keys (Undo, Copy) would act on the panel, not on the program; the notes say "focus staying on his window after a bar click" was never verified, check that first. The same panel can later be shown on ANOTHER computer through the My Computers pairing (a press travels as a small encrypted message; only pairings that allow control; the owner chooses which buttons may be pressed remotely; guests only that chosen set; the Helper's Voice can say a button's name), and can sit beside a live window (area window, or a part of one of the person's own monitors shown on another monitor, e.g. a stock market or a game; the engine would need a "show my own screen's area" variant). Existing products of this kind: Stream Deck, Touch Portal (not checked). (2) PROFILE FOLLOWS PROGRAM: today the bar's profile is changed only by hand (double-click the bar, choose the profile). Add rules "when this program is in front, use this profile" (match by program name, not title; pick from the running programs, the /api/programs route already lists them), a default profile when no rule matches, a short delay so a quick glance at another window does not flip it, ignore the bar and the panel themselves, a manual choice always wins; the Aurora ring already follows the bar profile (Helper 2.22), so it would follow too. Not checked yet: how the bar switches profiles in AmitBar.cs and whether the Helper can set the profile itself; read the bar code before promising. (2026-12-01)

## Added 2026-12-01 (Show Amit session)
- Show Amit: the SAVED picture sometimes comes out lighter than the screen (white page, thin or pale details blur into the white). Not every time. Ryan will open a session right after it happens, say "read the problem with the white screen" and paste the bad capture; troubleshoot from that capture then. Found so far: the saved file of 2026-12-01 12.44.18 is NOT washed out (pixels 0 to 255, 66% pure white, 24-bit, no transparency), and the save path (amit_whisper.cs RenderComposite) has no step that lightens. Hypothesis, NOT confirmed: `PickAreaBitmap` waits a fixed 220 ms (Thread.Sleep) before CopyFromScreen, so a window still fading or minimizing (the editor on "Capture now", the ring) can leave a pale ghost in the snapshot. Possible fix, not approved: wait until no Show Amit window is visible, with about 0.5 s as a floor; it is a Helper release (HELPER_RELEASE_RULES.md). (2026-12-01)

## A. Releases, installer and install state
- Thin installer: one small install-Amit.exe that carries no Helper inside, fetches the current manifest from the Amit site, checks every fingerprint, installs what is missing and replaces what is old (re-running it is always the fix, and it never goes stale, so it is not rebuilt for each release); keep a small offline fallback and a Repair option; hand it out as a download link (mail services block .exe attachments); look into a code-signing certificate (cost and process NOT verified). (2026-12-01)
1. Helper 1.90 / installer 5.05 (welcome at every sign-in, sensor permission) was logged "NOT PUSHED" on 11-10; the 11-11 entry says installer 5.06 was pushed and the Helper stays 1.90 DONE 2026-11-14: Helper 1.92 and installer 5.07 were pushed (commit 5fef6f5), so 1.90 is included. [2026-11-10, 2026-11-11]
2. New installs have no Node.js or Claude Code, so AmitBooks local receipt processing does not work there until a later prompt is built (Ryan wants the installer to offer it later; the code is kept behind `-WithClaude`). [2026-11-11]
3. The Hub's "did not answer" / "too old" notes do not point to AmitFix (offered, not done). [2026-11-11]
4. The AmitFix page still says the installer is "about 73 MB" (it is about 2 MB since 2026-11-05). [2026-11-11]
5. A code-signing certificate is the real cure for "unknown publisher", the browser hold on downloads, and Smart App Control blocks. Not obtained. [2026-11-11]
6. Not tested: a clean install of installer 4.92 on another computer, Windows 10, browsers other than Edge. [2026-11-08 morning]
7. Not verified: a clean install on a computer that never had Amit. [Current State, 2026-11-08]
8. Idle processor cost of the Helper: baseline with nobody testing still to measure (source 530 KB, host about 260 MB, about 125 ms answers measured once). [Current State, 2026-11-08; 2026-11-08 evening]

## B. Amit Mouse and the Amit menu
9. Other makes of mice not verified (buttons a mouse's own program changes before Windows sees them, e.g. Logitech wheel tilt, cannot be matched to a mouse). [Current State]
10. Not verified live: the secondary mouse's middle button changed to a different action; Act as another mouse button; double-click gestures. [Current State; 2026-11-07 night]
11. Not tested: a wheel set action, a key action and double-click on a mapped button while Voice or dictation is on; middle press with Voice kept alive. [2026-11-08 evening]
12. Keyboards and game controllers for the mouse mechanism: `Per_` tables ready; game controllers not built. [Current State]
13. The Aurora ring and Print are listed as not-by-button-yet (a Helper-side Open delegate for them is not built). [Current State; 2026-11-08 evening]
14. Per-person custom pop-ups in a table: not built. [2026-11-08 evening]
15. A one-click Left-handed preset: idea only (swapping Left/Right per mouse is the new part). [Current State; 2026-11-08 night later]
16. A one-click "make this mouse my main one" offer if the primary mouse dies: proposed, not built. [Current State; 2026-11-08 night last]
17. A safe start (Shift held when the Helper starts leaves all sets off): idea only. [Current State; 2026-11-08 night later]
18. "Make this my main mouse" inside the Amit menu's Mouse tab: left out on purpose (the flag lives in the login; the Hub tab has the button). [2026-11-08 night]
19. Spoken set phrases and voice switching of mouse sets ("mouse <name> set two"): not built. [2026-11-08 night; Current State]
20. Pending preview fix: the Finished button on the Learn tab needs a hover helper (do with the next change to that preview). [2026-11-06 design entry] (unsure if finished)
21. Open: must the mouse voice commands work with no internet? Amit's listening page uses the browser's online recognition; confirm before promising offline voice. [2026-11-06 night architecture]
22. Open: whether a long middle press on the primary mouse should pass through as a normal middle press (it currently does nothing). [2026-11-06 later] (unsure if finished)
23. Known limit: the ring (hold right) and the bar (double right-click) are not paused while the Amit Mouse tab is open. [2026-11-08 late night]
24. Not tested live: the real Hub tab-visibility signal and a real middle press during editing. [2026-11-08 late night]
25. Not tested by a person: the drawn ON/OFF switch and Open button in the real Amit menu; the middle click on both mice after Helper 1.83; Ryan to try the 1.74 middle click. [2026-11-08 night, end of day, 1.74] (unsure if finished: later entries show Ryan testing the menu live)
26. Amit Mouse page v1.20 "Use a saved setup" (Move, Copy, Delete a saved mouse): not yet tried by Ryan on his real mice. [2026-11-09]
27. Hub pursuit for Amit Preview history tables (Pre_History, Pre_Versions) and for the Voice menu Mouse and Keyboard tabs: named as open. [Current State; 2026-11-06 later] (unsure if finished)
28. Button step "Open a menu": pressing a real bar button with this step is not tested live. [2026-11-08 night]
29. The mouse-hook watchdog message "Mouse hook stopped answering ... putting it back" (4 times in two days) was not investigated. [2026-11-10]

## C. Amit Keyboard
30. Not tested: a real second physical keyboard or macro pad, AltGr, dead keys and input methods, key repeat feel, a KVM switch, typing speed with a full secret-code set, the page inside the Hub with a real login save. [2026-11-09 night]
31. Not built on purpose: the spoken command "keyboard NAME set N" and a bar-button step "switch keyboard set". [2026-11-09 night]
32. Offered, "I like it", not confirmed built: adjustable hold time for pairs and a warning when a standard shortcut (Ctrl+C etc.) is given a job. [2026-11-09 preview] (unsure if finished)
33. Real test of Space held + 1 on the main keyboard in a Set 2, and a set up of a macro pad. [2026-11-09 night]

## D. Amit Keyboard: secure messages between people (design only, nothing built)
34. Review the full record `KEYBOARD_SECURE_MESSAGING_DESIGN.md` before any build; a build needs a preview first and a real test with two people. [2026-11-11]
35. Amit's five suggestions (work without the Hub, hide the key not the method, say only what is true to customers, chat page first with local sets loaded once under a PIN, study end-times passages from the original text before writing for others) are NOT yet decided. [2026-11-11]
36. Characters not on a US keyboard (Hebrew, emoji): a fallback is still to settle; English only for now. [2026-11-11]
37. Backup of the local sets for a dead computer: a separate FUTURE build. [2026-11-11]
38. A security design this serious should be reviewed by a professional before customers are told it is secure. [2026-11-11]

## E. Phone / device as a peripheral (idea and Stage 0 only)
39. Requirement: a photo from the phone goes into Pictures\Show Amit and Show Amit pops up with it. Needs a small Helper change (Show Amit has no outside "open this picture" entry point); a Helper release plan must be written and approved first. [2026-11-12]
40. Decided to build option one now (the Amit Mobile app tells whether it is at home and hops to the Helper's home page; internet route stays default); a domain is being obtained for a secure https home route; every plan must include that path. [2026-11-12]
41. Open: the name (Amit Mobile with two routes, or Amit Devices); `.jpg` versus the `.png` named in the root "look" rule; Android untested. [2026-11-12]
42. The Helper must reproduce the touchpad use (relative and absolute moves, wheel, Ctrl-wheel zoom that always releases Ctrl, safeties, master off switch); a screen view must come from the trusted Helper, opt-in, visible, paired, encrypted. [2026-11-12]
43. Confirm direction first: a direct same-Wi-Fi link was cancelled by Ryan on 2026-09-05. [2026-11-11]
71. Amit Pad / Amit Mobile: a LIBRARY of saved content (recipes, how-tos, repair steps, manuals, music files) kept on the computer and served by the Helper over the home Wi-Fi, so any paired phone opens it with NO internet (ask Amit once online, save the answer, use it many times at home); a Library tile on the phone; reading aloud works offline, speaking to it waits for the secure https address. Idea from Ryan: a kitchen phone, a phone in the garage while working on the car; each device could have its own home screen (kitchen = recipes, office = Chief Architect). Not building yet. Context: game plan agreed in outline 2026-11-17 (internet road is the always-works floor, home road preferred when reachable, mouse and saved content home-only, big-tile screens per program profile with a columns setting, Amit Chat in the same app). [2026-11-17, Ryan]
70. Amit Pad: dictate through the phone's microphone, typed at the cursor on the computer. Waits for the secure https home address (a web page can only use the microphone over https; the camera works today because it uses the phone's camera app). Until then a keyboard-microphone "Dictate" tile was discussed, not built. [2026-11-16, Ryan]

## F. Amit welcome and sensor permission (Helper 1.90)
44. Not tested: the silent (switch OFF) path; the first sign-in after a real restart (card open at logon); a fresh computer's first-time permission flow end to end. [2026-11-10]
45. A real spoken dictation test after the rename to "Amit Live (listening)" is still to be done by a person. [2026-11-10]
46. Replacing the listening engine (the one speech page) is a future build; offline whisper.cpp assessed and shelved; not now. [2026-11-10]
47. Open: a split-second flash after Yes in the Windows permission box; the Program Files copy of the reader is made at the one-time OK (a later new reader needs the OK again); a reader already running at start suppresses the question until the next sign-in. [2026-11-10]
48. No menu button yet for the "full welcome at every sign-in" switch. [2026-11-10]
49. The welcome card can hide behind a maximized browser at sign-in: accepted as is. [2026-11-10] (accepted by Robin; kept as a known limit)

## G. Helper bar, button steps and creator
50. "Ask Amit to create this button": plan settled in `Button_Creator_SPEC.md`; 43 Hub pursuits (program AmitHelper); resume about 2026-11-08, stage 1 first; first version on ONE button on Ryan's computer. Only a placeholder exists. [2026-11-01 afternoon] (also: spoken creation of buttons (stage 2) needs the person's own Claude session; until then buttons are made by hand in the Hub [CLAUDE.md 2026-11-14])
51. Not tried by a person: real file-picker window, Test opening a file, pressing a file button; a real audio device switch; the Print choice window, area drag and a real print. [2026-11-01 entries]
52. Hands-on test item (due 2026-11-02) for Open a file, the pickers and Audio setting. [2026-11-01 afternoon]
53. Windows 10/11 differences in the Windows settings pages (Touchpad, Power, Startup apps, Phone) are not labelled yet. [2026-11-01 evening]
54. Known gaps in the bar: an "ask Amit" step opens Ask Amit but does not pass the ready question; the Amit Live tab in the Hub is a placeholder; the rail width setting is ignored by the bar. [2026-11-01 morning] (unsure if finished) (also: CLAUDE.md note that both Hub pages, Amit Live page and Amit Helper page under Communications > Amit Live tab, still had to be made [2026-11-14])
55. Optional migration 036 (open_file as a real step type) is drafted and NOT run. [2026-11-01 afternoon]
56. Bar autostart with Windows is OFF; `install_bar.ps1 -Autostart` only if Ryan approves. [2026-10-31 late night] (unsure if finished)
57. The double-right-click against the Amit Live ring (context menu flash) and the bar fixes of 2026-11-01 after midnight: to be tested by hand. [2026-10-31 late night; 2026-11-01 just after midnight] (unsure if finished)

## H. Amit Preview
59. Nothing creates the "Amit Coder" profile and button on a subscriber's computer yet (installer work). [2026-11-07]
60. Live test of `/api/bar/press` and the verdict printing waited for the Helper restart. [2026-11-07] (unsure if finished)
61. AmitPreview.html named in the six helper file lists: was to do. [2026-11-06 v1.06 and v1.10] (unsure if finished)

## I. Voice
62. Wake phrase ("voice on"): NOT built, not approved. Open decision for Ryan: 1 "Voice on", 2 "Amit voice", 3 both. First step would be a log-only test mode. [To do - Voice, 2026-11-08]

## J. Dictation (Helper 1.77)
63. Ryan once saw words in both the Dictate window and the VS Code box at once; likely a second speech-to-text; not reproduced. The short gap while typing dictation restarts can cost a word. [2026-11-08 morning]

## Resolved (kept so the judgment can be checked)
- Updates waiting for Computer Health recording: fixed in Helper 2.61 (pushed 2026-12-01, commit 80ccffd). The updater pauses the background recording cleanly (/api/tracking-pause, no turned-off marker, uses the tray's monitor-restart marker) and the restarted Helper starts it again by itself; an App Behavior test still makes it wait. Tested live on Ryan's desktop. A computer still on 2.60 or older needs one manual stop first (Computer Health stop, then Update my Helper). [2026-12-01]
- Read, the reading speaker on the Amit Live ring: built, tested, installed and pushed 2026-10-31 (helpers 1.33 to 1.42, bridge 1.12, amit_talk.html 1.04, installer 4.69); the Read entry added to the list of every application (Living Testimony v1.38); the Read notes pushed in commit 053b578. The published helper is now 1.92 and still has Read. [2026-10-31, session 4710fd10-2ff1-4bf9-9cbc-012bab59ede2]
- Mouse tab of the Amit menu follows the mouse that opened it: built and tested in 1.86 and 1.87. [2026-11-08 night]
- Keyboards using the same mechanism as the mice (PLAN, NOT STARTED in Current State): built as Amit Keyboard in 1.88. [2026-11-09 night]
- Mouse in a different USB port: tested, accepted as it is, no "Is this your mouse?" feature planned. [Current State]
- "Run a Helper button", Switch set, keys, hold and drag actions: verified live on Ryan's mice. [2026-11-07 night]
- Hub button editor not knowing the Amit Preview steps: fixed in Helper 1.70 / Hub v8.69. [2026-11-07]
- The Helper release written rule, hook and check: done. [2026-11-07]
- Dictation losing words when focus leaves a text box: fixed in 1.76/1.77, tested live. [2026-11-08 morning]
- Helper bar icons off-center: fixed in 1.75. [2026-11-08 later]
- Middle button hard-wired: replaced by the one standard button Settings > Amit menu in 1.83. [2026-11-08 end of day]
- Voice menu Esc to close: done in 1.64. [2026-11-06 later]
- Hub tab, bar sync, icons to the bar, tables (migration 035): built, pushed, installed. [2026-11-01]
- Installer wrongly asking about a Claude account / installing Node.js: removed in 5.06. [2026-11-11]
- Wake card's ticking lines being timed: now real checks. [2026-11-10]
- Left-click lockout on non-primary mice: fixed in 1.79 / page v1.08. [2026-11-08 later]
- Two mouse-attribution questions: answered, closed. [2026-11-06 night]

## FROM CLAUDE.md (captured 2026-11-14)

### Release and rename
- Full rename of titles and logs waits for one planned release (window-title lookups must accept both the old and new titles).
- Push with the next release: living_testimony_apps.json and the Living Testimony page v1.53 (copy both to the repo and push together).
- Next normal Helper release carries the 101 word changes (bump the version then); installer must be run again on a computer for the tray title and shortcut to change.

### Hub and bar
- Open question: the Helper holds no login, so a bar change reaches it only when an Amit page is open; limited read-only access for the helper is a later decision.
- Before adding anything to the Helper: say which program it belongs to, how many bytes it adds, and what RAM it costs (separation rule).

## FROM THE HUB PURSUITS (added 2026-11-14; nothing was changed in the Hub)

NOTE 2026-11-15 (clean-up): the 43 button-creator pursuits listed under this heading carried [hub:id] links when they were copied here on 2026-11-14. A lookup on 2026-11-15 found none of those ids in the Hub (the Hub now holds no open AmitHelper pursuits, only seven finished records; six Read pursuits that the clean-up added the same day were removed again at Ryan's request). The links were removed so none points at nothing; the list below is now the only record of these items. They come back into the Hub only when Ryan says "initialize pursuits" in this folder. This section is not counted in the numbered items.

### Top-level pursuits
- APP - A button can carry a sealed code packet that installs and runs on the computer (stage 1, proved with one button for Ryan) [due 2026-11-08] [P1] [starred] - Full plan: AmitHelper\Button_Creator_SPEC.md. Merged ideas from six AIs: AmitHelper\Ideas_Merged.md (raw: Ideas_Captured.md). Stage 1 = the machinery. The code is never shown or editable; (stage 1 of the umbrella item 50) (stage 2 of the umbrella item 50)
- APP - Ask Amit to create this button: the person speaks, Amit builds and seals the packet (stage 2) [due 2026-11-15] [P1] [starred] - Full plan: AmitHelper\Button_Creator_SPEC.md. Merged ideas from six AIs: AmitHelper\Ideas_Merged.md (raw: Ideas_Captured.md). Stage 2 = the creation chat in the existing Ask Amit.
- APP - Other people can create buttons: a hosted stamping service and access to Ask Amit (stage 3) [due 2026-11-22] [P2] - Full plan: AmitHelper\Button_Creator_SPEC.md. Merged ideas from six AIs: AmitHelper\Ideas_Merged.md (raw: Ideas_Captured.md). The secret stamp cannot live on other people computers; real cost and care. Decide how others reach Ask Amit.
- DESIGN - An icon library from open licenses that the bar can draw (stage 4a) [due 2026-11-29] [P3] - Full plan: AmitHelper\Button_Creator_SPEC.md. Merged ideas from six AIs: AmitHelper\Ideas_Merged.md (raw: Ideas_Captured.md). Today the Hub icons are emoji and the bar draws them in one color.
- APP - Building blocks from the six AI lists, easy dropdown ones first (stage 4b) [due 2026-11-29] [P2] - Full plan: AmitHelper\Button_Creator_SPEC.md. Merged ideas from six AIs: AmitHelper\Ideas_Merged.md (raw: Ideas_Captured.md).
- SPEC - Mouse: once Voice is on, the middle button menus through the built-in voice commands so mouse and voice work together [due 2026-11-08] [P5] [starred] - Ryan, 2026-11-06. Once Voice is active (single middle click on the primary mouse), the middle scroll button should menu through the built-in (hard-coded) voice commands only, so a person can use the mouse and the voice at the same time.

### Part of: APP - A button can carry a sealed code packet that installs and runs on the computer (stage 1, proved with one button for Ryan)
- WIRE - Helper checks the stamp and the login match before a button code reaches the bar file [due 2026-11-08] [P1] - Public stamp checker ships in the helper; the Hub sends the signed-in id with the bar. Uses the six file lists + a one-time handover (memory reference_helper_file_lists.md).
- WIRE - Bar runs a button code only after the person approves it on this computer (approval tied to a hash of the code) [due 2026-11-08] [P1] - Plain-words summary in the approval dialog; any change asks again; dated backup before anything writes to files.
- APP - Button pop-up gets an Insert packet box and a Test on this computer button; the code is never shown [due 2026-11-08] [P1] - Test asks the helper to run the button (new helper route).
- APP - Stamping software on Ryan computer checks the packet against the never list, then seals it [due 2026-11-08] [P1] - Runs where the Ask Amit watcher runs. Private key in a local-only file, never in GitHub, never in the Hub, never in the helper. The model never stamps.
- WIRE - The helper reports its computer name and id; record which computers approved each button [due 2026-11-08] [P2] - Code is never sent down to a computer that has not approved it.
- APP - First real button works end to end: Ryan spreadsheet (file, tab, date and a second value) [due 2026-11-08] [P1] - Needs from Ryan: where the file is, which tab, what goes in each time. He said "today date and today books": ask what the second value is (a number or text he types?).
- WIRE - Database: add code and recipe columns to hel_buttons (migration written; Ryan runs it by hand) [due 2026-11-08] [P1] - Own rows only already. Include Data API grants in the same migration.

### Part of: APP - Ask Amit to create this button: the person speaks, Amit builds and seals the packet (stage 2)
- TRAINING - Button Builder instructions and the interview question set go into Amit rules [due 2026-11-15] [P1] - Draft and a tryout prompt are in Button_Creator_SPEC.md sections 5 and 9. Publishing rules to the live answering Amit waits for Ryan (see memory project_answering_amit_safety_2026-10-26).
- APP - The checker: never list and size rules run before anything is stamped [due 2026-11-15] [P1] - Never list: deleting or emptying, system or security settings, download and run, passwords or personal data, send/post/buy, admin rights, hiding what it does.
- APP - Changing a button: Amit starts from the recipe and sends a new packet that replaces the old one [due 2026-11-15] [P2] - Chat history is kept.
- WIRE - Amit is handed, with the person consent, the profiles, installed programs, Amit apps and what the helper can do [due 2026-11-15] [P1] - The person is told what is shared. Sources: hl profiles, /api/programs, the Living Testimony list, the step list.
- APP - Use this packet button under Amit message puts the button in the right profile in one click [due 2026-11-15] [P1] - Copy and paste stays as the fallback. The packet carries name, icon, profile, description, recipe, steps or code.
- RESEARCH - Run the interview on Ryan own computer (tryout), then adjust the questions [due 2026-11-08] [P2] - Tell Amit: run the button builder tryout. No stamping in the tryout.
- WIRE - Hub opens Ask Amit in button-creation mode with a safe handoff (the same handoff gives Ask Amit with the prepared question) [due 2026-11-15] [P1] - The Hub Ask Amit takes nothing in the address on purpose. Placeholder button already in the pop-up.

### Part of: APP - Other people can create buttons: a hosted stamping service and access to Ask Amit (stage 3)
- APP - A hosted stamping service [due 2026-11-22] [P2] - No notes in the pursuit; part of: APP - Other people can create buttons: a hosted stamping service and access to Ask Amit (stage 3).
- SPEC - Where the secret stamp lives and who pays for the answers (about 31k input tokens per answer measured earlier) [due 2026-11-22] [P2] - No notes in the pursuit; part of: APP - Other people can create buttons: a hosted stamping service and access to Ask Amit (stage 3).
- SPEC - How other people reach Ask Amit (today it is answered on Ryan computer) [due 2026-11-22] [P2] - No notes in the pursuit; part of: APP - Other people can create buttons: a hosted stamping service and access to Ask Amit (stage 3).

### Part of: DESIGN - An icon library from open licenses that the bar can draw (stage 4a)
- RESEARCH - Check the license of each candidate icon set before using it [due 2026-11-29] [P3] - Lucide, Tabler, Bootstrap Icons, Material Symbols. Also whether the answering Amit can search the web (unchecked; the plan does not depend on it).
- APP - Hub icon picker with search and categories (Amit suggests from the library and says why) [due 2026-11-29] [P3] - No notes in the pursuit; part of: DESIGN - An icon library from open licenses that the bar can draw (stage 4a).
- WIRE - The bar draws library icons (today emoji in one color) [due 2026-11-29] [P3] - No notes in the pursuit; part of: DESIGN - An icon library from open licenses that the bar can draw (stage 4a).

### Part of: APP - Building blocks from the six AI lists, easy dropdown ones first (stage 4b)
- APP - Window control: focus and arrange (3 of 6; Medium-Large) [due 2026-11-29] [P3] - The bar must remember which window an earlier step opened. See Ideas_Merged.md.
- APP - Ready here? column in the button table: ready, needs setup, not installed (3 of 6; Medium) [due 2026-11-29] [P3] - Do not fail silently on a second computer. See Ideas_Merged.md.
- APP - Ready-made button gallery with templates with blanks (6 of 6; Medium) [due 2026-11-29] [P3] - Start with 10 to 15 good buttons; each shows its steps; blanks filled on add. See Ideas_Merged.md.
- APP - Portable resource names bound per computer, like My work folder (2 of 6; Large) [due 2026-11-29] [P3] - See Ideas_Merged.md.
- APP - Email draft: person presses Send (3 of 6; Small-Medium) [due 2026-11-29] [P3] - mailto: with to, subject, body; contacts list. See Ideas_Merged.md.
- APP - Timer or reminder (4 of 6; Medium) [due 2026-11-29] [P3] - The bar keeps running after the steps and notifies. See Ideas_Merged.md.
- APP - Copy a text snippet to the clipboard, with a snippet list (4 of 6; Small-Medium) [due 2026-11-29] [P3] - See Ideas_Merged.md.
- APP - Searchable picker and a search box in the bar (2 of 6; Small-Medium) [due 2026-11-29] [P3] - See Ideas_Merged.md.
- APP - Volume and mute (6 of 6; Medium) [due 2026-11-29] [P3] - New bar code for Windows audio. See Ideas_Merged.md.
- APP - Open a file with a recent-files list and a per-computer binding (6 of 6; Large) [due 2026-11-29] [P3] - BUILT AND LIVE 2026-11-01 (Hub v8.63, helper 1.53 files, bar rebuilt from source). Tested with made-up data and against the live helper (programs 103, recent files 30, bind, Ready check, bar sync ignores a page-supplied path, foreign... (notes say BUILT AND LIVE 2026-11-01; kept here in case it still needs a check)
- RESEARCH - Check whether Do Not Disturb and switching the audio output device are possible at all (2 of 6 each; Large) [due 2026-11-29] [P3] - Source 3 says Windows has no stable public control for Do Not Disturb. See Ideas_Merged.md.
- APP - Search the web: provider and phrase (2 of 6; Small) [due 2026-11-29] [P3] - Two values. Easy build. See Ideas_Merged.md.
- APP - Open a Windows settings page: a dropdown of settings (5 of 6 AIs; Small) [due 2026-11-29] [P3] - Shipped catalog of ms-settings: addresses; new step type; easy build. See Ideas_Merged.md.
- APP - Media control: play, pause, next, previous (3 of 6; Small) [due 2026-11-29] [P3] - The bar sends the standard media keys. Easy build. See Ideas_Merged.md.
- APP - Lock or sleep (2 of 6; Small) [due 2026-11-29] [P3] - Easy build. See Ideas_Merged.md.
- APP - Saved websites by name: bookmarks list or Amit favorites (5 of 6; Medium) [due 2026-11-29] [P3] - New table Hel_Favorites. See Ideas_Merged.md.
- APP - Open a folder by name: Documents, Downloads, Desktop, Pictures, Music, Videos, OneDrive (5 of 6; Medium) [due 2026-11-29] [P3] - Resolved on each computer so it is portable by name; new step type; easy build. See Ideas_Merged.md.

## FROM THE OLD HAND-OFF NOTES (2026-11-14)
- The "Amit PreView" button (profile "Amit Coder") opens an EMPTY previewer and asks nothing. Ryan's real intent: pressing it asks what to preview, from a list; then the previewer says what the page does and writes that to the previewer. Proposed (not approved): a chooser in the previewer's start screen fed by the Hub's own list of apps (`living_testimony_apps.json`), picking one loads the hosted page into the picture and pre-fills the Goal from the app description with no AI; "Ask Amit to write these" builds the request for How it works and Variables. Not built; Ryan: "not right now". [2026-11-07]
- Delete the three "Preview check test" entries in the Amit Preview window's History (Ryan can use "Delete this preview"). [2026-11-07]
- Question for Ryan: the per-button Lock on the Amit Mouse page: per set, or across all sets? The page was built with the lock kept per set; no decision of Ryan's is recorded. [2026-11-06]

## ADDED 2026-11-14 from the newer Sessions.md (now in Backups\AmitHelper\Sessions_backup_2026-11-13.md)
- Release Helper 1.92 / installer 5.07 (prepared, verify script ALL PASS) only on Ryan's word; stage only existing paths, check `git diff --cached --name-only`, then `verify_helper_release.ps1 -Live`. [2026-11-14]
- At the rename release: bump Helper 1.93, dashboard v5.14, Hub v8.79, installer 5.08, and rebuild the tray exe (AmitTracker.cs is changed, exe not rebuilt). [2026-11-14]
- Push the Living Testimony v1.53 and `living_testimony_apps.json` rename with that release. [2026-11-14]
