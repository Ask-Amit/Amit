-- Watchman, first working model (2026-12-28). Safe to run more than once.
-- Tables: wat_plans (private to the person), wat_pairs (who walks with whom),
-- wat_requests (only what the person chose to send).

create table if not exists public.wat_plans (
  user_id       uuid primary key default auth.uid() references auth.users(id) on delete cascade,
  my_words      text,
  weak_hour     text,
  verse         text,
  repair        text,
  contact_name  text,
  contact_phone text,
  agreement     text,
  review_date   date,
  updated_at    timestamptz not null default now()
);

create table if not exists public.wat_pairs (
  id           uuid primary key default gen_random_uuid(),
  person_id    uuid not null default auth.uid() references auth.users(id) on delete cascade,
  person_name  text,
  partner_id   uuid references auth.users(id) on delete cascade,
  partner_name text,
  code         text not null unique default upper(substr(replace(gen_random_uuid()::text, '-', ''), 1, 8)),
  created_at   timestamptz not null default now(),
  accepted_at  timestamptz,
  ended_at     timestamptz
);

create table if not exists public.wat_requests (
  id         uuid primary key default gen_random_uuid(),
  person_id  uuid not null default auth.uid() references auth.users(id) on delete cascade,
  kind       text not null check (kind in ('okay','struggling','need','fell')),
  message    text check (char_length(message) <= 1000),
  shared     boolean not null default true,
  created_at timestamptz not null default now(),
  seen_at    timestamptz,
  reply      text check (char_length(reply) <= 1000),
  reply_name text,
  replied_at timestamptz
);
create index if not exists wat_requests_person on public.wat_requests (person_id, created_at desc);

alter table public.wat_plans    enable row level security;
alter table public.wat_pairs    enable row level security;
alter table public.wat_requests enable row level security;

drop policy if exists wat_plans_own on public.wat_plans;
create policy wat_plans_own on public.wat_plans for all to authenticated
  using (user_id = auth.uid()) with check (user_id = auth.uid());

drop policy if exists wat_pairs_read on public.wat_pairs;
create policy wat_pairs_read on public.wat_pairs for select to authenticated
  using (person_id = auth.uid() or partner_id = auth.uid());
drop policy if exists wat_pairs_invite on public.wat_pairs;
create policy wat_pairs_invite on public.wat_pairs for insert to authenticated
  with check (person_id = auth.uid() and partner_id is null and accepted_at is null);

drop policy if exists wat_requests_add on public.wat_requests;
create policy wat_requests_add on public.wat_requests for insert to authenticated
  with check (person_id = auth.uid() and seen_at is null and reply is null);
drop policy if exists wat_requests_delete on public.wat_requests;
create policy wat_requests_delete on public.wat_requests for delete to authenticated
  using (person_id = auth.uid());
-- The person sees their own. A partner sees only shared ones, sent while the pairing is live.
drop policy if exists wat_requests_read on public.wat_requests;
create policy wat_requests_read on public.wat_requests for select to authenticated
  using (
    person_id = auth.uid()
    or (shared and exists (
      select 1 from public.wat_pairs p
      where p.person_id = wat_requests.person_id and p.partner_id = auth.uid()
        and p.accepted_at is not null and p.ended_at is null
        and wat_requests.created_at >= p.accepted_at))
  );

-- A partner accepts an invitation code (good for 7 days, one use).
create or replace function public.wat_accept(p_code text, p_name text)
returns text language plpgsql security definer set search_path = public as $$
declare v public.wat_pairs;
begin
  if auth.uid() is null then raise exception 'Sign in first'; end if;
  select * into v from wat_pairs
   where code = upper(trim(p_code)) and partner_id is null and ended_at is null
     and created_at > now() - interval '7 days' for update;
  if not found then raise exception 'That code is not valid, was already used, or is older than 7 days'; end if;
  if v.person_id = auth.uid() then raise exception 'You cannot be your own partner'; end if;
  update wat_pairs set partner_id = auth.uid(), partner_name = left(p_name, 60), accepted_at = now() where id = v.id;
  return coalesce(v.person_name, 'your friend');
end $$;

-- Either side ends a pairing, at once.
create or replace function public.wat_end(p_pair uuid)
returns void language sql security definer set search_path = public as $$
  update wat_pairs set ended_at = now()
   where id = p_pair and ended_at is null and (person_id = auth.uid() or partner_id = auth.uid());
$$;

-- A live partner marks a request seen, and may answer it.
create or replace function public.wat_reply(p_request uuid, p_reply text, p_name text)
returns void language plpgsql security definer set search_path = public as $$
begin
  update wat_requests r set
      seen_at    = coalesce(r.seen_at, now()),
      reply      = coalesce(nullif(left(p_reply, 1000), ''), r.reply),
      reply_name = case when nullif(p_reply, '') is null then r.reply_name else left(p_name, 60) end,
      replied_at = case when nullif(p_reply, '') is null then r.replied_at else now() end
   where r.id = p_request and r.shared and exists (
      select 1 from wat_pairs p where p.person_id = r.person_id and p.partner_id = auth.uid()
        and p.accepted_at is not null and p.ended_at is null and r.created_at >= p.accepted_at);
  if not found then raise exception 'Not allowed'; end if;
end $$;

revoke all on public.wat_plans, public.wat_pairs, public.wat_requests from anon, authenticated;
grant select, insert, update, delete on public.wat_plans to authenticated;
grant select, insert on public.wat_pairs to authenticated;
grant select, insert, delete on public.wat_requests to authenticated;
grant select, insert, update, delete on public.wat_plans, public.wat_pairs, public.wat_requests to service_role;

revoke execute on function public.wat_accept(text, text), public.wat_end(uuid), public.wat_reply(uuid, text, text) from public, anon;
grant execute on function public.wat_accept(text, text), public.wat_end(uuid), public.wat_reply(uuid, text, text) to authenticated;
