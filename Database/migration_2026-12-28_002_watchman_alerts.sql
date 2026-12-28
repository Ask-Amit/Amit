-- Watchman alerts (2026-12-28). Safe to run more than once.

-- 1. Every shared request also becomes a chat message to each live partner.
create or replace function public.wat_to_chat() returns trigger
language plpgsql security definer set search_path = public as $$
declare p record; v_conv uuid;
begin
  if not new.shared then return new; end if;
  for p in select partner_id from wat_pairs
            where person_id = new.person_id and partner_id is not null and accepted_at is not null and ended_at is null
  loop
    begin
      select id into v_conv from cha_conversations
       where origin->>'watchman' = new.person_id::text || ':' || p.partner_id::text limit 1;
      if v_conv is null then
        insert into cha_conversations (title, kind, purpose, created_by, origin)
        values ('Watchman', 'personal', 'chat', new.person_id,
                jsonb_build_object('watchman', new.person_id::text || ':' || p.partner_id::text))
        returning id into v_conv;
        insert into cha_participants (conversation_id, user_id, invited_by, role, status)
        values (v_conv, new.person_id, new.person_id, 'owner', 'accepted'),
               (v_conv, p.partner_id, new.person_id, 'member', 'accepted');
      end if;
      insert into cha_messages (conversation_id, sender_id, message_type, body)
      values (v_conv, new.person_id, 'text', new.message);
    exception when others then
      raise warning 'watchman chat message failed: %', sqlerrm;   -- never lose the request itself
    end;
  end loop;
  return new;
end $$;

drop trigger if exists wat_requests_chat on public.wat_requests;
create trigger wat_requests_chat after insert on public.wat_requests
  for each row execute function public.wat_to_chat();

-- 2. A partner's computer gets its own key. Only a fingerprint of it is stored.
create table if not exists public.wat_devices (
  token_hash text primary key,
  user_id    uuid not null references auth.users(id) on delete cascade,
  created_at timestamptz not null default now()
);
alter table public.wat_devices enable row level security;
revoke all on public.wat_devices from anon, authenticated;
grant select, insert, update, delete on public.wat_devices to service_role;

create or replace function public.wat_device_add() returns text
language plpgsql security definer set search_path = public as $$
declare v_token text := replace(gen_random_uuid()::text || gen_random_uuid()::text, '-', '');
begin
  if auth.uid() is null then raise exception 'Sign in first'; end if;
  insert into wat_devices (token_hash, user_id)
  values (encode(sha256(convert_to(v_token, 'UTF8')), 'hex'), auth.uid());
  delete from wat_devices where user_id = auth.uid() and token_hash not in
    (select token_hash from wat_devices where user_id = auth.uid() order by created_at desc limit 5);
  return v_token;
end $$;

-- 3. What that computer may ask: who needs me, and how urgently. No message text.
create or replace function public.wat_alerts(p_token text)
returns table (id uuid, who text, kind text, created_at timestamptz)
language sql security definer set search_path = public as $$
  select r.id, coalesce(p.person_name, 'Your partner'), r.kind, r.created_at
    from wat_devices d
    join wat_pairs p on p.partner_id = d.user_id and p.accepted_at is not null and p.ended_at is null
    join wat_requests r on r.person_id = p.person_id and r.created_at >= p.accepted_at
   where d.token_hash = encode(sha256(convert_to(p_token, 'UTF8')), 'hex')
     and r.shared and r.seen_at is null and r.kind in ('struggling', 'need', 'fell')
     and r.created_at > now() - interval '24 hours'
   order by r.created_at desc limit 10;
$$;

revoke execute on function public.wat_to_chat() from public, anon, authenticated;
revoke execute on function public.wat_device_add(), public.wat_alerts(text) from public;
revoke execute on function public.wat_device_add() from anon;
grant execute on function public.wat_device_add() to authenticated;
grant execute on function public.wat_alerts(text) to anon, authenticated;
