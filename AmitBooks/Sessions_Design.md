# AmitBooks - Design and tables

Read the section '## Tables' first when you only need the database tables. The other sections describe how the project is built; read them only when working on that part.

## Tables

Tables used by this project (copied from CLAUDE.md 2026-11-14)

**Tables this project uses:** books, book_members, chart_of_accounts, account_category_templates, contacts, items, item_category_templates, tags, estimates, segregated_funds, invoices_bills, invoice_bill_lines, payments, payment_sources, inter_book_resolutions, fixed_assets, properties, property_owners, journal_entries, journal_lines, purchase_orders, purchase_order_lines, inventory_transactions, warranties, service_agreements, qb_import_batches, investments, subscriptions, employees, payroll_runs, payroll_run_lines, mileage_logs, repair_logs, crm_activities, audit_log, workflow_rules, bank_statement_lines, loans, loan_payments, bill_of_materials, bom_lines, material_defects, payroll_tax_years, payroll_tax_brackets, tax_jurisdictions, tax_jurisdiction_brackets, background_checks, pto_requests, benefit_plans, benefit_enrollments, benefit_plan_tiers, profit_sharing_distributions, milestones, payment_plans, payment_plan_installments, recognition_schedules, sales_tax_jurisdictions. Plus the `amitbooks-receipts` Supabase Storage bucket (receipt images).

**Global, shared, read-only-in-app tables (maintained by Amit via the service-role key, not per-book data):** `payroll_tax_years`, `payroll_tax_brackets` (federal IRS withholding, sourced from Pub 15-T), `tax_jurisdictions`, `tax_jurisdiction_brackets` (state/county/city withholding — currently loaded: the 9 no-income-tax states + Idaho, real data, real coverage still growing). Every book reads the same rows; no book can edit them through the app.

**Tables this project does NOT touch:** amit_sessions, amit_daily, amit_encounters, user_profiles, amit_shortcuts, medical_prep_progress — those belong to the Hub/testimony/AmitCoder side of the system.

**hub_entries — exception, added 2026-08-12 (AmitBooks.html):** the first and so far only write AmitBooks makes into the Hub's own data. A Scope with both `quantity_on_hand` and `reorder_quantity` set writes/updates a real pursuit (`kind:'pursuit'`, `program:'AmitBooks'`) whenever it's saved at or below its reorder threshold, and closes that pursuit automatically once restocked — see `checkReorderPursuit()` in `AmitBooks/AmitBooks.html`. Duplicate-checked by title before inserting, per the root CLAUDE.md's standing Duplicate Pursuit Check directive.

All migrations live in `Database\migration_2026-07-29_*.sql` and `Database\migration_2026-07-30_*.sql`.
---

## AmitBooks.html - how it fits together (written 2026-12-02 from reading the code and the live database; page badge v3.20)

Verified = read in the code or the database today. Not verified = marked as such. Where the migration files and the live database disagree, the database is the truth.

### What exists and what does not
- BUILT (setup half): login, companies, books, a chart of accounts per book, contacts with labels, jobs, items (Scopes), Defaults, Terminology, one-file backup and restore, QuickBooks import steps 1 and 2, the temporary Outstanding page.
- NOT BUILT (money half): nothing in AmitBooks.html creates journal entries. No screens to enter bills, invoices, payments, estimates, assets or payroll. No Trial Balance, Balance Sheet or P&L report. Client and vendor pages have columns for billed/received/outstanding, but they only sum invoices_bills rows that already exist.

### The shape of the data
1. Login -> companies (one login owns many) -> books (one company owns many; a book can also stand alone) -> chart_of_accounts (every book has its own).
2. Every book-level row carries book_id. Access goes through _amitbooks_is_book_member(book_id): the book's user_id OR a row in book_members. A book moved between logins must change BOTH books.user_id and book_members.
3. The screen shows ONE selected book at a time (abBookId, remembered in the browser as amitbooks_current_book_id). The Books page lists every book the signed-in login owns.

