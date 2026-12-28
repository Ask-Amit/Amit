# Watchman - Design

## Tables
`wat_plans` (private to the person), `wat_pairs` (invite code, accept, end), `wat_requests` (only what the person sent); functions `wat_accept`, `wat_end`, `wat_reply`. Migration 2026-12-28_001. Prefix `Wat_`. Any new table needs its Data API grants and row security in the same migration.

## First version, built 2026-12-28
The partner receives only what the person sends; no website tracking or activity records. Built from the six steps in Brainstorm_Combined.md plus: invite codes (7 days, one use), partner removal is immediate, recording kept in the browser. Not yet: encryption of plan and messages, phone notification, counselor review of crisis wording, Amit Mobile tile. Detection, parents and children are phase 2; the earlier design below is kept for that.

## Design as first discussed 2026-12-28 (before the brainstorm)

### Three modes
| Mode | Who sees it | What Amit does |
|---|---|---|
| Partner you choose | The person and the partner | Flags, helps them talk |
| Parent and child | The parent; the child knows it is on | Sorts and reports to the parent |
| Amit only (for those ashamed to tell anyone) | No other person | Is the partner: speaks up first, asks, encourages, gently leaves a door open to a person |

"Amit only" and "partner you choose" first (nearly the same program), parents and children after.

### Categories
Pornography, weapons building, suicide and self-harm, and others to be decided. Reading about something is not the same as intending it (hunting, paramedic study).

### How it works
1. The adult, or the parent on the child's computer, signs in and turns it on. It starts with Windows alongside the Helper, as its own program. Family member logins already exist in the Hub (About Me).
2. It sees sites by a browser extension (proposed). It notices if it is switched off or another browser is used, and that is reported.
3. Sorting is by a list on the computer; no AI needed to raise a flag. Blocking, if wanted, by an existing family DNS filter.
4. The flag goes straight to the database under a code, and a database script answers with a check-in written ahead of time.
5. A private accountability page inside the Hub. Partners message each other there.
6. Claude is called only when the person chooses to talk with Amit.

### Partner messages
No Claude account needed. Amit Keyboard's secure code (built) keeps the database from reading them; today it is carried by copy and paste. Wanted: a button from the flag to the Secure message window, send into chat, open received ones there. The secure code is scrambling, not real encryption; real encryption underneath is not built. Without it, whoever runs the database can read chat messages.

### Talking with Amit
Claude must read what is said in order to answer. Two routes:
- The person's own paid Claude account (the existing connection).
- An Amit **API** account on the server: Anthropic sees only Amit and a code, unless the words identify the person. Not a personal subscription account.

Five free messages for a new person; the person is told the number at the start. Nobody is dropped: flags, written check-ins, partner messages and the danger response stay free. Ryan may sponsor people beyond five as ministry. One trial per sign-in. The account used should be a single setting, so testing can start on a personal account and switch.

### Privacy
Send only the code, never name or email. Encrypt saved conversations with the person's PIN. Remove the local Claude transcript on shared computers. Honest promise once built: "No other person can read what you tell Amit."

### Danger
Suicide or harm to others: answered at once with 988 / 911, written ahead of time; a trusted contact chosen beforehand is alerted. Amit says plainly it is not enough on its own.

### Cost (estimate)
Earlier Ask Amit measurement about $0.055 an answer (through Claude Code; a direct API call not measured). Five messages: about $0.28 a person, $28 at 100, $2,750 at 10,000, $55,000 at 200,000, at most.

### Open
- Sponsorship beyond five: automatic up to a monthly limit, or approved one by one.
- Not verified: Anthropic's terms on age and on a personal plan answering others; what phones allow (especially iPhone); the DNS filter's coverage; browser extension limits (private windows, other browsers); legal care for monitoring children.
