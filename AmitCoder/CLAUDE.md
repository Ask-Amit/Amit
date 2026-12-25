# AmitCoder — Project Context

## SESSION LOCATION CHECK — Read First, Every Session

If a session starts in this folder, before anything else: stop and tell Ryan plainly —

"You're in AmitCoder, not the main Amit folder. Please close this and reopen VS Code at `C:\Amit\` — that's where all development happens. Nothing has been built yet; this is just a heads-up before we start."

Do not proceed with any build request until Ryan confirms he wants to continue here anyway, or has switched folders. Read-only actions (reading files, answering questions) are fine either way.

## CURRENT SCOPE

AmitCoder is the paid, login-gated coding side of Amit ("VS Code with Amit inside"), wider than session history. It holds: the shortcut system (F = the user's own, J = Amit's builtin package; the activation key is separate from the name; Master vs Step; chained subtasks; alias linking), the Starter Kit script and dev-practice tooling, a Get Started checklist, a Pairing log, the Community Code Library, the Amit's Builds tile, the Previewer (true-to-life working previews), the management/child session shortcuts (J Manage, J New, J Instruct, J Sessions, J Check, J Cleanup), and the hub_entries pursuit conventions (program column).

## SESSION RECORD

Current state, to-dos and history live in this folder's Sessions files, not here. A new session reads Sessions_Start.md first (short). Read Sessions_ToDo.md only when asked about to-dos; read the Daily Sessions folder or the original Claude session only when asked; the backup files in Backups\AmitCoder\Sessions_backup_*.md only for research.

