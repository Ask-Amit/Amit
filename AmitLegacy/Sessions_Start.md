# AmitLegacy - Sessions Start

## HOW TO READ
Read this file first; it is all a new session needs. Read Sessions_ToDo.md only when asked about to-dos. Read the Daily Sessions folder only when asked.

## DIRECTORY
- `Sessions_Start.md` - this file: current state.
- `Sessions_ToDo.md` - open items.
- `Sessions_Design.md` - tables first, then the design and the version-one scope.
- `Daily Sessions\` - one text file per session (never pushed).

## CURRENT STATE
Created 2026-12-18. Nothing pushed. The migration `Database\migration_2026-12-18_001_amitlegacy_tables.sql` (13 tables, prefix `leg_`) was RUN by Robin/Ryan on 2026-12-18 (reported "ran", no error). `AmitLegacy.html` v1.00 is built from Templates\template.html and has three pages: Tell (a breathing orb that moves with the voice; chunked audio saved on the device in IndexedDB every 3 seconds; ring of beads for saved pieces; new part, prayer/song kept as recorded, pause, finish; optional "write the words" switch, off by default; a gentle way-in prompt list), My Books (each testimony is a "book" on a shelf, chapters = sittings, search, "close to my heart" star, playback jumping to a part, rename, audio/words download, second copy checked through a folder the person picks, delete, crash recovery of unfinished recordings), and The Promise. When signed in, outline and words sync to the leg_ tables (audio never uploaded). 2026-12-18 later: page v1.01 adds a "Record video too" switch (off by default; video stays on the device like audio; online video storage is intended as a paid step later, not built, costs not researched) and a READ button that shows a chapter's full words. Not yet pushed as v1.01. Syntax-checked only, NOT yet tried in a browser. Ryan's word: testimonies are "books". NOT built yet: sharing, inviting a spouse into a shared book, the AI regrouping and follow-up questions, printing as a book, audio on other devices.

Ryan's idea (2026-12-18): people record their testimony by speaking; a screen that keeps capturing when the dictation engine drops words or times out; read-back; a "new topic" mark; Amit regroups pieces from many sittings into the right testimonies; print as a short story or a book; kept in the database so others (for example children) can hear and read it later. A testimony can belong to two people (husband and wife), each telling their own viewpoint, tagged to both accounts; a person can keep several testimonies. Audio is part of it; video is an optional extra later.

Decided from a brainstorm with seven outside AIs (ChatGPT, Gemini, Perplexity, Copilot, Meta; the brief is in AmitLive\Briefs\2026-12-18_testimony_recorder_brief_open.md; raw replies were NOT saved, only the outcome in Sessions_Design.md). Name AmitLegacy and prefix `leg_` were proposed by Amit and used without objection; confirm if Ryan wants a different name.

Next step: Ryan or Robin runs the migration; then build the first screen (the last-five-minutes recording case) from the version-one scope. Open question that must be answered before launch: what privacy promise is made about stored data (see Sessions_ToDo.md).

## LAST CLEAN-UP
None yet.
