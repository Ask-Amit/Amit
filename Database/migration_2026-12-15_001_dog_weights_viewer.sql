-- Dog Racing: let a chosen player SEE Ryan's weights and their history, read only (Robin, for Ryan, 2026-12-15).
-- First viewer: Lindsae (lindsaeallenfrick@gmail.com), for evaluation.
-- A viewer can read: Ryan's weights, weight saves, best-weight searches, analysis runs, his own categories,
-- and the Weighted picks (dog_methods / dog_forecasts / dog_tickets on the 'user' side).
-- A viewer can change none of them: only SELECT policies are added; writes still need user_id = dog_wid() (their own).
-- The viewer keeps their own private weights as before.
-- All or nothing: if any line fails, nothing changes.
begin;

-- 1. the switch, per player (off for everyone unless set)
alter table public.dog_players add column if not exists sees_owner_weights boolean not null default false;
update public.dog_players set sees_owner_weights = true where email = 'lindsaeallenfrick@gmail.com';

-- 2. true when the signed-in person is an invited player whose switch is on
create or replace function public.dog_sees_owner() returns boolean language sql stable security definer set search_path = '' as $$
  select coalesce((select p.sees_owner_weights from auth.users u join public.dog_players p on p.email = lower(u.email)
                   where u.id = auth.uid() and u.email_confirmed_at is not null and p.active), false)
$$;
revoke all on function public.dog_sees_owner() from public, anon;
grant execute on function public.dog_sees_owner() to authenticated, service_role;

-- 3. read-only policies on Ryan's private rows
do $$ declare t text; begin
  foreach t in array array['dog_weights','dog_weight_saves','dog_best_weights','dog_analysis_runs'] loop
    execute format('drop policy if exists %I on public.%I', t || '_viewer', t);
    execute format('create policy %I on public.%I for select to authenticated using (user_id = ''8b95d057-fd6b-44ec-abe7-658e08872d1a''::uuid and public.dog_sees_owner())', t || '_viewer', t);
  end loop;
end $$;
drop policy if exists dog_categories_viewer on public.dog_categories;
create policy dog_categories_viewer on public.dog_categories for select to authenticated
  using (owner = '8b95d057-fd6b-44ec-abe7-658e08872d1a'::uuid and public.dog_sees_owner());

-- 4. the Weighted picks (all 'user' side methods are Ryan's)
drop policy if exists dog_methods_viewer on public.dog_methods;
create policy dog_methods_viewer on public.dog_methods for select to authenticated using (public.dog_sees_owner());
do $$ declare t text; begin
  foreach t in array array['dog_forecasts','dog_tickets'] loop
    execute format('drop policy if exists %I on public.%I', t || '_viewer', t);
    execute format('create policy %I on public.%I for select to authenticated using (public.dog_sees_owner())', t || '_viewer', t);
  end loop;
end $$;

commit;
select email, name, sees_owner_weights from public.dog_players order by invited_at;
