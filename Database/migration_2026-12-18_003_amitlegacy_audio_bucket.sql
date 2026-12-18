-- migration_2026-12-18_003_amitlegacy_audio_bucket.sql
-- AmitLegacy: a private place to keep a chapter's AUDIO online, when the person presses "Keep audio online".
-- VIDEO is never uploaded (it stays on the person's device). Run AFTER 001 and 002.
-- Private bucket; each person can only reach files in a folder named with their own user id: <user id>/<sitting id>.<ext>
-- The size cap is 50 MB per file (the Free plan's ceiling; about 2 hours of audio). Raise it only if the project is on a paid plan.
-- No new table, so no new table grants. Rules are on storage.objects.

insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
values ('amitlegacy-audio', 'amitlegacy-audio', false, 52428800, array['audio/webm','audio/mp4','audio/ogg','audio/mpeg','audio/x-m4a','video/webm','video/mp4'])
on conflict (id) do update set public = false, file_size_limit = 52428800;

drop policy if exists "amitlegacy_audio_select" on storage.objects;
create policy "amitlegacy_audio_select" on storage.objects for select to authenticated
  using (bucket_id = 'amitlegacy-audio' and (storage.foldername(name))[1] = auth.uid()::text);

drop policy if exists "amitlegacy_audio_insert" on storage.objects;
create policy "amitlegacy_audio_insert" on storage.objects for insert to authenticated
  with check (bucket_id = 'amitlegacy-audio' and (storage.foldername(name))[1] = auth.uid()::text);

drop policy if exists "amitlegacy_audio_update" on storage.objects;
create policy "amitlegacy_audio_update" on storage.objects for update to authenticated
  using (bucket_id = 'amitlegacy-audio' and (storage.foldername(name))[1] = auth.uid()::text)
  with check (bucket_id = 'amitlegacy-audio' and (storage.foldername(name))[1] = auth.uid()::text);

drop policy if exists "amitlegacy_audio_delete" on storage.objects;
create policy "amitlegacy_audio_delete" on storage.objects for delete to authenticated
  using (bucket_id = 'amitlegacy-audio' and (storage.foldername(name))[1] = auth.uid()::text);
