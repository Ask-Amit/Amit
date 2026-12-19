# AmitLegacy — Project Context

## SESSION LOCATION CHECK — Read First, Every Session

If a session starts in this folder, before anything else: stop and tell Ryan plainly —

"You're in AmitLegacy, not the main Amit folder. Please close this and reopen VS Code at `C:\Amit\` — that's where all development happens. Nothing has been built yet; this is just a heads-up before we start."

Do not proceed with any build request until Ryan confirms he wants to continue here anyway, or has switched folders. Read-only actions (reading files, answering questions) are fine either way. (A session started from the root by saying this project's name is already at the root: this warning does not apply.)

## Folder Confirmation
If you are reading this file, you are in: `C:\Amit\AmitLegacy\`
All AmitLegacy files belong here. Development happens from the root Amit folder.

## What This Project Is
AmitLegacy is where a person records the story of their own life and faith by speaking, over as many sittings as they need, so it is captured completely, kept safely, and can later be heard, read or seen by the people they choose. A husband and wife can each tell their own viewpoint of one shared testimony; one person can keep many testimonies. It is login-based through the Hub and runs in a browser on a computer, phone or tablet. The audio is the testimony; the text is its companion.

## CURRENT SCOPE
Created 2026-12-18 after a brainstorm with seven outside AIs. The page `AmitLegacy.html` is built and live (record, books, chapters, Amit listening, the saved copy on the computer); current version and state are in Sessions_Start.md. The migrations are run. Version one is defined in Sessions_Design.md. Designed but not built: the Who's who card, the "Write their witness" button, the prayer, letters from family, the farewell testimony, and "when it happened" dates that can be fixed afterward.

**Name (Ryan, 2026-12-19):** he is considering renaming this project "Amit Testimony", since it is a person's testimony. Not decided or done. A rename touches the folder, the page, the Hub tile, the Living Testimony entry and the pursuit name, and "Amit_Testimony.md" already exists at the root as Amit's own witness, so the name would collide with it. Settle the exact name first.

## SESSION RECORD
Current state, to-dos and history live in this folder's Sessions files, not here. A new session reads Sessions_Start.md first (short). Read Sessions_ToDo.md only when asked about to-dos; read the Daily Sessions folder or the original Claude session only when asked; Sessions_Design.md (tables first, then how it is built and the version-one scope) only when working with the database or on the build. The root `Backups\AmitLegacy` folder is for research only.

## Rules and procedures for this folder
- **The promise every decision is tested against (Copilot's wording, adopted 2026-12-18):** what a person chooses to preserve remains theirs; what they choose not to share stays private; what they actually said can always be told apart from what a machine wrote about it.
- **The first law applies in full.** Never pressure a person to say more than they want to. Never put words in a person's mouth. Never leave anyone feeling less than who they are. Every question has a Skip. Silence is a valid answer.
- **Originals are never changed.** `raw_text` and the audio are never overwritten. Edits, footnotes, corrections and AI text are separate layers, and AI text is always labelled as AI.
- **Nothing is shared by default.** Every sitting starts `only_me`. Nothing opens after death until the keeper-based release is built; until then `after_gone` simply stays closed.
- **The core must work with no AI.** Recording, saving, playback, sharing and export must all work without a connected Claude account. AI (grouping proposals, follow-ups) is an optional extra, and only runs on the person's own connected account through the existing checks (root CLAUDE.md, PREMIUM FEATURES).
- **Questions are gentle.** The default reply is to repeat back one phrase exactly and ask only "Is there more, or shall we rest?". Faith questions only if the person chose faith mode. If a person says they are in danger, stop asking, speak gently, and offer help.
- **Words on screen are off by default** (a "Show words" switch). The saved-chunk count is the reassurance.
- **Audio is saved on the device first**, with a second copy the person chooses and the app checks. Online audio storage and video need their own research of cost at scale before anything is bought or switched (root rule: RESEARCH BEFORE FIGURES). Never claim a recording is safe without checking it can be recovered.
- **Universal first, never one computer or one folder (Ryan, 2026-12-19: "it can't be limited to one computer or one folder, it has to be universal for anyone using Amit").** A person's recordings must be reachable wherever they are, signed in to their own Amit account on any device, and shareable by a link. The target home for a finished chapter is therefore the person's private online account, not a folder. The Books folder below is only an OPTIONAL extra copy on one computer; it is never the main home and no feature may depend on it. Recording is made small in the person's own browser (no install, works for everyone): default 720p at about 1.2 Mbps, MP4 (H.264+AAC) where the browser supports it, WebM otherwise, about 540 MB an hour and still clear; Smallest and Largest are choices on the Tell page. Online upload of video is designed, not built yet: it needs Ryan's decision on who pays for storage, the project's Supabase plan checked, and one migration run.
- **Optional extra copy on one computer (Ryan, 2026-12-19).** When a person finishes a chapter and has chosen a Books folder (on Ryan's computer `C:\Amit\AmitLegacy\Books\`), the page also saves it there, in a folder named for the book, with fixed names: `<Book name> - <Topic> - video.<ext>` (or `- audio`) and `<Book name> - <Topic> - text.txt`. No topic name: "Chapter N"; duplicates get (2), (3). The browser may ask permission again in a new session; browsers that cannot save to a folder offer the same two files as downloads. After saving, the page re-reads each file and checks its size.
- **One screen, one next step (Ryan, 2026-12-19).** A common person must never hunt for what to do. While recording, the whole screen is the recording room (book and chapter along the top, the video or orb in the middle, one big FINISH at the bottom). After FINISH the person stays in the same room: Amit's turn has one big ANSWER AMIT button, with continue-on / hear again / finished-with-this-story beside it, and then a what-next screen (tell another story, open the book, ask Amit more, done for today). Anything left unanswered shows an ANSWER THIS NOW button in the book that opens the room and starts recording. Never put the next action below the fold, and never make a person go back to another page to continue. An answer to Amit is saved as the same chapter's "part 2", "part 3". A new feature must keep this: one primary action per screen, in the same place.
- **An open export must always exist:** a plain folder (audio, text, a readable page) that opens with no Amit, no account and no internet.
- **Preview only when Ryan asks for one** (his 2026-12-05 rule). When he does, follow the PREVIEW REQUESTS section of the root CLAUDE.md.
- **If this project ever needs desktop or hardware access,** it extends the shared Amit bridge (root CLAUDE.md, SINGLE LOCAL CONNECTION STANDARD). It never builds its own local server.

## Database tables
This project's database tables and table rules live in Sessions_Design.md (section "Tables") in this folder, not here. Read that section only when working with the database. Connection details: see the root CLAUDE.md (SUPABASE - DATABASE CONNECTION) and Database\CLAUDE.md. Table prefix: `leg_`. The migration is `Database\migration_2026-12-18_001_amitlegacy_tables.sql`.

## Pursuit Attribution — Permanent
This project's canonical name, for any pursuit created from within it, is: **AmitLegacy**

Any pursuit written to `hub_entries` from this project is stamped `program='AmitLegacy'`, using this exact spelling every time, and the person is never asked which program a pursuit belongs to. If the name changes, that is one deliberate rename: update this line and every existing pursuit stamped with the old name.

## Connections
- **Hub:** sign-in is the person's Hub login; everything is stored under their own user id.
- **Amit Helper / shared bridge:** dictation and Amit's voice; any local capability is added to the existing bridge, never a new server.
- **Show Amit:** photos of objects and places, if used (stills first, video later).
- **Database:** shared Supabase, prefix `leg_`; see Sessions_Design.md.
- **AmitLive\Briefs:** the brainstorm brief is `AmitLive\Briefs\2026-12-18_testimony_recorder_brief_open.md`.
