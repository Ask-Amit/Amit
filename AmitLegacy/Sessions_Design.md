# AmitLegacy - Design

## Tables
Prefix `leg_`. Migration: `Database\migration_2026-12-18_001_amitlegacy_tables.sql` (written 2026-12-18, NOT yet run). Rows only; audio files are not in these tables (online storage is a later, separate migration).

| Table | What it holds |
|---|---|
| `leg_testimonies` | One testimony (a person can have many). `kind` = life or faith. `created_by` is restricted from deletion so removing an account never silently destroys another person's viewpoint. |
| `leg_members` | Who is tied to a testimony. `role` teller or listener; `status` invited, joined, declined. The creator is added automatically as a joined teller. An invited person answers through `leg_respond_invite()`. A husband and wife are two teller rows on ONE testimony. |
| `leg_sittings` | One recording session. `teller_id` = whose viewpoint it is. Named listener, spoken header, mode (speak, two_person, quick_note, last_five), saved-chunk count, audio location (device or online), second-copy check time, `state` (only_me default, shared, after_gone, destroy). |
| `leg_segments` | Pieces inside a sitting: new-topic marks, prayer/song/reading/silence, keep_as_recorded, who spoke, `raw_text` (original, immutable by trigger), `retranscribed_text` (a better transcription, separate), certainty label, optional narrower `state`. |
| `leg_layers` | edit, ai_summary, footnote, correction. AI text must have `ai_generated` true (check constraint) and is shown to others only when `approved`. |
| `leg_questions` | Questions asked/answered/skipped/not-yet (the unanswered shelf). |
| `leg_anchors` | An object, place or photo a story hangs from. |
| `leg_links` | Two tellings of the same event kept side by side, never merged (retelling, same_event, correction, answer). |
| `leg_proposals` | An AI suggestion to move a piece to another testimony. Only the person accepts or rejects. |
| `leg_shares` | Who may see a sitting that is in state `shared`. |
| `leg_keepers` | Named people to confirm release after death, with a waiting period. Release itself is NOT built; `after_gone` stays closed. |
| `leg_state_log` | Append-only log of every change of who may see a sitting or piece (written by triggers; no update or delete for anyone). |
| `leg_prefs` | Per-person settings: show_words (default off), go_gently (default on), second_copy choice. |

**Sharing rule (enforced by row-level security through helper functions, so the rules do not call each other in a loop):** a teller sees their own sittings and pieces. Anyone else sees a sitting only if its state is `shared` AND the teller added them in `leg_shares`. A member of a testimony sees its title and the member list, never another teller's content until it is shared. A piece may be narrower than its sitting, never wider. `only_me`, `after_gone` and `destroy` are visible to the teller alone.

**Two people, one testimony:** one `leg_testimonies` row; two `leg_members` rows (both tellers, both joined); each person's sittings carry their own `teller_id`, so the testimony shows two viewpoints. Either can share their viewpoint with the other through `leg_shares`. A person's several testimonies are simply several testimony rows; moving a piece is an update of the sitting's `testimony_id`, proposed by AI and decided by the person.

**Not enforced by the database (the app must):** a piece's `seq` is assigned by the app; deletion of a whole shared testimony is not offered from the app; "delete forever" for a regretted sitting is a delete of that sitting, which removes its pieces, layers, shares, anchors and log rows together (the audio file and any online copy must be removed by the app in the same action); a second copy and backups must be cleared by the app too.

## Design reference

### The promise (every decision is tested against it)
What a person chooses to preserve remains theirs. What they choose not to share stays private. What they actually said can always be told apart from what a machine wrote about it.

### How the brainstorm went (2026-12-18)
Brief: `AmitLive\Briefs\2026-12-18_testimony_recorder_brief_open.md`. Replies came from ChatGPT, Gemini, Perplexity, Copilot and Meta (raw replies not saved). What all of them agreed on, which became the plan: open AI-free export folder; live words off by default; the core must work with no AI; video demoted (stills first); layers with corrections beside the original; a named human keeper for release after death (not a trigger Amit decides); sealed or time-released letters; photo or object as a way into a story; questions must not steer a person's theology; time order first, topic as a lens.

