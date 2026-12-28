# Watchman - brainstorm replies, combined

Brief: `AmitLive\Briefs\2026-12-28_watchman_full_brief.md`. These are Amit's verdicts; the design is not changed until approved.

## Replies received
- ChatGPT (2026-12-28)
- Gemini (2026-12-28)
- Perplexity (2026-12-28)
- Meta (2026-12-28)
- Copilot (2026-12-28)

## Take into the design
| Idea | From | Note |
|---|---|---|
| First version without watching: personal commitment, check-in, trusted partner, prepared response | ChatGPT | Take as phase 1. Detection stays as phase 2 |
| The moment before: the person names their own warning conditions (alone, late, after an argument) | ChatGPT | Keep it small |
| One simple screen for a hard moment: what is happening, what I decided, reach someone | ChatGPT | In the person's own prepared words; no AI needed |
| Agreement with a review date, renewable | ChatGPT | Ending or pausing it is still told to the partner |
| A partner may not be safe: change or pause a partner without losing private history; second contact | ChatGPT | Care needed for children; a parent is not always the safest |
| Test set of examples; measure false alarms and misses separately for each category | ChatGPT | Required before any detection ships |
| Three categories handled separately; never claim browsing shows someone is suicidal | ChatGPT | Corrects the wording of our danger section |
| Show honestly what is and is not covered; no arms race against the person | ChatGPT | Switching off still tells the partner |
| A friend's recorded voice message, made on a good day, for a crisis moment | Gemini | Shown together with 988 / 911, never before them |
| A 90 second pause with one question, the person may still continue | Gemini | For habits, not for suicide |
| An "Own It" button on the Aurora ring: tells the partner "I struggled, pray for me", no details | Gemini | Fits phase 1 |
| Optional quiet hours the person chooses (nights, Shabbat) | Gemini | Offered, never forced |
| Family DNS filter plus a check that it is still set, before any browser extension | Gemini | A browser's own secure DNS or a VPN can get around it |
| Keep detailed records on the person's own computer | Gemini, ChatGPT | |
| Try it with a few people using only existing chat and a free DNS filter before building | Gemini | Do this first |
| Phones are where much of this happens | Gemini | Say plainly that Windows first covers one device |
| "Sit with me": time-limited guest session through My Computers | Gemini | Optional, later; a guest can control the computer, not just see it |
| The person tells how the day went before anything is shown; track honesty and coming back, no clean-day streak | Perplexity | |
| An if-then plan the person writes for their weak hour | Perplexity | Goes with the warning conditions |
| Three buttons: okay, struggling, I need someone now | Perplexity | Joins Gemini's "Own It" |
| Stricter takes effect at once; switching protection off waits 24 hours and the partner is told | Perplexity | Never delay removing a partner: that partner may be the danger |
| A short coaching card for the partner: what to say, what not to say | Perplexity | No AI needed |
| Both people partners to each other, as an option | Perplexity | |
| Amit-only mode helps the person prepare to tell one human | Perplexity | Offered, never required |
| A monthly test alert through the whole chain | Perplexity | Before anyone relies on a crisis alert |
| A plain figure of how many devices are covered and how much of the time | Perplexity, ChatGPT | Phase 2 |
| Ask the person about a flag before the partner is told; one digest a day | Perplexity | Phase 2. The partner sees how many were dismissed |
| Self-harm wording reviewed by a qualified counselor | Perplexity, ChatGPT | Before release |
| The partner receives only requests the person wrote ("call me", "pray with me", "ask me tomorrow"), never reports | Meta | The strongest single idea; no activity records at all in phase 1 |
| A repair path after a lapse: stop, tell one person, do one good thing, set tomorrow's limit | Meta | Sharing the repair, not the lapse |
| Steps of friction the person chooses while calm | Meta | Never lock someone out of emergency help |
| The person marks visits "fine" or "not fine for me", building a small private list | Meta | Phase 2 |
| Monthly renewal: still on, contacts correct, still consent | Meta | Joins the monthly test; both sides are told if it lapses |
| Records expire by themselves unless the person keeps one | Copilot | Design principle |
| "No alert does not mean no problem"; show not detected, not able to see, and unsure as different things | Copilot | Phase 2 |
| Success includes needing it less over time | Copilot, Meta | |
| Make what already exists work for a stranger before building another large app | Copilot | A reason to keep phase 1 small |

## Set aside
- A detailed "flight recorder" journal: overlaps with the warning conditions and creates the most sensitive data we could hold.
- "No new database tables at first": sharing with a partner needs stored records.
- A daily "all clear" heartbeat: a computer that is off or asleep would look like trouble. Use it only to say Watchman was switched off.
- Guessing a person's state from computer activity: no evidence offered for its accuracy, and it feels like surveillance.
- A hardware box for families: too much for a very small team.
- A sealed log with a key split between two people: strong privacy, but complicated and a lost half locks it for good. Revisit for phase 2.
- A physical key kept in another room: extra hardware and setup.

## Parked, outside Watchman
- A care system for a whole household (Meta).
- A private life record Amit reminds the person from, on request (Meta).
- A paid "rescue" service to clean up and secure a person's computer (Meta).
- "Amit Proof": show what was actually verified, not only claimed (Copilot). Worth a separate talk.
- "Living Instruction": teach Amit a routine once (Copilot). "Continuity": help people keep what matters without depending on Amit (Copilot).
- "Keepers": one shared way to say who may see what, when and for how long, for all of Amit (Perplexity). The most promising of these.
- "Hands": trusted volunteers who help others through a time-limited guest session (Perplexity).
- One family package of everything on the home computers (Gemini).
- Personal operating manual: the person teaches Amit how they do a recurring task and gets a button for it.
- Family knowledge library on top of AmitLegacy: practical household knowledge for the next generation.

## Not raised by any reply yet
- Faith: the person's own chosen Scripture or prayer on the hard-moment screen, only if they want it.

## Proposed first version (not approved yet)
1. The person and a partner agree how they will help each other, with a review date.
2. While strong, the person records their own words and a plan for their weak hour.
3. Buttons: okay, struggling, I need someone now. The partner gets only the request the person wrote. Nothing is reported.
4. A hard-moment screen: their recording and plan, their partner, 988 / 911, and their own chosen Scripture or prayer if they want it.
5. After a lapse, a short repair path the person wrote ahead of time.
6. A coaching card for the partner. An optional free family DNS filter.
No website tracking, no activity records, no new browser extension, no AI cost unless they choose to talk. Try it with a few people first.
Phase 2: detection, parents and children, and measured accuracy.
