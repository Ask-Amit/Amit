-- migration_2026-12-18_001_amitlegacy_tables.sql
-- AmitLegacy (table prefix leg_): people record their testimony by speaking, over many sittings.
--
-- THE SHAPE, in plain words:
--   leg_testimonies  one testimony ("how I came to faith", "our marriage", "the farm").
--                    A person can have many. Pieces can later be moved between them.
--   leg_members      WHO IS TIED TO A TESTIMONY. A husband and wife both appear here for ONE
--                    testimony: each is a 'teller' and each tells their own viewpoint.
--   leg_sittings     one sitting = one recording session. teller_id says WHOSE VIEWPOINT it is.
--   leg_segments     the pieces inside a sitting (new-topic marks, prayers, songs, silences).
--                    raw_text is the person's original words and can never be changed.
--   leg_layers       everything written ABOUT the original: edits, footnotes, corrections, AI text.
--                    AI text is always flagged ai_generated and never replaces the original.
--   leg_shares       who may see a sitting that is in the 'shared' state. Nothing is shared by default.
--   leg_questions    questions asked, answered, skipped ("the unanswered shelf").
--   leg_anchors      an object, place or photo a story hangs from.
--   leg_links        two tellings of the same event kept side by side, never merged.
--   leg_proposals    an AI suggestion to move a piece to another testimony; only the person decides.
--   leg_keepers      the named people who will confirm release after death (RELEASE IS NOT BUILT YET:
--                    until it is, anything in 'after_gone' simply stays closed).
--   leg_state_log    append-only record of every change of who may see a piece.
--   leg_prefs        each person's own settings (words hidden by default, go gently, second copy).
--
-- WHO SEES WHAT (the rule everything below enforces):
--   * A teller always sees their own sittings and pieces.
--   * Another person sees a sitting only if it is in state 'shared' AND the teller added them in leg_shares.
--   * A husband and wife are both members of the testimony, but neither sees the other's viewpoint
--     until it is shared with them. Being a member shows the testimony's title, not the content.
--   * 'only_me', 'after_gone' and 'destroy' are never visible to anyone but the teller.
--   * A piece (segment) can be narrowed below its sitting's state (for example kept private inside a
--     shared sitting); it can never be wider than its sitting.
--
-- Audio files are NOT stored here. This migration holds rows only. Audio stays on the person's device
-- first; online storage (a private bucket) comes with the upload step and is a separate migration.
--
-- Order in this file: tables, then functions, then triggers, then row-level security and grants.

-- ============================================================================
-- 1. TABLES
-- ============================================================================

create table if not exists public.leg_testimonies (
  id          uuid primary key default gen_random_uuid(),
  created_by  uuid not null references public.users(id) on delete restrict,
  title       text not null,
  about       text,
  kind        text not null default 'life' check (kind in ('life','faith')),
  created_at  timestamptz default now(),
  updated_at  timestamptz default now()
);

create table if not exists public.leg_members (
  id            uuid primary key default gen_random_uuid(),
  testimony_id  uuid not null references public.leg_testimonies(id) on delete cascade,
  user_id       uuid not null references public.users(id) on delete cascade,
  role          text not null default 'teller' check (role in ('teller','listener')),
  label         text,
  status        text not null default 'invited' check (status in ('invited','joined','declined')),
  added_by      uuid references public.users(id) on delete set null,
  added_at      timestamptz default now(),
  responded_at  timestamptz,
  unique (testimony_id, user_id)
);

create table if not exists public.leg_sittings (
  id                        uuid primary key default gen_random_uuid(),
  testimony_id              uuid not null references public.leg_testimonies(id) on delete cascade,
  teller_id                 uuid not null references public.users(id) on delete cascade,
  mode                      text not null default 'speak' check (mode in ('speak','two_person','quick_note','last_five')),
  listener_name             text,
  listener_user_id          uuid references public.users(id) on delete set null,
  spoken_header             text,
  told_at                   timestamptz not null default now(),
  duration_seconds          integer,
  chunks_saved              integer not null default 0,
  audio_format              text,
  audio_location            text not null default 'device' check (audio_location in ('device','online')),
  audio_path                text,
  second_copy_verified_at   timestamptz,
  state                     text not null default 'only_me' check (state in ('only_me','shared','after_gone','destroy')),
  destroy_on                date,
  created_at                timestamptz default now(),
  updated_at                timestamptz default now()
);