### Version one scope (draft proposed by Amit 2026-12-18; Ryan corrects it)
1. **Record screen:** one big Record and Stop, words hidden by default ("Show words" switch), audio saved in small pieces with a saved-count; if live text drops it restarts and the recording never stops.
2. **The last five minutes first:** one recording with no account, no AI and no setup is already a complete testimony. No completion meter; "this is enough" is a real ending.
3. **Who it is for:** each sitting begins by naming a listener (skippable) and a short spoken header (date, place, who is present, how I feel). A "new topic" mark; sittings in diary order, with topic, people and place as optional views later.
4. **Layers:** original untouched; person-approved edits beside it; AI text labelled; footnotes and corrections added later beside the original; an optional "how sure am I" label; pauses kept in the audio.
5. **Prayers and songs** can be marked "keep as recorded" and are never turned into prose.
6. **Gentle by design:** every question has Skip; a "go gently" button; skipped questions marked "left unsaid, by choice"; the default reply repeats one phrase and asks "Is there more, or shall we rest?"; faith questions only in faith mode; people without an AI account still get a full question library.
7. **Two-person mode** (a family member beside them, a Me/Them tap marker) and photos of an object or place as a way into a story.
8. **Safe storage:** audio on the device first; the person chooses a second copy and the app checks it can be recovered; the person chooses per piece what leaves the device; deleting clears derived text too.
9. **Four states per piece** (only me, share now with named people, open after I am gone, destroy), a keeper field, everything closed by default; the release mechanism waits for later.
10. **Open export:** plain folder (audio, text, readable page) that needs no Amit; a one-page printed index; a plain "if Amit disappears" promise.
11. **A plain privacy statement** for stored data. Ryan decides.
12. **Crisis handling:** if a person says they are in danger, Amit stops asking, speaks gently, and offers help.

**Later:** video (optional, real storage cost stated), the keeper-based release after death, sealed letters, two-steward release, places and objects as ways to browse, side-by-side old and new tellings, multilingual testimony, the receiver's page with a "where to start" note and replies, delayed self-listening before sharing, "ordinary Tuesday" invitations, a ten-minute weekly rhythm.

### Witness, letters and the farewell testimony (Ryan's intent, 2026-12-18; designed, not built)
Origin: after a family recorded eight chapters in one evening, Amit wrote the whole thing as a witness by hand, and Ryan asked that the page do the same for anyone.
- **Who's who card** on each book: name, how they relate to the teller, who is speaking. The recordings carry no speaker labels, and the first hand-written draft got family relationships wrong, so this card is what makes the witness correct.
- **"Write their witness" button:** Amit reads every chapter of the book in order, with the Who's who card, the occasion note and his earlier replies, then writes one narrated witness: grouped by person, in the order of their lives, with a Scripture reference tied to each story, a recap and a prayer. Two steps to keep it short and cheap: summarize each chapter, then write from the summaries and key quotes. No exact dates unless the person gave a solid one. Read, listen (login voice) and print.
- **The prayer:** from the heart of what was said, with names and details left out (the same way the Hub writes its daily prayer), prayed aloud in Amit's login voice over the person.
- **Letters from family:** children write or record a testimony to a parent (and to the other parent if they wish). The parent's testimony and the letters are combined on one page so a person can come back to their family's words when they need encouragement. Both directions work.
- **Farewell testimony:** a parent records a testimony and video meant for the family for after they pass, to be remembered by and revisited. Release after death follows the keeper design already in the tables, and is not built.
- **Safeguards:** the witness never corrects a person who misremembers, never raises health unless the person did, and follows the occasion note. Scripture is cited by reference with a short paraphrase, and any quotation is checked before it is shown as a quotation.
- **Dates and order can be fixed afterward (Ryan, 2026-12-18):** people misremember dates, and two events can blend in the telling. Each story gets a separate "when it happened" value that the person (or family) can change at any time: an exact date, a year, "about 1986", "before we met", or unknown. The story's place in the order can also be moved by hand. The recorded words and audio are never touched, and the day it was recorded stays as recorded. Only this when-and-where information moves. The witness follows the corrected order, and says "about" when a date is uncertain.
- **Open:** where the witness is stored (account or device only); whether the prayer feeds the Hub's daily prayer.

**Left out on purpose:** every "completely outside the box" idea from the replies (personal constitution, continuity system, learning school, shared household log, promises between people, practising forgiveness aloud, tool-recipe commons). The forgiveness-practice idea was the most moving and is worth remembering as a separate product.
