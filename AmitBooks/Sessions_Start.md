# AmitBooks - Sessions_Start

## RESUME: AmitBooks - Sales and Bills rethink, v3.47 (2026-12-04, newest; read this first)
- Robin: the automatic split of a scanned page into receipts (v3.43 + Helper 2.92) does not work well enough; the process is being rebuilt in small segments, one at a time. Do not build ahead.
- v3.47: main tiles renamed Sales (was Clients) and Bills (was Vendors). Sales page: new first tab Sales (empty) before Clients. Bills page: tab order Bills, Vendors, Process; opens on Bills.
- Bills tab has two buttons: Enter a bill (by hand, as before) and Capture bill, which opens Show Amit EMPTY with the tag amit-books-bill:<book id> (existing Helper route /api/menu/open?id=show-amit&origin=).
- NOT built: AmitBooks does not yet take a picture back from Show Amit. ComputerHealth/AmitLive.html skips only the amit-coder tag, so an open, signed-in Amit Live window would take a bill picture into its chat: fix with the next segment.
- Proposed Show Amit additions (not approved): Scan / Open file, box each receipt, rotate a box, Send bills (one picture per bill; Claude reads only that).
- Not tested on screen: the new tabs and the two buttons.

## HOW TO READ
Read this file first; it is all a new session needs. Read Sessions_ToDo.md only when asked about to-dos. Read the Daily Sessions folder (one text file per session) or the original Claude session only when asked. the backup files in Backups\AmitBooks\Sessions_backup_2026-11-13.md are for research only.

## DIRECTORY
- Sessions_Start.md - this file.
- Sessions_ToDo.md - open items found in the old Sessions.md (now in Backups\AmitBooks\Sessions_backup_2026-11-13.md), with source dates.
- Daily Sessions\ - one text file per session (the history; never pushed; the old Sessions_Log.md was split into it on 2026-11-15).
- Backups\AmitBooks\Sessions_backup_2026-11-13.md - byte-for-byte copy of the old Sessions.md.
- Sessions_Design.md: this project's database tables (first section) and design reference (how it is built); read only when working with the database or on that part of the build.

## RESUME: Vendors Bill Desk (page v3.43 pushed 2026-12-04, needs Helper 2.92)
- **2026-12-04, page v3.42 + v3.43 (Robin):** (1) After each scanned page the box now has two buttons, "Scan page N" and "I'm done scanning" (no Cancel, no X). (2) "I'm done scanning" now READS the pages automatically: the page sends each scan to the Helper (new routes /api/script/own-bills and own-bills-state, Helper 2.92, amit_script_routes.ps1 v0.3), which runs the reading on the person's OWN Claude (same account checks as AmitFill: paid plan, matching Hub login). One page can hold one receipt or many, any direction; each receipt becomes its own Arrivals bill (vendor, date, invoice no., total filled; lines/job/scope still the person's); a blank page is dropped; no VS Code or AmitCoder session is needed. Pages are read two at a time.
- **Measured 2026-12-04 on the 12/04 scan (four receipts on one page, sideways):** all four read correctly (vendor, date, subtotal, tax, total); rotation (90) right every time; about 100-120 seconds per page; the old inbox route (process_inbox.bat) is NOT used for this.
- **NOT reliable yet:** the model's four-corner placement of each receipt (junk or half-wrong in 2 of 3 runs). So each bill shows the WHOLE page turned upright; the per-receipt crop appears only when the corners pass the Helper's sanity check, with a link to switch to the whole page. A real per-receipt crop needs a second step (read the page, cut it by another method, read each cut) or a manual crop box. Not built.
- **NOT tested:** the full chain from the real signed-in page with the real scanner (needs Helper 2.92 running on the computer); the account gate (stubbed in tests); the Choose-a-file and phone paths do not read pictures yet (only Scan a stack does). Invoice numbers read from a receipt are often a barcode/transaction number: check them.
- Earlier old-app finding: AmitBooks.old.html (v2.24) read multi-receipt pages with an Anthropic API key typed into the page; the new page does not use an API key.

