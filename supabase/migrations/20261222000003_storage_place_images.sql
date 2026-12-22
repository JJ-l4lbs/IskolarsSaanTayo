-- =============================================================================
-- Migration 20261222000003: Storage bucket & policies for place images
-- Project: Iskolar's Saan Tayo?
-- Related ADR: docs/adr/ADR-003-supabase-backend-rls-and-storage.md
-- Related spec: docs/specs/FEAT-004-supabase-schema-rls-and-seed.md
--
-- `place-images` is a public-read bucket (photos are shown on the map and
-- place cards to anonymous visitors) with admin-only writes. Uploads are
-- capped at 5 MB and restricted to JPEG, PNG and WebP.
-- =============================================================================

-- -----------------------------------------------------------------------------
-- Bucket (idempotent)
-- -----------------------------------------------------------------------------
insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
values (
    'place-images',
    'place-images',
    true,
    5242880,
    array['image/jpeg', 'image/png', 'image/webp']
)
on conflict (id) do nothing;

-- -----------------------------------------------------------------------------
-- Policies on storage.objects
-- -----------------------------------------------------------------------------
drop policy if exists place_images_public_read on storage.objects;
create policy place_images_public_read
    on storage.objects
    for select
    to public
    using (bucket_id = 'place-images');

drop policy if exists place_images_admin_insert on storage.objects;
create policy place_images_admin_insert
    on storage.objects
    for insert
    to authenticated
    with check (bucket_id = 'place-images' and (select private.is_admin()));

drop policy if exists place_images_admin_update on storage.objects;
create policy place_images_admin_update
    on storage.objects
    for update
    to authenticated
    using (bucket_id = 'place-images' and (select private.is_admin()))
    with check (bucket_id = 'place-images' and (select private.is_admin()));

drop policy if exists place_images_admin_delete on storage.objects;
create policy place_images_admin_delete
    on storage.objects
    for delete
    to authenticated
    using (bucket_id = 'place-images' and (select private.is_admin()));
