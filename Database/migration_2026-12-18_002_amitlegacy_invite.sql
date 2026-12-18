-- migration_2026-12-18_002_amitlegacy_invite.sql
-- AmitLegacy: invite someone into a book. The invitation goes to a FRIEND from the Hub's chat (AmitChat), not by email.
-- No new table, so no new table grants. Run AFTER migration_2026-12-18_001_amitlegacy_tables.sql.
-- Only the person who started the book can invite, and only a person who is already their accepted chat friend
-- (public.cha_friends, status 'accepted', in either direction). The invited person is added as 'invited' and must accept
-- (leg_respond_invite). Being in a book shows its title and the member list, never another person's chapters.

create or replace function public.leg_invite(p_testimony uuid, p_user uuid, p_role text default 'teller', p_label text default null)
returns text language plpgsql security definer set search_path = public as $$
begin
  if auth.uid() is null then raise exception 'Sign in first.'; end if;
  if not public.leg_is_creator(p_testimony) then raise exception 'Only the person who started this book can invite someone.'; end if;
  if p_role not in ('teller','listener') then raise exception 'Unknown role.'; end if;
  if p_user = auth.uid() then return 'self'; end if;
  if not exists (select 1 from public.cha_friends f
                  where f.status = 'accepted'
                    and ((f.requester = auth.uid() and f.addressee = p_user) or (f.requester = p_user and f.addressee = auth.uid()))) then
    return 'not_friends';
  end if;
  insert into public.leg_members (testimony_id, user_id, role, status, added_by, label)
  values (p_testimony, p_user, p_role, 'invited', auth.uid(), nullif(btrim(p_label), ''))
  on conflict (testimony_id, user_id) do nothing;
  return 'invited';
end;
$$;

revoke all on function public.leg_invite(uuid, uuid, text, text) from public, anon;
grant execute on function public.leg_invite(uuid, uuid, text, text) to authenticated, service_role;
