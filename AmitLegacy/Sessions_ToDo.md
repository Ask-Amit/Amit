# AmitLegacy - To-Do

Open:
- AMIT AS INTERVIEWER (Ryan 2026-12-19): the person says a few words to start; Amit listens, then asks the subject, when, where and who, and walks through the story the way it was done with Carol and Gene; Amit's questions and the answers are both recorded in the same chapter. Needs a design first. Also: sync WHEN/WHERE/WHO to the account, and let them be edited afterward (words stay untouched).
- UNIVERSAL ONLINE VIDEO (Ryan 2026-12-19, top priority): store each finished video chapter in the person's private account so it plays on any device and can be shared by a link. Needs Ryan's decisions (who pays for storage), the Supabase plan verified, bucket limit raised, resumable upload, playback page, share-link rules. Cost figures in Sessions_Start v1.14 notes are estimates, not verified.
- Run the migration `Database\migration_2026-12-18_001_amitlegacy_tables.sql` in the Supabase SQL editor.
- Build the first screen: one big Record and Stop, words hidden by default (a "Show words" switch), audio saved in small chunks with a saved-count, live text restarts if the engine drops; the last-five-minutes case first, with no account needed to start the recording locally.
- Decide the privacy statement for stored data (the developer's admin key could technically read rows; end-to-end encryption would stop that but also stop Amit's grouping and family access). Ryan's choice.
- Research before any purchase or switch: online audio storage cost at 1, 100, 10,000 and 200,000 people; video storage cost; whether Safari on an iPhone records reliably in a web page; the engine to re-transcribe from saved audio; how mixed audio formats are converted to one.
- Design the release-after-death mechanism (named keepers, waiting period, notice to others who can object, cancel in life). The tables hold the keepers and states already; nothing releases until this is built and Ryan approves.
- Decide how third parties named in a story who never agreed are handled.
- Write the crisis handling wording (a person says they are in danger).
- Build the open export (plain folder + readable page + one-page printed index) and its "if Amit disappears" promise.
- Add AmitLegacy to the root CLAUDE.md path table (needs Ryan's authorization to change that file; proposed line in the session that created this folder).
- Add AmitLegacy to the Living Testimony app list when it is built (it is in the planned list now).
- (2026-12-18, Ryan's intent, see Sessions_Design.md "Witness, letters and the farewell testimony") Build, in this order: (1) a "Who's who" card on each book (name, relationship, who is speaking); (2) a "Write their witness" button; (3) the prayer from the heart of the story; (4) letters from family to a parent, combined with the parent's testimony on one page; (5) a farewell testimony kept for after a person passes. Ryan said it will not all be built in one night.
- Build "when it happened" for each story (exact date, year, "about", "before we met", or unknown) with a way to change it and to reorder stories afterward, without ever changing the recorded words or audio (Ryan, 2026-12-18). Needs a column or table beside the sitting; do this before the witness button, since the witness follows that order.
- Open decisions for Ryan on that work: where the finished witness is kept (account or device only); whether the prayer also goes to the Hub's daily prayer.
- Verify before shipping the witness feature: Scripture quoted in a witness must be checked against the original text; the reply program can misquote.
