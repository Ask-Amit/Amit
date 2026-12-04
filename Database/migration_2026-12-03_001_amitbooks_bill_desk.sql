-- ══════════════════════════════════════════════
-- AmitBooks - the Bill Desk (Vendors page: Process tab + Outstanding bills)
-- 2026-12-03 (Robin, with Ryan's authority). Additive only: no existing row is changed,
-- safe to run more than once.
--
-- 1. invoices_bills: the vendor's own invoice number, the journal entry that put the bill
--    into the books, and (when paid) the entry that paid it and the date.
-- 2. invoice_bill_lines: how each line is treated (in the job's scope of work, T&M billed to
--    the client later, a change order, or not billable), which change order, and the
--    "complete price" mark. cost_type, item_id, account_id and job_id already exist.
-- 3. contacts: an optional payable account for one vendor (floor-plan financing, retainage...).
--    Empty = the book's main Accounts Payable.
-- 4. ab_cost_type_accounts: which job-cost account each cost type posts to, per book
--    (Labor, Material, Equipment, Subcontractor, Other). Used when a scope has no account of its own.
-- ══════════════════════════════════════════════

alter table invoices_bills add column if not exists invoice_no       text;
alter table invoices_bills add column if not exists posted_entry_id  uuid references journal_entries(id);
alter table invoices_bills add column if not exists paid_entry_id    uuid references journal_entries(id);
alter table invoices_bills add column if not exists paid_date        date;
create index if not exists invoices_bills_posted_idx on invoices_bills(book_id, direction, status);

alter table invoice_bill_lines add column if not exists bill_treatment   text not null default 'in_scope'
  check (bill_treatment in ('in_scope','tm','change_order','not_billable'));
alter table invoice_bill_lines add column if not exists change_order_ref text;
alter table invoice_bill_lines add column if not exists bought_out       boolean not null default false;

alter table contacts add column if not exists payable_account_id uuid references chart_of_accounts(id);

create table if not exists ab_cost_type_accounts (
  book_id    uuid not null references books(id) on delete cascade,
  cost_type  text not null check (cost_type in ('labor','material','subcontractor','equipment','permit_fee','other')),
  account_id uuid not null references chart_of_accounts(id) on delete cascade,
  created_at timestamptz not null default now(),
  primary key (book_id, cost_type)
);
alter table ab_cost_type_accounts enable row level security;
drop policy if exists "ab_cost_type_accounts_via_membership" on ab_cost_type_accounts;
create policy "ab_cost_type_accounts_via_membership" on ab_cost_type_accounts for all
  using (_amitbooks_is_book_member(book_id)) with check (_amitbooks_is_book_member(book_id));

-- Data API access for the new table (required for every new table after 2026-10-30)
grant select, insert, update, delete on public.ab_cost_type_accounts to authenticated;
grant select, insert, update, delete on public.ab_cost_type_accounts to service_role;

comment on table ab_cost_type_accounts is 'AmitBooks 2026-12-03: job-cost account per cost type, per book. Used by the Bill Desk when a scope has no account of its own.';