create table if not exists public.leg_segments (
  id                  uuid primary key default gen_random_uuid(),
  sitting_id          uuid not null references public.leg_sittings(id) on delete cascade,
  seq                 integer not null,
  topic_label         text,
  kind                text not null default 'speech' check (kind in ('speech','prayer','song','reading','silence')),
  keep_as_recorded    boolean not null default false,
  speaker             text not null default 'teller' check (speaker in ('teller','other')),
  speaker_label       text,
  start_ms            integer,
  end_ms              integer,
  raw_text            text,
  retranscribed_text  text,
  certainty           text check (certainty in ('clear','think','understand_now')),
  state               text check (state in ('only_me','shared','after_gone','destroy')),
  created_at          timestamptz default now(),
  unique (sitting_id, seq)
);

create table if not exists public.leg_layers (
  id            uuid primary key default gen_random_uuid(),
  segment_id    uuid not null references public.leg_segments(id) on delete cascade,
  layer         text not null check (layer in ('edit','ai_summary','footnote','correction')),
  body          text not null,
  ai_generated  boolean not null default false,
  written_by    uuid references public.users(id) on delete set null,
  approved      boolean not null default false,
  created_at    timestamptz default now(),
  check (layer <> 'ai_summary' or ai_generated)
);

create table if not exists public.leg_questions (
  id                  uuid primary key default gen_random_uuid(),
  sitting_id          uuid not null references public.leg_sittings(id) on delete cascade,
  asked_by            text not null default 'list' check (asked_by in ('amit','list','person')),
  body                text not null,
  status              text not null default 'asked' check (status in ('asked','answered','skipped','not_yet')),
  answered_segment_id uuid references public.leg_segments(id) on delete set null,
  shelf_shared        boolean not null default false,
  asked_at            timestamptz default now(),
  resolved_at         timestamptz
);

create table if not exists public.leg_anchors (
  id          uuid primary key default gen_random_uuid(),
  sitting_id  uuid not null references public.leg_sittings(id) on delete cascade,
  kind        text not null default 'object' check (kind in ('object','place','photo','other')),
  label       text,
  photo_path  text,
  created_at  timestamptz default now()
);

create table if not exists public.leg_links (
  id               uuid primary key default gen_random_uuid(),
  created_by       uuid not null references public.users(id) on delete cascade,
  from_segment_id  uuid not null references public.leg_segments(id) on delete cascade,
  to_segment_id    uuid not null references public.leg_segments(id) on delete cascade,
  relation         text not null default 'retelling' check (relation in ('retelling','same_event','correction','answer')),
  note             text,
  created_at       timestamptz default now(),
  check (from_segment_id <> to_segment_id)
);

create table if not exists public.leg_proposals (
  id               uuid primary key default gen_random_uuid(),
  user_id          uuid not null references public.users(id) on delete cascade,
  segment_id       uuid not null references public.leg_segments(id) on delete cascade,
  to_testimony_id  uuid not null references public.leg_testimonies(id) on delete cascade,
  reason           text,
  ai_generated     boolean not null default true,
  status           text not null default 'proposed' check (status in ('proposed','accepted','rejected')),
  created_at       timestamptz default now(),
  decided_at       timestamptz
);

create table if not exists public.leg_shares (
  id               uuid primary key default gen_random_uuid(),
  sitting_id       uuid not null references public.leg_sittings(id) on delete cascade,
  grantee_user_id  uuid not null references public.users(id) on delete cascade,
  granted_by       uuid not null references public.users(id) on delete cascade,
  created_at       timestamptz default now(),
  unique (sitting_id, grantee_user_id)
);

create table if not exists public.leg_keepers (
  id              uuid primary key default gen_random_uuid(),
  teller_id       uuid not null references public.users(id) on delete cascade,
  keeper_user_id  uuid references public.users(id) on delete set null,
  keeper_name     text not null,
  waiting_days    integer not null default 30 check (waiting_days >= 0),
  is_backup       boolean not null default false,
  note            text,
  created_at      timestamptz default now()
);

create table if not exists public.leg_state_log (
  id          uuid primary key default gen_random_uuid(),
  sitting_id  uuid not null references public.leg_sittings(id) on delete cascade,
  segment_id  uuid references public.leg_segments(id) on delete cascade,
  old_state   text,
  new_state   text,
  changed_by  uuid,
  note        text,
  created_at  timestamptz default now()
);

