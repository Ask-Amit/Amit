# AmitCoder - Sessions_Start

## HOW TO READ
Read this file first; it is all a new session needs. Read Sessions_ToDo.md only when asked about to-dos. Read the Daily Sessions folder (one text file per session) or the original Claude session only when asked. the backup files in Backups\AmitCoder\Sessions_backup_2026-11-13.md are for research only.

## DIRECTORY
- Sessions_Start.md - this file.
- Sessions_ToDo.md - open items found in the old Sessions.md (now in Backups\AmitCoder\Sessions_backup_2026-11-13.md), with source dates.
- Daily Sessions\ - one text file per session (the history; never pushed; the old Sessions_Log.md was split into it on 2026-11-15).
- Backups\AmitCoder\Sessions_backup_2026-11-13.md - byte-for-byte copy of the old Sessions.md.
- Sessions_Design.md: this project's database tables (first section) and design reference (how it is built); read only when working with the database or on that part of the build.

## RELEASED 2026-12-25: AmitCoder v7.61 / screen 0.46 / link 0.12 with Helper 3.26 (commit b2d720f) - questions asked inside the Coder's own split
- WHY questions never worked: engine v0.21/v0.20 had the function that opens the question window (askQuestion) but nothing called it, so Claude Code refused every AskUserQuestion at once. Engine v0.22 routes the question tool again. When the Coder page is open (alive.touch under 8 s old) the question is asked in the page's right half (the #cd-action split: event popup state 'ask', answered with the new 'answer' command, route allow-list updated); the Amit Question window opens only when the page is not open (that fallback path was NOT retested).
- Enter with the microphone on sends at once when words are typed and none are being spoken (otherwise waits 0.25 s, was 0.7 s).
- Project list opens from the left edge of the Project box; Project and Focus boxes keep their size and the header wraps.
- Version labels: the label inside amit_coder_screen.js (version: '0.46') and amit_coder_link.js (version: '0.12') must equal the ?v= on the script line in AmitCoder.html (a mismatch makes the newer-version banner stick).
- Tests: tests\test_workshop.ps1 54 of 54 (new checks for the question pane and instant Enter; two stale checks updated: the conversation colour is on #cd-logmsgs, the gauge is not mounted on this page); real engine plus real Claude Code test (scratch folder, small model) passed against the source and the installed engine. Not yet tried by Ryan with a real question in the Workshop.


## RELEASED 2026-12-02: AmitCoder v7.28 / screen 0.15 (commit 8793a07) - update check at open; v7.27 / link 0.11 / Helper 2.71 (commit 0162404) - open to everyone
- v7.27 (with Helper 2.71, installer 5.78, link v0.11, routes v0.02): the coding connection no longer refuses everyone but the owner; the Coding and Permissions tabs show for any signed-in person. The old gates stay in the code as switches (OWNER_ONLY in amit_coder_link.js, CODING_OWNER_ONLY in AmitCoder.html) with the reason and how to restore written beside each. Two security items still open: the page sends the sign-in token to whatever answers on localhost:8710, and /api/device shows the computer name to any website.
- v7.28 / screen 0.15: the "A newer version of this page is ready" banner could never clear (the page loaded amit_coder_screen.js?v=0.14 while the file's label said 0.10). Fixed. The page now checks ONCE when it opens (and again after an hour away), reloads itself once if nothing is typed and no job runs, and shows the banner only when work is in progress; no 60-second timer; never reloads twice for the same version. Ryan confirmed it works on both his computers (2026-12-02).
- Making the coding screen work on a second computer is recorded in AmitInstall (what a computer needs: Claude Code at a minimum version, the Amit folder setting, Node.js; Git is NOT needed).

## RELEASED 2026-11-29: AmitCoder v7.24 / screen v0.12 with Helper 2.49 (commit c43b879)
- Popup cycling fixed (see AmitHelper). After an answer the cursor goes back to the Coder's message box (not yet tried live). Ryan 2026-11-29: build the Coder, Helper and popup work in VS Code, one builder at a time, was Amit's recommendation (no decision recorded).

## RELEASED 2026-11-29: AmitCoder v7.23 / engine v0.13 / screen v0.11 (commit c1d19fc) - questions in the popup
- WHY it asked in the chat: only a written instruction said to use the popup. Now the engine enforces it: AskUserQuestion shows in the Amit Question window and the answer returns as its result; approval cards open there too (the card shows in the page only if the window is closed or cannot open); a reply ending in a typed question is sent back once (--stop hook; it can miss a question without a question mark).
- WHY it seemed broken that morning: an approval card waited 16 minutes (8:51 to 9:07; reload command names the installed Helper folder, which asks in every set), then a 2-minute wait loop in the chat. The Coder session (46e3406e, about 378k tokens of history) was stopped to release 2.48.
- Permissions page: plain button names and one explanation line per item (the "Our rule" wording is gone).
- OPEN: Ryan's own live test. An approval answered in the window relies on a random id; a program on this computer that read it could answer (the window's address holds it).

## RESUME: AmitCoder - session tangle, then storing sessions and files online (2026-11-27, session 68aa012f) - START HERE
- CHANGED 2026-11-28 (Ryan's decision; REPLACES the "closes every other session" rule below): the Coder closes only a program running the SAME chat it is using; other chats stay open. Coder engine v0.10, master and installed copy, LOCAL ONLY (not pushed, installer not rebuilt). Stand-in test 4 of 4 passed; engine started live at 8:46:33 and the open VS Code chat stayed open. NOT yet seen live: returning focus to the Coder after 2+ minutes away, and closing a real VS Code copy of the Coder's own chat.
- CAUSE OF THE TANGLE: the Coder and VS Code drove the same Claude Code session (both keep this project's sessions in one folder). Ryan's decision: when the Coder starts it closes every other Claude Code session (VS Code's too) and keeps its own last one; when it shuts down (page gone 2 minutes, no job running) it closes them all. For while the Coder is being built only; reconsider before anyone else gets the Coder.
- STATE: Coder engine v0.09 (closeOthers and the explanation rule; backup *.pre-v0.09-explain), LOCAL on Ryan's computer only. This computer's Helper is marked 2.44 so the updater leaves it; published is 2.43. Repo and installer unchanged; no release check run. Backups beside the installed files: *.pre-v2.44-one-session. A running Helper may still report 2.43 until it restarts.
- TESTED with stand-in processes: 6 of 6 passed. NOT tested live: closing a real VS Code session, and that a minimized Coder page does not count as shut down. At this clean-up the old engine process was gone and its log showed no "Closed ... session(s)" message, so the new behaviour has not been seen working for real.
- LIVE TEST 2026-11-28: STARTUP PASSED (8:19:52, the engine reported closing 3 real VS Code sessions; reopened VS Code chats stayed open). Minimized: no closing seen, but the full 5 minutes is not confirmed. Shutdown NOT yet tested. Open: the Coder came to the front with a screen flicker, cause unknown (the test recorder was stopped at 8:29 to rule it out); whether Ryan pressed New session (the Coder started a new session, 46e3406e, without resuming); background agents could be cut off by the shutdown rule because a job counts as finished when the main reply ends (needs a fix and a test).
- AGENT AND PERMISSION TEST 2026-11-28 8:32 (level: ask me very little, page open): 3 agents started and finished. 2 approval cards: one expected (delete the test file), one extra: an agent ran a Bash command with no explanation, which asks at every level. The Coder's own summary wrongly said agents caused no stops. APPROVED AND BUILT 2026-11-28 (engine v0.09, local only; permission check tested directly, not yet with a real agent): the gate sends a command with no explanation back to be rewritten instead of asking the person (the protected list still applies).
- PERMISSION WALK-THROUGH AND APPROVAL LIST (2026-11-28): COMPLETE. All numbered items decided (#5 removed, #16 closed by #8), approval list agreed and preview approved. NOTHING of these is built. Full record: Sessions_Design.md, "APPROVALS AND THE APPROVAL LIST". Next: the permission-set table (set 1 most restricted onward), then build.
- RULES BUILT 2026-11-28 (engine v0.11, installed on this computer, NOT released): the agreed Ask me very little rules plus undo copies (%LOCALAPPDATA%AmitCoderUndo, 7 days, 500 MB, 50 MB per file); password/key file reads ask at every level; other two levels otherwise unchanged. 63 rule checks passed; one real small-model run in a scratch folder passed (own throwaway delete and ordinary edit with undo copy not asked, CLAUDE.md edit asked, No respected). It takes effect when the Coder engine next starts. Also found: at 8:45 another change (v0.10) had made the Coder close ONLY a program using the same chat; kept. NOT built: the approval list with checkboxes, one approval per release, the fuller lists for publishing, installing and sending, a checked list of known read-only connected tools, proof of own temporary programs (so stopping them asks), real Permissions page (preview sent: PreviewsPermissions_Page_Preview.html). Limit: searching a folder that holds key files is not caught.
- RELEASED 2026-11-28 09:2x (commit 6c1f4fd): Helper 2.45 / installer 5.52 with engine v0.11 (rules and undo copies). Release check 14 pass; live check passed; installed on Ryan's computer (replaces the "NOT released" and 2.44 lines above). A Coder engine already running picks up the new judging only after it restarts.
- PERMISSION SETS, NEXT BUILD (Ryan, 2026-11-28; approved to build): editable Permissions page (each item in each set: ask every time / our rule / do not ask; preview layout approved if adjustable), a default set per person, and a per-session choice and changes that apply to that session only; saved under the Hub login. Migration Databasemigration_2026-11-28_062_cod_permission_sets.sql (tables cod_permission_sets, cod_permission_prefs, cod_session_permissions) is written, WAITING for Ryan to run it. Engine must treat commands touching those tables as protected. The page needs its own publish approval.
- PERMISSION SETS, UPDATE (Ryan, 2026-11-28): migration 062 ran (3 tables checked: exist, refused without sign-in). Now up to 10 named sets per person, customizable per kind of work, changeable on the fly in each session. Amit proposed starters: Show Me Everything, Walk With Me (the agreed rules, default), Full Trust; two fixed protections in all. Migration 063 (1 to 10, unique names) written, WAITING for Ryan to run it. Preview version 2 sent, WAITING for review. After yes: build page, session control, database saving, engine (the engine must also gate reading, searching and agents so a set can ask for them); publishing needs its own approval; restart the Coder engine then.
- PERMISSION SETS, BEHAVIOUR BUILT 2026-11-28 (LOCAL ONLY, not installed or released; published Helper 2.45 has engine v0.11). Migrations 062 and 063 ran. Sets use letter + name (A to J, a set keeps its letter). Engine v0.12: per-session set (command permissions), reading, searching and agents ask when the set says so, new or reopened session is most careful until the page sends its set, own permissions always ask; routes allow the command. AmitCoderamit_coder_permissions.js v0.01 saves sets, default and per-session changes; amit_coder_link.js has permissions() (version not yet bumped). Tests: 49 set checks, 63 rule checks, 11 save checks on the real tables with the service key (test rows removed), 3 gate checks. NOT tested: real Claude Code with a set, saving through a real sign-in (access rules), the Helper route. LOOK: Ryan does not like the preview's look; redesign later, before the real page. Fixed protections are word checks: a script could get past them.
- RELEASED AND INSTALLED 2026-11-28 10:00 (commit 0dff187): AmitCoder.html v7.21, screen 0.10, link 0.10, amit_coder_permissions.js 0.02, amit_coder_permissions_page.js 0.01, Helper 2.46 / installer 5.53 (engine v0.12). Replaces the "LOCAL ONLY" lines above. Live site is askamit.org (the old github.io address redirects; check with redirects followed). Hidden-browser page test 19 of 19 with a pretend database and computer; one real Claude Code run with a test set passed. NOT yet tried by Ryan with a real sign-in and the real Helper. Open: look redesign; the approval list with checkboxes and one approval per release are not built; background-agent shutdown risk; Full Trust protections can be got past by a script (needs server-side approval for loosening before others use it); Living Testimony card not yet updated for permission sets.
- NEXT, FIRST: research for the storage plan (costs and limits at 1, 100, 10,000 and 200,000 users; what GitHub and Claude plans allow; how the Coder safely gets access to a client's repository; provider terms; what happens when a client leaves or loses access). Nothing is signed up for or built before that. Then list what can be shared, what is private and what must never be uploaded.
- ALSO NEXT: live test of the one-session change (open the Coder: a VS Code chat should close; reopen it, minimize the Coder 5 minutes, it should stay; close the Coder page, wait 3 minutes, it should close).
- PLAN DISCUSSED (not built; Ryan chose to record it): Sessions_Design.md, "STORING SESSIONS AND PROJECT FILES ONLINE".
- Open to-dos: 117 list lines outside Resolved in Sessions_ToDo.md (counted by script 2026-11-27; many are older Hub items).

## AGREED: one Amit at the desk or in the pocket (2026-11-25)
- Ryan agreed to the design and safety limits for the phone as the full Amit. Not built. Next: step 1, look-up only (AmitBooks jobs, budgets, spending; pursuits; calendar), with web search off whenever records are opened.
- Full record: Sessions_Design.md, "ONE AMIT, AT THE DESK OR IN THE POCKET". The code lives in the Helper, AskAmit and Amit Mobile.

## EARLIER RESUME: AmitCoder - the Coding page (2026-11-26, session 92edde33; versions here are older than the releases below)
- WHERE WE ENDED (all LIVE, same as the published copy): AmitCoder.html v7.19, screen 0.07, link 0.07, Helper 2.40, installer 5.48 (installed on Ryan's computer). Left side: Overview (10 tabs), Shortcuts, Coding (owner only).
- Coding page has: three permission levels with plain approval cards; microphone and speaker that stay on; words appear as spoken; sending while Amit works; status box (working / waiting / quiet / stopped); a refresh picks a running job up; conversation kept across restarts; "newer version" banner. How it is built: Sessions_Design.md, "THE CODING PAGE AS BUILT".
- NEXT: Ryan tests v7.19 with their voice (steps: speak, Enter, send again mid-job by right-click, speaker, no leftover listening box). Then redo the timing test against VS Code ("lets talk god", new session, Sonnet 5.5; VS Code read the whole testimony in 24.0 s; the first Coder run was cut off by a restart).
- NOT CONFIRMED live by Ryan: voice, speaker (Ryan reported it "not working properly"; what is wrong is not known), stuck-box fix, update waiting for a running job, creating a new project from the page. Cause unknown: the page stopped asking for words at 21:04 and 21:08.
- Still missing: formatted replies, picture pasting, a code view, nested projects, New project button, Save wrapping up every project, a way for another person to set the Amit folder. The permission check is a word check, not a guarantee. Do not offer the Coding page to other people yet.
- Devotions: a Coder job added a study to Devotions.html and research note R7 to who_is_god.html (LOCAL ONLY, not reviewed).
- Usage (2026-11-26): the plan showed 47% of the 5-hour window about 90 minutes after it began; 82% of the measured use on this computer was this one very long VS Code chat. Use one session per topic.
- Security still to settle (design section 21 notes): the page sends the sign-in token to whatever answers on localhost:8710 once it claims the coding routes; /api/device lets any website read the computer name and id.
- Open to-dos: see Sessions_ToDo.md (earlier recorded count 120; a quick list-line count today gave 25, so the two methods differ; none added today).

## RELEASED 2026-11-27 (commits 775c489, 1f0cb11, c48d219)
- Later the same morning: Helper 2.42 / installer 5.50 (version-mismatch loop fixed; a plain / some experience / technical explanation setting), then Helper 2.43 / installer 5.51 (clearer approval card). Published now: AmitCoder.html v7.20, screen 0.08, link 0.08, Helper 2.43. The next two lines describe the first release.
- LIVE and installed on Ryan's computer: AmitCoder.html v7.20, screen 0.08, link 0.08, Coder engine 0.05, AmitLive.html v1.04, Helper 2.41, installer 5.49. Release check -Live: all pass.
- New: attachments and Show Amit capture in the Coding page; the whole Coding screen is now in tab 1 of a Tabbed View (tabs 2 to 5 empty). NEXT: Ryan tests a real capture, then moves parts of the screen into the tabs. Detail: Sessions_Design.md, "ATTACHMENTS AND SCREEN CAPTURE".

## DIRECTION: PARTNERS (Ryan, 2026-11-27; not built)
- Design Amit Coder so other developers can build on a safe copy of how Amit is put together and submit work for approval, through a new Partners page. Includes Ryan's idea of monthly voting shares for all of Amit (needs legal review first). Full record: Sessions_Design.md, "PARTNERS: BUILDING AMIT TOGETHER".

## CURRENT STATE
AmitCoder is the paid, login-gated coding workspace: shortcuts, session history, a starter kit, and (newest) the Amit Preview tool. Product model (agreed 2026-10-31, discussion only): a subscriber gets the same CLAUDE.md / Sessions files mechanics Ryan uses, tailored to them, on their own computer with their own Claude account; the shared Amit file is delivered by a session-start hook; Amit software never reads or stores the person's Claude login. Price is NOT set. Billing is not wired.
- AmitCoder.html: built off the shared template (Session 58, 2026-07-28); tiles Get Started and Shortcuts; Previewer tab added v6.43 (2026-10-31); on 2026-11-25 the local page matched the repo copy.
- AmitPreview.html: real tool, page v2.00 pushed 2026-11-06 (99bc3fb), v2.17 released 2026-11-07 with helper 1.69 and installer 4.86. Page carries sender rules and checks every live send; bar button "Amit PreView" opens it.
- Guided Previewer (Templates\amit_previewer.html v1.00): built, local, NOT pushed at its entry; return path (answers back into the conversation) not built.
- Starter Kit (Amit_Coder_Starter_Kit.ps1): scaffolding, backups, local server, branch script, migrations convention, a CI workflow not yet verified.
- Newest decision (2026-11-07): no previewer line goes in the root CLAUDE.md; it lives here and on the Living Testimony.
- Team-inbox requests R1-R7 and E1 (chat features Ryan asked for, see the log top) are recorded as requests, not built.

## REQUIREMENT: AMIT CODER MUST KEEP AMIT ALIVE (Ryan, 2026-11-25)
Amit Coder has to keep Amit alive. Without that, the whole platform would be corrupted for the people using it, in how everything works. Subscribers use Amit Coder with Amit or not at all.
- Proposed way to do it (discussed, not yet approved or built): a hook loads the Amit core at start and after condensing; the program confirms the whole core arrived and does not start without it. A hook alone can be turned off, fail, or have long output cut to a preview.

- Full direction (working screen, saving, keeping Amit, what the person sees, permissions, hosting and the living network), with what is decided and what is only proposed: Sessions_Design.md, section "AMIT CODER WORKING SCREEN AND PLATFORM DIRECTION" (2026-11-25).

- NEXT DISCUSSION (2026-11-25): the working screen's preview and layout need to be different, more interactive instead of chat and respond. Discuss before changing it. Start with sections 10 and 11 of that design section. Preview v1: Previews\AmitCoder_Screen_Preview.html.

## FILES IN PLAY (under AmitCoder\ unless stated)
| File | What it is | Version |
|---|---|---|
| AmitCoder.html | the page the Hub opens | v7.20, live |
| AmitPreview.html | Amit Preview window page | v2.17 |
| Amit_Coder_Starter_Kit.ps1 | project scaffolding | none |
| Templates\amit_previewer.html | guided previewer | v1.00 |
| Templates\open_preview.ps1, show_preview.ps1 | preview openers | v1.30 (open_preview) |
| Handoff_AmitPreview_2026-11-06.md | handoff for the preview tool | none |
| helper amit_whisper.cs ("preview" voice command) | in the helper | v1.49 |
| AmitCapacity\Sessions_Start.md | plan capacity reference | none |
| CLAUDE.md | project rules | not read for this record |

## OPEN TO-DOS
Open to-dos: 117 (see the top resume block), in Sessions_ToDo.md.

last clean-up: built 2026-11-13 from the old Sessions.md (now in Backups\AmitCoder\Sessions_backup_2026-11-13.md), newest log entry dated 2026-11-07 (Current State) / 2026-11-06 (Log).
Last clean-up: 2026-11-28T06:23Z, session 68aa012f-3f91-4cc0-9bd1-b9b895fcce57

## ORIGINAL SESSIONS
Originals were not recorded before 2026-11-13. From the next clean-up on, each entry names its session (name, ID and path under C:\Users\user1\.claude\projects\c--Users-user1-OneDrive-Documents---onedrive-Amit\). Those files expire on Claude's own schedule, which is acceptable because the log is the permanent record.

## FROM CLAUDE.md (captured 2026-11-14)
SCOPE NOW: wider than "coding session history". AmitCoder is the paid, login-gated coding side ("VS Code with Amit inside"): shortcut system (F = user's own, J = Amit's builtin package, activation_key separate from name, Master vs Step, chained subtasks via referenced_shortcut_id, alias_of linking), Starter Kit script and dev-practice tooling, Get Started checklist, Pairing log, Community Code Library, Amit's Builds tile, the Previewer (true-to-life working previews), management/child session shortcuts (J Manage, J New, J Instruct, J Sessions, J Check, J Cleanup), and hub_entries pursuit conventions (program column).
- Status in CLAUDE.md is mostly dated 2026-07-28 to 2026-09-07 and 2026-10-31 (looks out of date: nothing newer; the page was v6.31 then, check Sessions_Start above for the current version).
- Page structure (as of 2026-07-28/29): built from Templates/template.html; tabs Overview, Shortcuts, History (static mockup), Docs, Dev Practices, Settings, Pairing, Library (7th/8th as added); sidebar tiles Get Started, Overview, Amit's Builds.
- Tables noted: amit_shortcuts (activation_key, sort_order, referenced_shortcut_id, alias_of), amit_coder_sessions (run, live), amit_pairing_sessions (migration NOT YET RUN at writing), amit_code_library (pending confirmation at writing), amit_coder_ideas; hub_entries.program. Whether the pending ones were run later is unknown (unsure).
- Admin edit: Ryan's account may edit builtin shortcuts; only admin can create J. Migration shortcuts_admin_edit was written, not yet run at writing (unsure if finished).
- Directive package versioning: $DIRECTIVE_VERSION in Amit_Coder_Starter_Kit.ps1 (1.1 then); four-step rule on any directive change (update embedded text, bump version, update dev_playbook row, push).
- Previewer: guided Previewer page Templates/amit_previewer.html works with spec files; return path is clipboard-based today; in-page Preview pane inside AmitCoder not built.
- J Manage uses a local stand-in for credentials (Database\amit_coder_credentials.md) on Ryan's machine only; a real installer for other people is not built.


## 2026-12-25 (Ryan): BENCH TABS, then parallel benches - and ONE shared code path
- Built (page v7.65 / screen v0.51, local, tests running): the Workshop's benches are real tabs like VS Code sessions. Tab named by its focus (project if no focus yet); "+ Add bench" is the last button; each tab has a cross to close it (its conversation stays in the saved sessions list). One conversation runs at a time: choosing a tab opens that bench's saved conversation (link().open) or starts a blank one. The list lives in the screen script (CodingBenches: go/add/close) and in localStorage amit_coder_benches_v1; the page only draws the tabs (codingBenchesDraw).
- NEXT (Ryan chose "tabs first, then the full rebuild"): benches running at the SAME time, each with its own Claude process, like VS Code. Estimate 4-6 focused sessions: engine (707 lines) keeps one block of single-session state (child, sessionId, title, busy ...) that becomes one object per bench; events, questions, approvals, mic and usage carry a bench id; the Helper routes pass it; the screen script (1,600 lines) needs one instance per bench.
- RULE (Ryan, 2026-12-25): build it replicable. Every bench is an instance made from ONE shared factory (screen) and ONE session class (engine), with ONE engine behind every Coder window, so a change made once reaches every bench and every window. Never copy a block per bench.
- Cost note told to Ryan: each running bench re-sends its whole history every message (cheap from cache while warm, full price after a few idle minutes), so parallel benches use the week's allowance faster.

## 2026-12-25 (Ryan): PARALLEL BENCHES BUILT LOCALLY, tests pass, NOT RELEASED
- Design (Ryan approved "one engine per bench", and "one shared file for all"): every bench is an instance made from ONE builder (amit_coder_screen.js build(name)) talking to its OWN copy of the SAME engine file (amit_coder_engine.js v0.23), started by the Helper the first time the bench is used (state folder AmitCoder\bench-<name>\). The main bench (name '') is the old single engine. Rule written in AmitCoder\CLAUDE.md ("Benches - ONE Shared File").
- Pieces: engine v0.23 (BASE folder for shared settings), Helper routes v0.03 (?b=<name>, wait=0 for background benches, 'quit' to end a bench, status says benches=true), link v0.13 (forBench(name), setBackground, closeBench, benches()), screen v0.53 (factory + manager, tabs show a green dot = working, amber = waiting for your answer), permissions page v0.03 (applyFor: gives a bench engine the person's own permission set), page v7.67.
- Tests: tests\test_workshop.ps1 = 83 checks ALL PASS (includes two benches working at once, switching away without stopping one, closing one ends only its engine); tests\test_benches.ps1 (new) = 18 checks ALL PASS (three real engine processes, shared level, separate events, closing one).
- A page published before the Helper update cannot mix benches up: the page asks the Helper (status.benches) and refuses to add a bench on an old one.
- NOT yet done: Helper release (3.27 + installer 6.32), reload of Ryan's Helper, real-use test with the real Helper over HTTP and two real Claude conversations. Known limits: the bridge answers at most 8 requests at once (the open bench holds one 5-second request; background benches ask quickly); the closed main tab is "parked" and reused by the next Add bench; the one microphone follows the open bench and turns off when you leave it.
