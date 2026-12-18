-- migration_2026-12-18_004_amitlegacy_delete_book.sql
-- AmitLegacy: delete a whole book. The app could delete a chapter but the design allowed no delete on the book itself.
-- Only the person who started the book can delete it, and never while someone else has chapters in it
-- (those chapters belong to their tellers). Deleting the book removes its chapters, words, notes, questions, members and shares (cascade).
-- Audio kept online is removed by the page BEFORE this is called (files are removed through the storage API, not from SQL).
-- Run AFTER 001-003. No new table, so no new grants.

create or replace function public.leg_delete_book(p_testimony uuid)
returns text language plpgsql security definer set search_path = public as $$
begin
  if auth.uid() is null then raise exception 'Sign in first.'; end if;
  if not public.leg_is_creator(p_testimony) then return 'not_creator'; end if;
  if exists (select 1 from public.leg_sittings s where s.testimony_id = p_testimony and s.teller_id <> auth.uid()) then
    return 'others_have_chapters';
  end if;
  delete from public.leg_testimonies where id = p_testimony;
  return 'deleted';
end;
$$;

revoke all on function public.leg_delete_book(uuid) from public, anon;
grant execute on function public.leg_delete_book(uuid) to authenticated, service_role;