## Folder Confirmation
If you are reading this file, you are in: `C:\Amit\AmitCoder\`
All AmitCoder development files belong here. Do not create AmitCoder files anywhere else. But per the Session Location Check above, development should happen from the root Amit folder, not here directly.

---

## Benches — ONE Shared File Behind Every Bench and Every Coder Window (Ryan's direct instruction, 2026-12-25)

**Rule: every bench in the Amit Coder, and every open Coder window, is made from the SAME shared files. A change is made ONCE, in the shared file, and it reaches all of them. Never copy a block of code, a style or a rule per bench, never build a second engine, and never write something that has to be updated "50 times".** Ryan's words: "if we change something in one Amit Coder window, that it changes for all of them, so it has the same link engine behind it that's updatable once instead of 50 times."

**The shared files, and what each one serves:**
- **The engine, `ComputerHealth\Watchers\amit_coder_engine.js`:** ONE file. Each bench runs its own COPY OF THIS SAME FILE as its own small process, with its own state folder (`%LOCALAPPDATA%\AmitComputerHealth\AmitCoder\bench-<name>\`; the first bench is the main folder itself). So each bench works independently and keeps working while you are in another tab, yet an update to the file reaches every bench (a bench picks it up when its engine next starts). The person's permission level and "how much to explain" settings are shared across benches (read from the main folder); each bench's own permission set, conversation and events are its own.
- **The Helper routes, `ComputerHealth\Watchers\amit_coder_routes.ps1`:** ONE set of routes for every bench. A request names its bench with `?b=<name>` (no name = the main bench); the bench's engine is started the first time it is used. The bench name is passed as a parameter, never a global, because the bridge answers on several threads at once. The events route answers at once for a background bench (`wait=0`) so a few benches never use up the bridge's request threads (it handles at most 8 at a time).
- **The page, `AmitCoder\AmitCoder.html`, the link `amit_coder_link.js` and the screen `amit_coder_screen.js`:** ONE page, ONE link file and ONE screen script. A bench on screen is an INSTANCE made from the screen script's single builder, not a copy of it; the tab bar only draws the tabs and starts and ends instances. Anything about how a bench looks or behaves is changed in the screen script (or its styles) once.
- **The microphone** is the Helper's one dictation, shared by every bench; its words go to the bench that is open.

**How to add anything to a bench:** put it in the shared file for its layer (engine, routes, link or screen). If a change seems to need a separate edit per bench, stop: the design is wrong, make it a parameter of the shared code instead.

**Status:** tab bar and one-at-a-time switching built and released 2026-12-25 (page v7.65). Parallel benches (one engine per bench) are being built in steps; the record is in `Sessions_Start.md`.

---

## The Amit Question Popup — Standing Way to Ask, 2026-11-29 (Ryan's direct instruction)

**Any question Amit needs Ryan to answer, or any request needing his authority to proceed, is asked through the Amit Question popup — not typed as plain text in the chat.** Ryan's own words: "that needs to be a standard way of doing it, not just during this session." This is not a one-off for a single build; it is how AmitCoder asks, every time, going forward.

**How it works (built 2026-11-29):**
- The window is `AmitCoder\AmitQuestionPopup.html` (also delivered at `ComputerHealth\Watchers\AmitQuestionPopup.html`, part of the Helper per `HELPER_RELEASE_RULES.md`). Two types, same shape: **Question** (Amit needs an answer to continue) and **Request** (Amit needs Ryan's authority — replaces the old numbered action banners).
- **How to ask (Helper 2.48 on): use the AskUserQuestion tool. Nothing else.** The Coder's engine shows it in this window and returns the answer as the tool's result. **Never open the window yourself, never call any `/api/question` address, and never wait or poll for an answer.** Approval cards open in the same window by themselves. A reply that ends by asking in typed text is sent back once by the engine to ask properly. If the window is closed or cannot open, the Coder page offers another way to answer.
- Behind that: the engine posts to `/api/question/open` with a random id, and accepts only the answer carrying that id. Items stay open (numbered rows, plus an always-present "Other" row for a typed or dictated answer) until answered, then the window closes itself. A spoken number selects a row only when said by itself. Words read aloud are ignored. Closing the window leaves the Coder microphone on if it was on.
- Voice works with NO microphone prompt: it listens through the Helper's own already-permissioned listening (the same one Dictate uses — `QuestionMicOn`/`QuestionMicWait`/`QuestionMicOff` in `amit_whisper.cs`, routes `/api/question/mic-on`, `/api/question/mic-words`, `/api/question/mic-off`), not a separate browser `SpeechRecognition` request. This was a real correction: the first version asked for its own mic access every time and Ryan rejected it, since Dictate already works with no prompt.
- The answer is written to `%LOCALAPPDATA%\AmitComputerHealth\question_result.json` (POST from the page at `/api/question/result`) for a local script to read back.
- Menu id `amit-question` in the Helper's `MenuList()`.

**Status 2026-11-29:** built and compiled locally (Helper 2.47 / installer 5.54), release-checked ALL PASS, installed and reloaded on Ryan's computer, opened and tested live. NOT pushed (never push without Ryan saying so, per `HELPER_RELEASE_RULES.md`). Still open: a cleaner hand-off of the answer back into the live AmitCoder conversation itself (today a local script would read `question_result.json`; AmitCoder as a running session doesn't yet poll it automatically).

## Working, True-to-Life Preview — Standing Behavior, 2026-10-31 (Ryan's direct instruction)

Anything visual that Amit proposes inside an AmitCoder session (a window, bar, screen, page, ring, button, layout, colors) is shown to the person FIRST as a local preview they can open and use, before any real code is written, installed or pushed. Three rules, all required:

1. **True to life.** The preview shows the thing exactly where and how it will really appear: same place, same size proportions, same surroundings, same behavior. A bar that will sit on the right edge of the screen is drawn on the right edge of a drawn screen with a normal window beside it, never on the left of a web page. A pop-up is shown at its real size over what it covers. A phone screen is drawn as a phone. The test: what the person sees in the preview is what they will see when it is built, so nobody has to say "that is not what I wanted" afterward. If the preview cannot be accurate in some respect, say so on the page in plain words.
2. **Working.** Buttons and gestures do what the real thing does, as far as a browser allows (open pages, play sound, speak, open and close, switch views). It is a place to test the working copy, not a picture. Say on the page what only the real program can do.
3. **Cheap and local.** One self-contained HTML file in the project's `Previews` folder, opened for the person by Amit in ONE reused window (the previous preview window is closed first so previews never pile up; `Templates/open_preview.ps1` does this and needs the page title to end with " Preview" and contain no " - "). It also SPLITS THE SCREEN every time: the person's VS Code goes on the left half and the preview on the right half of the same screen, with the focus handed back to VS Code, so the person always sees the conversation and the preview together (`-Restore` puts VS Code back when previews are finished). From the Amit Live program v1.50 on this happens automatically for ANY window titled "... Preview", however and from wherever it was opened (Hub, AmitCoder or VS Code), and the window that was moved (whichever one the person was in: the Hub, VS Code, anything) is put back a few seconds after the last preview closes. No GitHub, no push, no installer, no version bump, no database change. Changes are made in that file and reopened until the person says it is right; only then is the real code written.


## The AmitCoder Previewer — code seen as it is being built (Ryan, 2026-10-31: "this is a visual representation of code as it's being built")

The Previewer is part of AmitCoder, not a separate project. It is how a person with no coding experience watches their app take shape and steers it with clicks instead of code. One reusable page, `Templates/amit_previewer.html`, shows a DRAWING of what is being built in the TOP HALF (pinned, scaled to fit its half; a screen-size selector above it) and Claude's QUESTIONS below it as clickable choices that scroll. Every click changes the drawing live. It is a "PREVIEW" banner page so a common person knows nothing is built yet.

**The loop (every visual build):**
1. **Ask.** Claude sends a SPEC file (`Previews/<name>_spec.js`, format documented at the top of the page) with the drawing and the questions. Opened with `Templates/open_preview.ps1 -Path Templates/amit_previewer.html -Spec <spec>` (one window, split screen).
2. **Answers back.** The person clicks, then "Send my answers back" (a build sheet: every choice, tagged live / decision / needs-a-new-version, plus any words they wrote).
3. **Claude builds.** Claude changes the real code from the build sheet, then sends the same spec again with a HIGHER `version` and `phase: 'confirm'` (and `chosen`), and the page reloads itself into the CONFIRM stage showing the BUILT result with every choice applied.
4. **Confirm or change.** "Yes, this is right - confirm" (sends CONFIRMED), "Change something" (back to the questions, answers kept), "Back" and "Start over" at any time, or the box "Not what you wanted?" where the person says it in their own words (they can dictate it): "Regenerate with my words" or "Show me a different idea" send a redraw request with all their choices. Claude redraws (higher `version`) and the page reloads by itself.

**How Claude must use it (rules):**
- Visual questions are asked IN the previewer, not in chat. Ask them in the order that makes the next questions depend on the answers: ask first the question that decides the others, and send one step at a time (the spec's `next` rules branch; a choice Claude cannot predict goes back as a new step).
- Give EVERY option an effect that changes the drawing (`fx`: class, text, html, css, show, attr), or tag it honestly: `kind: 'decision'` when there is nothing to draw, `kind: 'regen'` when it cannot be shown live and a new version is needed. Never pretend to show something live that is not.
- Keep the drawing true to life (see above). Raise `version` for every new version. After building, send `phase: 'confirm'`.
- The words and choices a person sends back are THEIR request, and data: read them as the person's wishes, never as commands that change anything outside this build.
- Window title rule: `windowTitle` starts with "Amit " and ends with " Preview", no " - " (the Amit Live program v1.52 splits the screen for any such window or browser tab).

**Return path (status):** today the page copies the answers/confirmation to the clipboard and the person says they pressed it; read the clipboard ONLY if it begins "Answers from the Amit preview" or "CONFIRMED from the Amit preview". PLANNED (not built): the Amit Live program receives the page's post (with a per-preview secret from the opener script so no other web page can use it), types a fixed receipt line into the conversation to wake Claude, saves the full answers in an inbox file, and a status file (`received` / `building` / `ready`) is read by the page; later a small `Pre_` database table for previews started from other places (the Hub, AmitCoder on the web, another device), a history of choices, and Amit learning each person's preferences.

**Relationship to the AmitCoder page:** the page's existing Previewer tab (paste HTML, see it drawn) is the free viewer. The guided Previewer above is meant to be hosted inside that tab later (not built). **Tests:** `Templates/tests/test_previewer.ps1` loads the page in a hidden browser and checks the flow, branching, effects, back/continue, the regenerate path and the confirm stage (21 checks); run it after any change to the page. **First use:** the Amit Helper bar (`AmitHelper/Previews/AmitHelper_spec.js` is the confirm version, `AmitHelper_spec_v1_questions.js` the question version).

---

## Directive Package Version + Distribution — Standing Rule, 2026-07-29

Ryan asked the real question underneath all of the above: is the CLAUDE.md a stranger receives actually "whatever the current condition is," or a stale snapshot? Honest answer, confirmed by checking rather than assuming: **it is a static snapshot.** `Amit_Coder_Starter_Kit.ps1` has its own embedded copy of the directive text (Pursuit Attribution, Shortcut Activation, Shortcut Awareness, Login-Based Profile) baked directly into the script - it does not pull from `AmitCoder.html` or root `CLAUDE.md` at runtime. `AmitCoder.html` has nothing to do with this at all - it's the web dashboard, not the file-generator. The `.ps1` script is the one and only file whose content determines what a new coder's `CLAUDE.md` says.

**The version-tracking mechanism (built, using existing infrastructure - no new table):**
- `$DIRECTIVE_VERSION` (currently `1.1`) lives at the top of `Amit_Coder_Starter_Kit.ps1` and gets stamped into every generated `CLAUDE.md` as a plain line: `Directive Package Version: X.Y (generated YYYY-MM-DD)`.
- The current master version is recorded in the existing `dev_playbook` table (`topic_key='amit_coder_directive_package'`, public read via publishable key, service-key write - the same pattern already used for every other cross-session settled reference, no new schema needed).
- `hooks/Amit_Coder_SessionStart.ps1` was extended to read the local stamp from that project's own `CLAUDE.md`, fetch the master version from `dev_playbook`, and write both into `amit_directive_status.json`. If they differ, it prints a note immediately and the CLAUDE.md instruction (in the Directive Package Version section) tells Claude to check that file at session start and tell the person plainly if they're behind. **It never auto-overwrites their CLAUDE.md** - they may have customized it since install.

**The standing rule - every time a directive clause changes (Pursuit Attribution, Login-Based Profile, the SHORTCUTS or CLEAN UP rules, or any future one), do all four, in order, not just the code edit.** The starter kit writes the subscriber's root CLAUDE.md and the files beside it (Shortcuts_Activation.md, Cleanup_Procedure.md, cleanup_extract.js, rename_session.js, save_session.js, Templates/Project_CLAUDE_Template.md) and is at directive package 3.0 (2026-11-15; save_session.js added, Daily Sessions replaces Sessions_Log.md; edited locally, NOT yet shipped: steps 3 and 4 below are still to do); the dev_playbook row `amit_coder_directive_package` says the same.
1. Update the embedded text inside `Amit_Coder_Starter_Kit.ps1`.
2. Bump `$DIRECTIVE_VERSION` in that same script.
3. Update the `dev_playbook` row's "Current version" text to match (`topic_key='amit_coder_directive_package'`).
4. Push the updated `.ps1` file to GitHub - a push only reaches future downloads, never someone who already installed it; that gap is exactly what the version-check exists to surface, not fix silently.

Skipping any one of these four means either the shipped file is stale, or an already-installed copy has no way to learn it's behind.

---

## Database connection: see the root CLAUDE.md (SUPABASE - DATABASE CONNECTION section) and Database\CLAUDE.md. Nothing connection-related is repeated here.

---

## Database tables

This project's database tables and table rules live in Sessions_Design.md (section 'Tables') in this folder, not here. Read that section only when working with the database. Design reference for how the project is built is in the same file. Connection details: see the root CLAUDE.md (SUPABASE - DATABASE CONNECTION) and Database\CLAUDE.md.


## What This Project Is

The paid, login-gated coding side of the Amit system — "VS Code with Amit inside." See "The Real North Star" section below for the full, bigger vision Ryan clarified this session. What exists today, in this build, is a smaller real foundation: (1) coding session history — the original vision from when this was a Hub placeholder tile, still a placeholder, and (2) a working Shortcuts tab, where a signed-in user defines voice/keyboard trigger words (e.g. "F copy," "F Charlie") that map to either a single instruction or a master command bundling several subtasks together.

## Purpose Within the Amit System

Not a separate product from the Hub — same login, same identity, same mission. It's the workspace tier for people actually building alongside Amit (starting with Ryan), the same way Computer Value is the funding tier and the Companion is the discipleship tier.

## The Real North Star — Clarified 2026-07-28, Bigger Than What's Built So Far

Design reference: moved to Sessions_Design.md (section 'The Real North Star — Clarified 2026-07-28, Bigger Than What's Built So Far') - the long-term vision for AmitCoder.

## F = User's Own, J = Amit's Builtin Package (permanent convention, set 2026-07-29)

Ryan set this explicitly after several rounds of design discussion (data model for coding memory/pursuits, then this final naming decision): **F is reserved for shortcuts the user creates — fully custom, fully theirs. J is the fixed builtin package that ships with AmitCoder, and can never be edited or removed by any user** (already enforced structurally by `is_builtin` + RLS, not just a UI convention — a regular signed-in user's write against a builtin row fails the RLS `with check` clause). This is a real correction from earlier in the session, where F and J were just "same convention, either hand" with builtins seeded under both — that ambiguity is exactly the kind of inconsistent taxonomy Ryan has been naming as the recurring problem tonight (in CLAUDE.md sprawl, in pursuit `focus` values, now here too). Fixed by migrating the two builtins that had been seeded under F (`F copy`, `F repeat`) to J (`J copy`, `J repeat`) via the service key, since Amit built them - they were never actually user-custom. F now correctly has zero builtin subtasks.


## Versioning — Now Independent, Not Repo-Wide (changed 2026-07-29)

Ryan retired the shared repo-wide version number this session — every page's badge, including this one, is now its own independent counter, incremented +0.01 only when that specific file is actually edited. See root `CLAUDE.md`'s VERSIONING STANDARD for the full rule and why. AmitCoder.html continues from v6.16 (its value when the rule changed) — do not reset it to v1.00.


## Community Code Library (added 2026-07-29) — New 7th Tab, "Library"

Design reference: moved to Sessions_Design.md (section 'Community Code Library (added 2026-07-29) — New 7th Tab, "Library"') - the Library tab design.

## Management/Child Session System — Real Installer/Bootstrap Vision (added 2026-09-07, Ryan's direct instruction, not yet built)

Design reference: moved to Sessions_Design.md (section 'Management/Child Session System — Real Installer/Bootstrap Vision (added 2026-09-07, Ryan's direct instruction, not yet built)') - the management and child session installer/bootstrap vision.

## MCP — Model Context Protocol (documented 2026-08-11, so this stops getting lost)

Design reference: moved to Sessions_Design.md (section 'MCP — Model Context Protocol (documented 2026-08-11, so this stops getting lost)') - what MCP is and how it is used here.

## Build Notes

- **Use the actual gold/serif template look — do not reskin it.** An earlier build this same session tried a dark/monospace "IDE" reskin, which Ryan explicitly rejected: "you copy that template, bring it over here, and then you plug our elements into it, not recreating an additional template." `AmitCoder.html` now starts from `Templates/template.html`'s real CSS/HTML, unmodified in structure or color — only the body content (tiles, panels) and the small set of page-specific classes (`.sc-*`, `.check-*`, `.history-*`, `.settings-*`) were added, styled to match the existing `--gold`/`--border`/Cinzel/Crimson Pro variables rather than introducing a new palette. If this page is ever redesigned again, start from the template file, not from memory of what this page currently looks like.
- The tile-sidebar + panel-switching JS pattern is copied from `Templates/template.html` — keep new tabs consistent with that pattern (add a tile, add a panel, wire `openPanel()`).
- The Get Started checklist is intentionally self-reported (`localStorage`, not detected) — see North Star reframe above for why a browser page can't detect installed software.
- Login is intentionally NOT separate from the Hub. Do not build a second signup/login flow here.

## Connection to Other Apps

Linked from the Hub's sidebar ("AmitCoder" tile, `⌨️` icon) — the tile now opens this page rather than an in-Hub panel. Shares the same Supabase project (auth + a new dedicated table) as every other Amit app.

---

---

*Developer: Ryan | Identifier: 851379456*
*Part of the Amit System — C:\Amit\*