### People: one contacts table, roles are labels
- ONE table, contacts, holds customers, vendors, employees, everyone.
- A role is a label: contact_labels (the book's own list: Customer, Vendor, Subcontractor, Employee...) and contact_label_links (a contact can carry any number). The old label1..4_id columns and the six is_customer/is_vendor checkboxes still exist but the pages read the links.
- Clients page = contacts in the selected book labeled "Customer". Vendors page = contacts labeled "Vendor" (a Subcontractor who is also a vendor needs BOTH labels).
- Jobs hang off a contact: jobs.contact_id -> contacts.id. The jobs table in the database also has legacy client_id (nullable) and is_active, job_type, start/end dates that the migration files do not show.
- The separate clients table is LEGACY: the Clients page does not read it (retired 2026-08-13 in the code comments). Do not seed it or build on it.
- Rule learned 2026-12-02: any per-book cache (labels, accounts, contacts) must be keyed to the book it was loaded for. Before v3.20 the label cache was reused after a book switch and the Clients page found nobody.

### Money: the only source of numbers
- journal_entries (header: book, date, memo, status draft/posted) and journal_lines (account, debit, credit). Every balance anywhere is a sum over POSTED journal lines. Nothing is typed in as a balance.
- invoices_bills holds the document. direction is bill_payable or invoice_receivable. status is one of: draft, sent, partial, paid, overdue, void. It links to a job through job_id and to a person through contact_id. invoice_bill_lines hold the line items. payments point at the document.
- journal_lines now carries contact_id (client or vendor) and job_id (added 2026-12-02, migration 002), enforced to be from the same book as the entry. A client's or vendor's balance is a plain sum of their lines on the receivable/payable account; a job's profit is a sum over its lines. Until screens post entries, the client pages still sum invoices_bills by job.
- estimates in the LIVE database already uses contact_id and tag_id (the migration files show older columns). It gained job_id on 2026-12-02 so a job can have many estimates; status draft/sent/accepted/declined covers awarded or not.

### Rules the money half must follow (1, 2 and 3 are ENFORCED by the database since 2026-12-02; the rest are for the screens)
1. ENFORCED (migration 001): the database refuses a posted entry whose debits do not equal its credits (checked when the save completes), a line with both a debit and a credit, and negative amounts. Drafts may be unbalanced but cannot be posted that way.
2. ENFORCED + BUILT (migration 002, AmitBooks.html v3.21): the ONE door is abPostJournalEntry() in AmitBooks.html, which calls the database function ab_post_journal_entry(). The entry and all its lines save together or not at all. No screen may write journal rows any other way.
3. ENFORCED: a journal line may only use an account, client/vendor and job from the same book as its entry.
4. Balances are computed, never stored.
5. After anything is entered, a plain check shows debits = credits and that invoice/bill totals agree with the journal. Nothing is called done until that check has been seen.
6. A deleted record is first copied to audit_log (append-only).

### Pages and what each reads (verified)
- Books: books + companies for the signed-in login. Tabs: Books, Accounts (chart_of_accounts), Scopes (items), Contacts, Defaults, Terminology.
- Clients: Customer-labeled contacts; tabs Jobs, Invoices, Bills (via jobs.job_id), Documents.
- Vendors: Vendor-labeled contacts. Cash: chart_of_accounts rows with is_bank_account. Outstanding: ab_temp_outstanding_balances for the login (temporary, to be retired).
- Backup: one JSON file for one book, one company, or everything. Not verified: whether the newer tables (labels, label links, billing details, jobs) are all included.

### Allowed values found
payment_plan_installments.status: upcoming, paid, late, missed. milestones.status: pending, billed, paid. subscriptions: billing_interval weekly/monthly/quarterly/annual, status active/paused/cancelled. items.item_type: service, inventory_good, non_inventory_good. estimates.status: draft, sent, accepted, declined.

### Demo data
"DEMO Sample Company" with three books (DEMO Construction Co, DEMO Rentals, DEMO Personal) was seeded 2026-12-02 for review and is owned by a test login. Everything is named DEMO. It is deleted before any real data goes in: delete the three books (their accounts, contacts, jobs, invoices, entries follow), then the company, then the DEMO rows on the Outstanding page.

### Known gaps (open)
No screen posts entries yet (Enter a Bill, Enter an Invoice, Payments are next). The old app's importers save lines one at a time and would now be refused. Contacts and the legacy clients table overlap. Migration files and the live database have drifted (jobs). Backup coverage of new tables not checked.

## Bill Desk (Vendors page, built locally 2026-12-03, AmitBooks.html v3.23, NOT pushed)
- Vendors tab (page 5, tab 1) has a toggle: All vendors (the existing contact list) / Outstanding bills. Outstanding = invoices_bills rows with direction bill_payable, posted_entry_id set and status sent/partial/overdue; balance = total_amount - paid_amount. Cards: Outstanding, Overdue, Due in 7 days. "Pay it..." posts Dr Accounts Payable / Cr the bank (asset with is_bank_account) or credit card (liability, not AP) through abPostJournalEntry with source 'payment', then sets status paid, paid_amount, paid_entry_id, paid_date. Full payment only (no partial yet).
- Process tab (page 5, tab 2) = the bill desk, typed bills only (scan / photo intake is NOT built; needs bill reading, cost not researched). Drafts live in the browser only until put into the books. Layout: Arrivals queue / the made bill (editable, stamped not a scan) + Bill details / Cost + Scope + checks.
- "Scope" = the existing items table (terminology label). A job's own scope list = job_budget_lines (job_id + item_id); the picker shows only those, "Something else" opens all items, and "Add it to this job's scope" inserts a job_budget_lines row (budgeted_amount 0). A line not in the job's scope must be marked T&M, change order (with its name), or not billable before it can post.
- Posting: one invoices_bills row + invoice_bill_lines (item_id, account_id, cost_type, job_id, bill_treatment, change_order_ref, bought_out) then ONE entry via abPostJournalEntry (source 'invoice_bill'): each line debits its cost account (item.expense_account_id, else the book's cost-type account) tagged with vendor and job; one credit to payable (the vendor's payable_account_id, else the account named Accounts Payable) tagged with the vendor. If the lines or the entry fail, the bill rows are deleted so nothing half-saved is left.
- Decision (default taken, Ryan said "do it all"): one main Accounts Payable plus an optional per-vendor payable_account_id (shown in Bill details when the book has more than one liability account). Open: when to offset reimbursable T&M; scope-contains-scope (nesting) is NOT stored yet; "break out by type" is not built (one type per line); different-job is per line.
- Migration: Database\migration_2026-12-03_001_amitbooks_bill_desk.sql (invoices_bills.invoice_no / posted_entry_id / paid_entry_id / paid_date; invoice_bill_lines.bill_treatment / change_order_ref / bought_out; contacts.payable_account_id; table ab_cost_type_accounts with RLS and grants). Must be run in the Supabase SQL editor before the desk can save anything.


### Bill Desk redesign (2026-12-03, AmitBooks.html v3.24, local)
Process screen and Outstanding bills now use the preview's markup and CSS (generated from PreviewsBillDesk_preview.html, every rule prefixed .bdv). Intake: file chooser (scan), camera input, scan_captures from the phone (marked reviewed on posting), typed. Line flags map to bill_treatment: T&M, Change order, Not billable, plus Different job and Complete price. Not built: reading a bill picture, Say-it box, break-out by type, nesting, partial pay.


### Bill Desk completion (2026-12-03, AmitBooks.html v3.25)
Bills tab = ch-tab-5-3 (abRenderBillsTab); Process = 5-2. A scope line can carry parts{labor,material,equipment,subcontractor,other}; abBdEff() expands it into one journal debit and one invoice_bill_lines row per part. abBdLineAcct: cost line -> its account; part -> ab_cost_type_accounts for that type if set; else the scope's expense_account_id; else the type account. Say it = abBdUnderstand (keyword match, no AI). Picture file inputs live once in document.body (abBdEnsureInputs). Vendor grid columns AB_VENDOR_COLS.
