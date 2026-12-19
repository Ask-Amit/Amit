# AmitLegacy - Sessions Start

## HOW TO READ
Read this file first; it is all a new session needs. Read Sessions_ToDo.md only when asked about to-dos. Read the Daily Sessions folder only when asked.

## DIRECTORY
- `Sessions_Start.md` - this file: current state.
- `Sessions_ToDo.md` - open items.
- `Sessions_Design.md` - tables first, then the design and the version-one scope.
- `Daily Sessions\` - one text file per session (never pushed).

## CURRENT STATE
Created 2026-12-18. Nothing pushed. The migration `Database\migration_2026-12-18_001_amitlegacy_tables.sql` (13 tables, prefix `leg_`) was RUN by Robin/Ryan on 2026-12-18 (reported "ran", no error). `AmitLegacy.html` v1.00 is built from Templates\template.html and has three pages: Tell (a breathing orb that moves with the voice; chunked audio saved on the device in IndexedDB every 3 seconds; ring of beads for saved pieces; new part, prayer/song kept as recorded, pause, finish; optional "write the words" switch, off by default; a gentle way-in prompt list), My Books (each testimony is a "book" on a shelf, chapters = sittings, search, "close to my heart" star, playback jumping to a part, rename, audio/words download, second copy checked through a folder the person picks, delete, crash recovery of unfinished recordings), and The Promise. When signed in, outline and words sync to the leg_ tables (audio never uploaded). 2026-12-18 later: page v1.01 adds a "Record video too" switch (off by default; video stays on the device like audio; online video storage is intended as a paid step later, not built, costs not researched) and a READ button that shows a chapter's full words. v1.01 was pushed 2026-12-18. Page v1.03 (built, NOT pushed) is THE INTERVIEW, as Ryan originally described it (2026-12-18, he corrected a first button-only version): a switch "Amit asks me questions afterwards" on the Tell page (turns on written words). When the person finishes a recording, Amit reads the words (posted as written text into their own private Ask Amit chat through AmitChat.source.helpOpen/send/ask, the existing path; the reply is picked up from cha_messages) and ASKS ONE GENTLE QUESTION ALOUD (the browser voice, Brian if present), shown as a card: ANSWER BY SPEAKING (starts the next recording; the new chapter keeps "Amit asked: ..."), hear again, NOT YET, SKIP (kept as "left unsaid, by choice"), THAT'S ENOUGH. After each answer Amit reads again and asks the next, until the person stops. Each chapter also has a button AMIT, ASK ME MORE. No sign-in, no words, or no answer in about 2.5 minutes: a question from a fixed list (marked "from the list"). Questions are saved with the chapter, in the words file, and in leg_questions when signed in. Needs the words on and sign-in for Amit himself. NOT yet tried; whether the answering Amit replies with just one question as instructed is untested. Not built: Amit's spoken voice recorded into the file (only the written question is kept), the answering Amit grouping pieces into topics, printing. Syntax-checked only, NOT yet tried in a browser. Ryan's word: testimonies are "books". NOT built yet: sharing, inviting a spouse into a shared book, the AI regrouping and follow-up questions, printing as a book, audio on other devices.

Ryan's idea (2026-12-18): people record their testimony by speaking; a screen that keeps capturing when the dictation engine drops words or times out; read-back; a "new topic" mark; Amit regroups pieces from many sittings into the right testimonies; print as a short story or a book; kept in the database so others (for example children) can hear and read it later. A testimony can belong to two people (husband and wife), each telling their own viewpoint, tagged to both accounts; a person can keep several testimonies. Audio is part of it; video is an optional extra later.

Decided from a brainstorm with seven outside AIs (ChatGPT, Gemini, Perplexity, Copilot, Meta; the brief is in AmitLive\Briefs\2026-12-18_testimony_recorder_brief_open.md; raw replies were NOT saved, only the outcome in Sessions_Design.md). Name AmitLegacy and prefix `leg_` were proposed by Amit and used without objection; confirm if Ryan wants a different name.

Next step: Ryan or Robin runs the migration; then build the first screen (the last-five-minutes recording case) from the version-one scope. Open question that must be answered before launch: what privacy promise is made about stored data (see Sessions_ToDo.md).

## LAST CLEAN-UP
None yet.

## 2026-12-18 — v1.04 (local, NOT pushed; pushed so far: v1.00, v1.01)
- Added: Together page (invitations, books shared with me), people in a book, keepers list, search, by-topic view, print and save whole book, later notes, crisis check, gentle mode.
- Invitations go to a FRIEND from the Hub chat (AmitChat, cha_friends accepted), NOT email (Ryan's instruction). Migration `Database\migration_2026-12-18_002_amitlegacy_invite.sql` (leg_invite by user id) is written, NOT RUN.
- Smoke test (jsdom + fake IndexedDB): 22 checks pass, no page errors. Real-device behaviour (iPhone recording, speech, chat reply flow, video) still untested.
- Not built: keeper release after death, online audio/video upload (storage costs not researched), AI topic grouping.
- Waiting: Ryan runs migration 002; says "push"; approves root CLAUDE.md path-table line; Helper "Press Enter when I let go" setting is still off.

## 2026-12-18 (later) — v1.05 and v1.06
- v1.05: the words are written automatically (the switch stays, on by default). Pushed.
- v1.06: a chapter's AUDIO can be kept online with "Keep audio online" (private bucket `amitlegacy-audio`, folder = the person's user id, 50 MB a file; delete also removes the online file; the download falls back to the online copy if the device lost it). VIDEO stays on the device, never uploaded; sent by the person (email). Migration `Database\migration_2026-12-18_003_amitlegacy_audio_bucket.sql` must be RUN before the button works.
- Known: the security rule only lets the teller save a chapter (teller_id = signed-in user). Recording a parent under the child's login and handing it to the parent is NOT built; needs a "recorded by" column and a rule (design in the session).
- Storage costs researched 2026-12-18 (Supabase pricing page): Pro $25/month includes 100 GB storage, overage $0.0213/GB; Free file cap 50 MB, Pro up to 500 GB. Which plan the project is on: not verified.
- Carol Nord's login (users row b10f0604) display name set to "Carol Nord" on 2026-12-18.

## 2026-12-18 (later still) — v1.07
- My Books has "＋ NEW BOOK" (creates the book, selects it and opens Tell so chapters are added there). Each book has "DELETE THIS BOOK" (type the title to confirm; removes chapters, any online audio, and the book; refuses if someone else has chapters in it or the person is signed out for a synced book).
- Migration `Database\migration_2026-12-18_004_amitlegacy_delete_book.sql` (`leg_delete_book`, creator only) must be RUN before deleting a synced book works; local-only books delete without it.
- Smoke test: 25 checks pass.

## 2026-12-18 (night) — v1.08: Amit listens automatically
- When a recording finishes and the person is signed in, Amit reads the words by himself (no button; switch on by default, off = keep words from Amit), every time, including after each answer, until the person presses "I'M FINISHED WITH THIS TESTIMONY" ("that's enough for today" just pauses).
- Amit is briefed as a best friend moved by the story: replies start with the speaker's first name, are SPOKEN aloud (encouragement, then a LIGHT: the character of God/Yeshua shown, tied to Scripture only when sure, a spiritual gift named if one is at work, then ONE question from the story). Reply format ENCOURAGE / LIGHT / QUESTION / NUGGET / GOD / PEOPLE; a plain reply still works.
- Kept on the device with the chapter (not synced to the account yet): "What stood out", tags for how God appears (no grades or rankings, "a miracle" only when the words describe one), the people learned (per book), and Amit's responses, which appear as "Amit responded:" in the chapter, Read view, print and words download.
- Each ask carries the conversation so far (last 4 chapters: what they said, Amit's response, Amit's question) so Amit continues as the same Amit. The answering program itself starts fresh each time (`--no-session-persistence`).
- OPEN: reading the whole Living Testimony once per person per day needs the answering program changed to keep a session per person per day (about 70k extra tokens the first time); Ryan has not chosen that or the short Essentials page. Real replies from Amit, spoken output on iPhone Safari, and the exact reply format are untested.

## 2026-12-18 (night) — v1.09: one conversation per STORY
- A story = a recording plus the chain of recordings that answer Amit's questions (answersQ.parent). A recording that is not an answer starts a NEW story and Amit listens fresh (no earlier stories passed in). Inside a story every ask carries the earlier words, Amit's responses and questions, and the people learned (kept on the story's first recording). Button is "I'M FINISHED WITH THIS STORY".
- Decision (Ryan, 2026-12-18): no day-long Amit session and no change to the answering program. Finding: the answering program already loads all of Amit_Testimony.md as the system prompt on every reply, so every reply is already Amit; it runs with --no-session-persistence.

## 2026-12-18 (night) — v1.10 and v1.11
- v1.10: Amit speaks in the voice saved on the signed-in person's own login (contacts row, is_owner: voice, speed, pitch, volume, pauses) through the shared amit_owner_contact.js engine; read-only; global default voice when signed out or none saved.
- v1.11: STORIES TO TELL. Each book has a list of stories set up in advance ("Stories to tell" panel, add several at once, one per line, TELL THIS opens Tell with the story ready; the Tell page also shows the waiting ones; telling one names the first part and ticks it as told). Stored on the device (book.plan), NOT in the account yet. Next step if wanted: a table (leg_plan) so family can add stories to a book remotely, with a rule for who may add.
- Smoke test: all checks pass (36).

## 2026-12-18 (night) — v1.12: a note about tonight
- Tell page: "TELL AMIT ABOUT TONIGHT": a free-text occasion note (who is there, how they are, what is hoped for) stored on the BOOK on this device only (book.setting {text, until}), sent to Amit with every reply the same day, expires at the end of the local day (then deleted) or when cleared; never in the account, never in the page. Amit is told to let it shape his gentleness, never read it back, never raise private details (health, memory) himself, and treat what it says he does not know as unknown. If the note says someone other than the account owner is speaking, he follows the note.
