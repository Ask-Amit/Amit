-- migration_2026-12-12_001_ins_about_you.sql
-- AmitInstall: "Amit remembers me". One row per signed-in person holding the text of their own Amit_About_You.md,
-- saved ONLY when the person presses "Save my notes to my account" on the My notes page (AmitInstall/AmitAboutYou.html),
-- brought back to a new computer only when they press "Bring my notes to this computer", and deleted by them any time.
-- A separate table on purpose: user_memory already holds Amit's own portrait of a person and must never be overwritten by a file.
-- Table prefix: first three letters of the module (Install) = ins_.  Lowercase so the API path matches the table name exactly.
-- Run in the Supabase SQL editor (Amit writes it, Ryan or Robin runs it).

create table if not exists public.ins_about_you (
  user_id    uuid primary key references auth.users(id) on delete cascade,
  body       text not null default '' check (char_length(body) <= 100000),
  updated_at timestamptz not null default now()
);

alter table public.ins_about_you enable row level security;

drop policy if exists "ins_about_you own select" on public.ins_about_you;
drop policy if exists "ins_about_you own insert" on public.ins_about_you;
drop policy if exists "ins_about_you own update" on public.ins_about_you;
drop policy if exists "ins_about_you own delete" on public.ins_about_you;

create policy "ins_about_you own select" on public.ins_about_you for select to authenticated using (auth.uid() = user_id);
create policy "ins_about_you own insert" on public.ins_about_you for insert to authenticated with check (auth.uid() = user_id);
create policy "ins_about_you own update" on public.ins_about_you for update to authenticated using (auth.uid() = user_id) with check (auth.uid() = user_id);
create policy "ins_about_you own delete" on public.ins_about_you for delete to authenticated using (auth.uid() = user_id);

-- Data API grants (required in the same migration after 2026-10-30). No anon access: these are private notes.
grant select, insert, update, delete on public.ins_about_you to authenticated;
grant select, insert, update, delete on public.ins_about_you to service_role;

comment on table public.ins_about_you is 'AmitInstall: the person''s own Amit_About_You.md text, saved by them on request (My notes page). Private to the person (RLS). Created 2026-12-12.';