create table if not exists public.leg_prefs (
  user_id      uuid primary key references public.users(id) on delete cascade,
  show_words   boolean not null default false,
  go_gently    boolean not null default true,
  second_copy  text not null default 'ask' check (second_copy in ('ask','drive','online','none')),
  updated_at   timestamptz default now()
);

create index if not exists leg_members_user_idx    on public.leg_members (user_id);
create index if not exists leg_sittings_tell_idx   on public.leg_sittings (testimony_id, teller_id, told_at);
create index if not exists leg_segments_sit_idx    on public.leg_segments (sitting_id, seq);
create index if not exists leg_shares_grantee_idx  on public.leg_shares (grantee_user_id);
create index if not exists leg_layers_seg_idx      on public.leg_layers (segment_id);

-- ============================================================================
-- 2. FUNCTIONS (security definer, so the row-level rules do not call each other in a loop)
-- ============================================================================

create or replace function public.leg_is_member(p_testimony uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select exists (select 1 from public.leg_members m
                 where m.testimony_id = p_testimony and m.user_id = auth.uid());
$$;

create or replace function public.leg_is_teller(p_testimony uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select exists (select 1 from public.leg_members m
                 where m.testimony_id = p_testimony and m.user_id = auth.uid()
                   and m.role = 'teller' and m.status = 'joined');
$$;

create or replace function public.leg_is_creator(p_testimony uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select exists (select 1 from public.leg_testimonies t
                 where t.id = p_testimony and t.created_by = auth.uid());
$$;

create or replace function public.leg_sitting_owner(p_sitting uuid)
returns uuid language sql stable security definer set search_path = public as $$
  select s.teller_id from public.leg_sittings s where s.id = p_sitting;
$$;

create or replace function public.leg_segment_owner(p_segment uuid)
returns uuid language sql stable security definer set search_path = public as $$
  select s.teller_id
    from public.leg_segments g join public.leg_sittings s on s.id = g.sitting_id
   where g.id = p_segment;
$$;

create or replace function public.leg_sitting_shared_with_me(p_sitting uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select exists (select 1
                   from public.leg_sittings s
                   join public.leg_shares sh on sh.sitting_id = s.id
                  where s.id = p_sitting and s.state = 'shared'
                    and sh.grantee_user_id = auth.uid());
$$;

-- A piece is seen by someone else only if its sitting is shared with them AND the piece itself
-- has not been narrowed (a null piece state follows the sitting).
create or replace function public.leg_segment_shared_with_me(p_segment uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select exists (select 1
                   from public.leg_segments g
                   join public.leg_sittings s on s.id = g.sitting_id
                   join public.leg_shares sh on sh.sitting_id = s.id
                  where g.id = p_segment and s.state = 'shared'
                    and coalesce(g.state, 'shared') = 'shared'
                    and sh.grantee_user_id = auth.uid());
$$;

-- An invited person answers an invitation (they cannot edit the member row any other way).
create or replace function public.leg_respond_invite(p_testimony uuid, p_accept boolean)
returns void language plpgsql security definer set search_path = public as $$
begin
  update public.leg_members
     set status = case when p_accept then 'joined' else 'declined' end,
         responded_at = now()
   where testimony_id = p_testimony and user_id = auth.uid() and status = 'invited';
end;
$$;

revoke all on function public.leg_is_member(uuid)                from public, anon;
revoke all on function public.leg_is_teller(uuid)                from public, anon;
revoke all on function public.leg_is_creator(uuid)               from public, anon;
revoke all on function public.leg_sitting_owner(uuid)            from public, anon;
revoke all on function public.leg_segment_owner(uuid)            from public, anon;
revoke all on function public.leg_sitting_shared_with_me(uuid)   from public, anon;
revoke all on function public.leg_segment_shared_with_me(uuid)   from public, anon;
revoke all on function public.leg_respond_invite(uuid, boolean)  from public, anon;
grant execute on function public.leg_is_member(uuid)               to authenticated, service_role;
grant execute on function public.leg_is_teller(uuid)               to authenticated, service_role;
grant execute on function public.leg_is_creator(uuid)              to authenticated, service_role;
grant execute on function public.leg_sitting_owner(uuid)           to authenticated, service_role;
grant execute on function public.leg_segment_owner(uuid)           to authenticated, service_role;
grant execute on function public.leg_sitting_shared_with_me(uuid)  to authenticated, service_role;
grant execute on function public.leg_segment_shared_with_me(uuid)  to authenticated, service_role;
grant execute on function public.leg_respond_invite(uuid, boolean) to authenticated, service_role;

-- ============================================================================
-- 3. TRIGGERS
-- ============================================================================

-- The person who starts a testimony is its first teller, already joined.
create or replace function public.leg_add_creator()
returns trigger language plpgsql security definer set search_path = public as $$
begin
  insert into public.leg_members (testimony_id, user_id, role, status, added_by, responded_at)
  values (new.id, new.created_by, 'teller', 'joined', new.created_by, now())
  on conflict (testimony_id, user_id) do nothing;
  return new;
end;
$$;
drop trigger if exists leg_testimonies_add_creator on public.leg_testimonies;
create trigger leg_testimonies_add_creator
  after insert on public.leg_testimonies
  for each row execute function public.leg_add_creator();

-- The original words are never changed. A better transcription goes in retranscribed_text.
create or replace function public.leg_protect_raw()
returns trigger language plpgsql as $$
begin
  if new.raw_text is distinct from old.raw_text then
    raise exception 'The original words of a recording are never changed. Add an edit, a footnote or a retranscription instead.';
  end if;
  return new;
end;
$$;
drop trigger if exists leg_segments_protect_raw on public.leg_segments;
create trigger leg_segments_protect_raw
  before update on public.leg_segments
  for each row execute function public.leg_protect_raw();

-- Every change of who may see a sitting or a piece is written to the append-only log.
create or replace function public.leg_log_sitting_state()
returns trigger language plpgsql security definer set search_path = public as $$
begin
  if new.state is distinct from old.state then
    insert into public.leg_state_log (sitting_id, old_state, new_state, changed_by)
    values (new.id, old.state, new.state, auth.uid());
  end if;
  return new;
end;
$$;
drop trigger if exists leg_sittings_log_state on public.leg_sittings;
create trigger leg_sittings_log_state
  after update on public.leg_sittings
  for each row execute function public.leg_log_sitting_state();

create or replace function public.leg_log_segment_state()
returns trigger language plpgsql security definer set search_path = public as $$
begin
  if new.state is distinct from old.state then
    insert into public.leg_state_log (sitting_id, segment_id, old_state, new_state, changed_by)
    values (new.sitting_id, new.id, old.state, new.state, auth.uid());
  end if;
  return new;
end;
$$;
drop trigger if exists leg_segments_log_state on public.leg_segments;
create trigger leg_segments_log_state
  after update on public.leg_segments
  for each row execute function public.leg_log_segment_state();

drop trigger if exists leg_testimonies_updated on public.leg_testimonies;
create trigger leg_testimonies_updated before update on public.leg_testimonies
  for each row execute function public.handle_updated_at();
drop trigger if exists leg_sittings_updated on public.leg_sittings;
create trigger leg_sittings_updated before update on public.leg_sittings
  for each row execute function public.handle_updated_at();
drop trigger if exists leg_prefs_updated on public.leg_prefs;
create trigger leg_prefs_updated before update on public.leg_prefs
  for each row execute function public.handle_updated_at();

-- ============================================================================
-- 4. ROW-LEVEL SECURITY AND GRANTS
-- ============================================================================

alter table public.leg_testimonies enable row level security;
alter table public.leg_members     enable row level security;
alter table public.leg_sittings    enable row level security;
alter table public.leg_segments    enable row level security;
alter table public.leg_layers      enable row level security;
alter table public.leg_questions   enable row level security;
alter table public.leg_anchors     enable row level security;
alter table public.leg_links       enable row level security;
alter table public.leg_proposals   enable row level security;
alter table public.leg_shares      enable row level security;
alter table public.leg_keepers     enable row level security;
alter table public.leg_state_log   enable row level security;
alter table public.leg_prefs       enable row level security;

-- leg_testimonies: members see the title; only the creator renames; nobody deletes a whole shared testimony from the app.
drop policy if exists "leg_testimonies_select" on public.leg_testimonies;
create policy "leg_testimonies_select" on public.leg_testimonies for select
  using (created_by = auth.uid() or public.leg_is_member(id));
drop policy if exists "leg_testimonies_insert" on public.leg_testimonies;
create policy "leg_testimonies_insert" on public.leg_testimonies for insert
  with check (created_by = auth.uid());
drop policy if exists "leg_testimonies_update" on public.leg_testimonies;
create policy "leg_testimonies_update" on public.leg_testimonies for update
  using (public.leg_is_creator(id)) with check (public.leg_is_creator(id));

-- leg_members: members see each other; only the creator invites; an invited person answers through leg_respond_invite().
drop policy if exists "leg_members_select" on public.leg_members;
create policy "leg_members_select" on public.leg_members for select
  using (user_id = auth.uid() or public.leg_is_member(testimony_id));
drop policy if exists "leg_members_insert" on public.leg_members;
create policy "leg_members_insert" on public.leg_members for insert
  with check (public.leg_is_creator(testimony_id) and user_id <> auth.uid()
              and status = 'invited' and added_by = auth.uid());
drop policy if exists "leg_members_delete" on public.leg_members;
create policy "leg_members_delete" on public.leg_members for delete
  using (user_id = auth.uid() or public.leg_is_creator(testimony_id));

-- leg_sittings: the teller always; others only when shared with them.
drop policy if exists "leg_sittings_select" on public.leg_sittings;
create policy "leg_sittings_select" on public.leg_sittings for select
  using (teller_id = auth.uid() or public.leg_sitting_shared_with_me(id));
drop policy if exists "leg_sittings_insert" on public.leg_sittings;
create policy "leg_sittings_insert" on public.leg_sittings for insert
  with check (teller_id = auth.uid() and public.leg_is_teller(testimony_id));
drop policy if exists "leg_sittings_update" on public.leg_sittings;
create policy "leg_sittings_update" on public.leg_sittings for update
  using (teller_id = auth.uid())
  with check (teller_id = auth.uid() and public.leg_is_teller(testimony_id));
drop policy if exists "leg_sittings_delete" on public.leg_sittings;
create policy "leg_sittings_delete" on public.leg_sittings for delete
  using (teller_id = auth.uid());

-- leg_segments
drop policy if exists "leg_segments_select" on public.leg_segments;
create policy "leg_segments_select" on public.leg_segments for select
  using (public.leg_sitting_owner(sitting_id) = auth.uid() or public.leg_segment_shared_with_me(id));
drop policy if exists "leg_segments_insert" on public.leg_segments;
create policy "leg_segments_insert" on public.leg_segments for insert
  with check (public.leg_sitting_owner(sitting_id) = auth.uid());
drop policy if exists "leg_segments_update" on public.leg_segments;
create policy "leg_segments_update" on public.leg_segments for update
  using (public.leg_sitting_owner(sitting_id) = auth.uid())
  with check (public.leg_sitting_owner(sitting_id) = auth.uid());
drop policy if exists "leg_segments_delete" on public.leg_segments;
create policy "leg_segments_delete" on public.leg_segments for delete
  using (public.leg_sitting_owner(sitting_id) = auth.uid());

-- leg_layers: the teller sees all; others see only approved layers of pieces shared with them.
drop policy if exists "leg_layers_select" on public.leg_layers;
create policy "leg_layers_select" on public.leg_layers for select
  using (public.leg_segment_owner(segment_id) = auth.uid()
         or (approved and public.leg_segment_shared_with_me(segment_id)));
drop policy if exists "leg_layers_write" on public.leg_layers;
create policy "leg_layers_write" on public.leg_layers for all
  using (public.leg_segment_owner(segment_id) = auth.uid())
  with check (public.leg_segment_owner(segment_id) = auth.uid());

-- leg_questions: the teller only (the unanswered shelf is private until shared on purpose).
drop policy if exists "leg_questions_owner" on public.leg_questions;
create policy "leg_questions_owner" on public.leg_questions for all
  using (public.leg_sitting_owner(sitting_id) = auth.uid())
  with check (public.leg_sitting_owner(sitting_id) = auth.uid());

-- leg_anchors
drop policy if exists "leg_anchors_select" on public.leg_anchors;
create policy "leg_anchors_select" on public.leg_anchors for select
  using (public.leg_sitting_owner(sitting_id) = auth.uid() or public.leg_sitting_shared_with_me(sitting_id));
drop policy if exists "leg_anchors_write" on public.leg_anchors;
create policy "leg_anchors_write" on public.leg_anchors for all
  using (public.leg_sitting_owner(sitting_id) = auth.uid())
  with check (public.leg_sitting_owner(sitting_id) = auth.uid());

-- leg_links
drop policy if exists "leg_links_owner" on public.leg_links;
create policy "leg_links_owner" on public.leg_links for all
  using (created_by = auth.uid())
  with check (created_by = auth.uid()
              and public.leg_segment_owner(from_segment_id) = auth.uid()
              and public.leg_segment_owner(to_segment_id) = auth.uid());

-- leg_proposals
drop policy if exists "leg_proposals_owner" on public.leg_proposals;
create policy "leg_proposals_owner" on public.leg_proposals for all
  using (user_id = auth.uid())
  with check (user_id = auth.uid() and public.leg_segment_owner(segment_id) = auth.uid()
              and public.leg_is_teller(to_testimony_id));

-- leg_shares: the teller adds and removes; the person it is shared with can see that it was.
drop policy if exists "leg_shares_select" on public.leg_shares;
create policy "leg_shares_select" on public.leg_shares for select
  using (grantee_user_id = auth.uid() or granted_by = auth.uid());
drop policy if exists "leg_shares_insert" on public.leg_shares;
create policy "leg_shares_insert" on public.leg_shares for insert
  with check (granted_by = auth.uid() and public.leg_sitting_owner(sitting_id) = auth.uid());
drop policy if exists "leg_shares_delete" on public.leg_shares;
create policy "leg_shares_delete" on public.leg_shares for delete
  using (granted_by = auth.uid());

-- leg_keepers: the teller manages; a named keeper may see that they were named.
drop policy if exists "leg_keepers_select" on public.leg_keepers;
create policy "leg_keepers_select" on public.leg_keepers for select
  using (teller_id = auth.uid() or keeper_user_id = auth.uid());
drop policy if exists "leg_keepers_write" on public.leg_keepers;
create policy "leg_keepers_write" on public.leg_keepers for all
  using (teller_id = auth.uid()) with check (teller_id = auth.uid());

-- leg_state_log: the teller reads it; only the triggers write it (append-only: no update or delete for anyone).
drop policy if exists "leg_state_log_select" on public.leg_state_log;
create policy "leg_state_log_select" on public.leg_state_log for select
  using (public.leg_sitting_owner(sitting_id) = auth.uid());

-- leg_prefs
drop policy if exists "leg_prefs_owner" on public.leg_prefs;
create policy "leg_prefs_owner" on public.leg_prefs for all
  using (user_id = auth.uid()) with check (user_id = auth.uid());

-- Grants (required for every new table): no public (anon) access to anything here.
grant select, insert, update                 on public.leg_testimonies to authenticated;
grant select, insert, delete                 on public.leg_members     to authenticated;
grant select, insert, update, delete         on public.leg_sittings    to authenticated;
grant select, insert, update, delete         on public.leg_segments    to authenticated;
grant select, insert, update, delete         on public.leg_layers      to authenticated;
grant select, insert, update, delete         on public.leg_questions   to authenticated;
grant select, insert, update, delete         on public.leg_anchors     to authenticated;
grant select, insert, update, delete         on public.leg_links       to authenticated;
grant select, insert, update, delete         on public.leg_proposals   to authenticated;
grant select, insert, delete                 on public.leg_shares      to authenticated;
grant select, insert, update, delete         on public.leg_keepers     to authenticated;
grant select                                 on public.leg_state_log   to authenticated;
grant select, insert, update, delete         on public.leg_prefs       to authenticated;

grant select, insert, update, delete on public.leg_testimonies to service_role;
grant select, insert, update, delete on public.leg_members     to service_role;
grant select, insert, update, delete on public.leg_sittings    to service_role;
grant select, insert, update, delete on public.leg_segments    to service_role;
grant select, insert, update, delete on public.leg_layers      to service_role;
grant select, insert, update, delete on public.leg_questions   to service_role;
grant select, insert, update, delete on public.leg_anchors     to service_role;
grant select, insert, update, delete on public.leg_links       to service_role;
grant select, insert, update, delete on public.leg_proposals   to service_role;
grant select, insert, update, delete on public.leg_shares      to service_role;
grant select, insert, update, delete on public.leg_keepers     to service_role;
grant select, insert                 on public.leg_state_log   to service_role;
grant select, insert, update, delete on public.leg_prefs       to service_role;
