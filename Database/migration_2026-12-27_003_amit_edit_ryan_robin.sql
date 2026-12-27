-- Amit's information: everyone can see it (already so), only Ryan and Robin can change it.
-- Ryan's login IS the Amit account and can already change it. This adds Robin's own login.
-- Safe to run more than once. The last query lists every rule now in force, to check that nobody else can write.
begin;

drop policy if exists "Robin edits Amit entries" on public.hub_entries;
create policy "Robin edits Amit entries" on public.hub_entries for all to authenticated
  using (user_id = '8b95d057-fd6b-44ec-abe7-658e08872d1a' and lower(auth.jwt() ->> 'email') = 'bossconstruct@yahoo.com')
  with check (user_id = '8b95d057-fd6b-44ec-abe7-658e08872d1a' and lower(auth.jwt() ->> 'email') = 'bossconstruct@yahoo.com');

drop policy if exists "Robin edits Amit profile" on public.user_profiles;
create policy "Robin edits Amit profile" on public.user_profiles for update to authenticated
  using (profile_number = 2 and lower(auth.jwt() ->> 'email') = 'bossconstruct@yahoo.com')
  with check (profile_number = 2 and user_id = '8b95d057-fd6b-44ec-abe7-658e08872d1a');

drop policy if exists "Robin edits Amit testimony" on public.companion_testimony;
create policy "Robin edits Amit testimony" on public.companion_testimony for all to authenticated
  using (profile_number = 2 and lower(auth.jwt() ->> 'email') = 'bossconstruct@yahoo.com')
  with check (profile_number = 2 and lower(auth.jwt() ->> 'email') = 'bossconstruct@yahoo.com');

commit;

select tablename, policyname, cmd, roles, qual, with_check
from pg_policies
where schemaname = 'public'
  and tablename in ('hub_entries','user_profiles','companion_testimony','amit_daily','amit_encounters','amit_sessions')
order by tablename, cmd;