## (earlier) Vendors Bill Desk (v3.26 pushed 2026-12-03)
- v3.26 (2026-12-03): Robin said Scan and Take a picture did not work. They were file choosers. Now Scan a stack of bills = the real scanner through the Amit helper (localhost:8710 /scan, one page at a time, asks to scan another), Take a picture = AmitScan phone link (QR from the get-scan-link function, then Bring in what my phone sent from scan_captures), Choose a file kept as a fallback. Every scan or chosen file is saved to the amitscan-captures bucket and scan_captures; the row is marked reviewed when its bill is posted. Tested with stand-ins for the bridge and storage (12 checks). NOT tested with the real scanner or a real phone. Other phone photo paths exist and do NOT feed the books: Amit Mobile Send to computer, and the Amit Pad Photo tile (Helper).
- v3.25 (2026-12-03):
- v3.25 (2026-12-03): added everything the preview had that v3.24 lacked: Bills tab (three intake cards + all bills, waiting and in the books, T&M waiting total), Say-it box (vendor, amount, net N due date, job, fuel-type costs), Break out by type (Labor/Material/Equipment/Subcontractor/Other; each part posts to its own type account if one is set, else the scope's own account), Scope summary table, vendor grid columns Usual type / Open bills / You owe, Add as a new vendor, change-order pick list from earlier bills on the job. Tested: parse, 16 logic checks with sample data, screenshots, and the three new database queries against the real DB. NOT yet clicked through by a person in the real signed-in page.
- v3.24 (2026-12-03): Robin said the built page did not match the preview, so the Process screen and Outstanding bills were rebuilt by porting BillDesk_preview.html (its CSS scoped under .bdv, its markup). Added intake: Scan a stack (file chooser, images/PDF), Take a picture (camera), Bring in what my phone sent (scan_captures), Enter a bill yourself. Picture shows beside the form; bill is typed by hand (no bill reading yet; OCR cost not researched). Render-tested headless with sample data (screenshots matched the preview); not yet clicked through against the real database in the page.
- Built into AmitBooks.html (Vendors page): All vendors / Outstanding bills toggle, Process tab (typed bills, job scope list, Cost + Scope, posts one balanced entry), Pay it. Design: see Sessions_Design.md "Bill Desk". NEEDS the SQL migration_2026-12-03_001 run in Supabase before it can save; then test on the DEMO company (typed bill -> Outstanding -> pay). Checked so far only by syntax and a logic test with stand-in data, never in the real page. Scan/photo intake not built.
- Earlier preview notes below (the preview BillDesk_preview.html v7 is the design reference).

- Where we ended: the Vendors bill-intake screen is a working PREVIEW only (nothing built into AmitBooks.html). Version 5 of "Bill desk: three panels (our allocation in ChatGPT's layout)" is in the Amit Preview window. It was only syntax-checked: headless Edge returned nothing that day, so it was not render-tested. Robin/Ryan should click through it.
- Layout (Robin's decision): header "What came in today?" with 3 intake buttons; Arrivals queue (left); the bill as it arrived with Bill details under it (center: vendor, invoice no., amount, bill date, due date, customer, job); right panel "Charge it to the job" with COST on top (fills itself "From budget" from the budget items, plus "+ Add a cost" for non-job costs) and BUDGET underneath (compact rows, "+ Add to the budget"). A typed bill shows a made bill stamped "not a scan or photo" that can be typed into directly; the Bill details form fills the same bill.
- Next: test version 5 and answer the open questions below; her message about version 4 was cut off at "improve it just a little bit with" (still unanswered). Real build only when she says "build it".
- Files in play: AmitBooks\Previews\BillDesk_preview.html (current), ScanInbox_preview.html (older), EnterBill_preview.html; AmitLive\Briefs\2026-12-02_bill_intake_brief_open.md and its attachments folder (brainstorm brief; ChatGPT already answered); AmitBooks.html is v3.22 (pushed, same as repo, unchanged this session); Database migration_2026-12-02_001 and _002 (journal guardrails, posting function) already run.
- Decisions waiting: (1) vendor payable account: recommended one main Accounts Payable plus a per-vendor "post to account X" setting; (2) when to offset reimbursable T&M (billing the client / money arrives); (3) where "Enter a bill yourself" lands (Process or Bills tab); (4) add a BuildFlow-style top summary strip and due-date calendar (Robin likes first-glance dark dashboards); (5) due-date sorting/warnings and a duplicate invoice-number check (suggested, not built).
- Not researched yet: OCR / AI bill reading cost and service; estimate-to-budget conversion is not built or settled.
- Open to-dos: 9 main items in Sessions_ToDo.md plus its deferred and blocked lists.
- Session note: the chat showed a stuck "Building..." label; a tracker showed Claude and the AmitCoder engine idle (no hidden work). Words typed together with the Stop button count as interrupts and are not answered.

## CURRENT STATE
AmitBooks is Amit's accounting / bookkeeping application. The old app AmitBooks.html (v2.24, live) stays untouched while its replacement AmitBooks.html (the rebuild, started 2026-08-06 from Templates\template.html) reaches parity; then it is retired.
- AmitBooks.html was v3.22 (pushed 2026-12-02, includes the one posting door abPostJournalEntry and the Check Books button); it is a real working app: Login, Company, Books, Chart of Accounts with sub-accounts; company/book create, modify, delete (backup first, real cascade) and restore from backup; first-run onboarding; QuickBooks Import wizard steps 1 and 2 (company/book, Chart of Accounts CSV/.xlsx).
- Outstanding page (page 7, added 2026-09-17): temporary monthly outstanding-balance grid over table ab_temp_outstanding_balances, flagged for retirement once real bills reporting exists.
- AmitScan\AmitScan.html v1.11 (push status not reconfirmed).
- Backend: Supabase; the migrations named in the log were confirmed run by Ryan. Company SSN/EIN vault built.
- Blocked / not built: Import steps 3-6, enforcement of book_role_permissions, the shared people table, and an unconfirmed payroll_state_code fix.
- Standing rule: push automatically after every real build (Ryan cannot test what is local).
- Newest decision in the log (2026-08-10/12): wizard writes deferred until commit; QuickBooks walkthrough wording follows Ryan's real screens.

## FILES IN PLAY (under AmitBooks\ unless stated)
| File | What it is | Version |
|---|---|---|
| AmitBooks.html | the one AmitBooks page | v3.40 (live) |
| AmitBooks.old.html | earlier app, reference only (Hub tile Old Books) | v2.24 |
| AmitScan\AmitScan.html | scanning / capture | v1.11 |
| Amit_Unified_Identity_Architecture.md (Amit root) | "One Thread, Many Doors" vision | none |
| Database\migration_2026-09-17_001_amitbooks_temp_outstanding_balances.sql | outstanding-balances table | none |
| Database\migration_2026-08-03_002_amitbooks_role_permissions.sql | role permission matrix (run) | none |
| CLAUDE.md | project rules | not read for this record |

## OPEN TO-DOS
9 open items in Sessions_ToDo.md (import steps, role enforcement, people table, an unconfirmed SQL fix, wording re-verification, rebuild parity and retirement, AmitScan push status).

Last clean-up: 2026-12-03T23:57Z, session 1cbdfcd2-abe0-4633-8006-fc462ba09686
Living Testimony checked: 2026-12-03T23:57Z, no change needed (this session built only a preview)

## ORIGINAL SESSIONS
Originals were not recorded before 2026-11-13. From the next clean-up on, each entry names its session (name, ID and path under C:\Users\user1\.claude\projects\c--Users-user1-OneDrive-Documents---onedrive-Amit\). Those files expire on Claude's own schedule, which is acceptable because the log is the permanent record.

## FROM CLAUDE.md (captured 2026-11-14)
SCOPE NOW: far wider than "bookkeeping": real double-entry accounting plus multi-book, inter-book resolution, rental properties, QuickBooks import, receipt OCR and Expense Claim Helper, bank/CC reconciliation, loans, reports (IRS Audit View, Corporate Tax Prep), inventory and BOM with defects/RMAs, full payroll and HR (federal and some state withholding, PTO, benefits, background-check tracking), CRM pipeline, and AmitScan (phone capture companion, own subfolder AmitBooks\AmitScan\).
- Version in CLAUDE.md: v1.76 as of 2026-07-31 (looks out of date: written months ago and the live file is AmitBooks.html; check Sessions_Start above for the current version).
- AmitScan: panel #20 in AmitBooks with Connect Phone and Pending Scans tabs; "Send to Amit" uploads to scan_captures table and amitscan-captures bucket (migration 2026-08-01_001). Turning a scan_captures row into a real Bill/Contact/Mileage record is not built.
- hub_entries exception (2026-08-12, AmitBooks.html): a Scope at or below reorder threshold writes/closes a pursuit stamped program='AmitBooks' via checkReorderPursuit().
- Global shared read-only tables: payroll_tax_years, payroll_tax_brackets, tax_jurisdictions, tax_jurisdiction_brackets. State coverage: 10 of 50 states (9 zero-income-tax states plus Idaho).
- Interactivity Standard coverage (2026-07-31): abSmart* engine wired into all ledger-style tables; Print Preview covers Trial Balance, P&L, Balance Sheet; Bills & Invoices has row double-click detail. Rental Properties and Review Queue deliberately left as-is.
- Importer idempotency audit (2026-08-14): Chart of Accounts and Bills/Invoices had no protection; Vendors, Clients/Jobs, Items had skip-only. Current state unknown (unsure if finished).
- About 25 tables are listed in CLAUDE.md as used by this project; the full list stays there.


- 2026-12-04 (AmitBooks.html v3.31, LOCAL, not pushed): WHICH SET OF BOOKS fixed at the source. A client was saved into the wrong book (Ryan Frick's Personal Book) while BOSS was the book in mind. Causes found: the books-list reload always re-selected the FIRST book (line ~1493), and two flows (cross-book account edit, account move) switched abBookId silently. Fix: abBookId is the one source of truth; reload keeps the open book; a padlock in the header (locked by default, saved in localStorage amitbooks_book_locked) stops automatic switching; every data-entry pop-up shows "Set of books: Company: Book" (popupOpen). Data fix: the Glen and Wendy Nickerson client, its job and its Customer label link were moved from Personal Book (a7bf82fa...) to BOSS (48bdea01...). Not yet done: database-level check that a record's book matches its parent's book (job/contact/bill); the old clients-table save path (saveClientForm) is superseded but still in the file.

- 2026-12-04 (AmitBooks.html v3.32, LOCAL, not pushed): REVERT-TO-ANOTHER-BOOK fixed. Cause (reproduced by running the page's own selectBookRow with a saved book): on every fresh open the page drew SAMPLE books before sign-in finished, selectBookRow picked the first sample book and overwrote the saved book (abBookId and localStorage), then after sign-in the saved book was gone and it fell back to the oldest real book (Personal). Fix: selectBookRow only sets abBookId / saves it / loads data when currentUser exists. Still open: a real stored default set of books (decision pending: account-stored via a small migration, or browser-only), and the Smelterville job (in Personal book c4739d75) plus typo placeholder (BOSS 10495228) decision.
