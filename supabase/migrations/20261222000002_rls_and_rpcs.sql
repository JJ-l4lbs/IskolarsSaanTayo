-- =============================================================================
-- Migration 20261222000002: Row Level Security policies & SECURITY DEFINER RPCs
-- Project: Iskolar's Saan Tayo?
-- Related ADR: docs/adr/ADR-003-supabase-backend-rls-and-storage.md
-- Related spec: docs/specs/FEAT-004-supabase-schema-rls-and-seed.md
--
-- All policies wrap `auth.uid()` as `(select auth.uid())` and
-- `private.is_admin()` as `(select private.is_admin())` so Postgres caches the
-- result once per statement (initPlan) instead of re-evaluating per row.
--
-- The admin access code never reaches the client: it is stored in the
-- unexposed `private.app_secrets` table and only compared server-side by
-- `public.verify_admin_code` / `public.promote_to_admin`.
-- =============================================================================

-- -----------------------------------------------------------------------------
-- Enable RLS on every application table (deny-by-default once enabled).
-- -----------------------------------------------------------------------------
alter table private.app_secrets enable row level security;
alter table public.profiles enable row level security;
alter table public.places enable row level security;
alter table public.place_ratings enable row level security;
alter table public.saved_places enable row level security;

-- -----------------------------------------------------------------------------
-- Admin helper: `private` schema stays hidden from PostgREST, but
-- `authenticated` needs USAGE so RLS policies and storage policies can call it.
-- -----------------------------------------------------------------------------
create or replace function private.is_admin()
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
    select exists (
        select 1
        from public.profiles
        where id = (select auth.uid())
            and role = 'admin'
    );
$$;

revoke all on function private.is_admin() from public;
grant usage on schema private to authenticated;
grant execute on function private.is_admin() to authenticated;

-- `private.app_secrets` remains fully locked down for every client role.
revoke all on private.app_secrets from public, anon, authenticated;

-- -----------------------------------------------------------------------------
-- Table privileges (RLS decides which rows; privileges decide which verbs).
-- -----------------------------------------------------------------------------
grant select on public.places to anon, authenticated;
grant insert, update, delete on public.places to authenticated;

grant select on public.place_ratings to anon, authenticated;
grant insert, update, delete on public.place_ratings to authenticated;

grant select on public.profiles to authenticated;
grant insert, update on public.profiles to authenticated;

grant select, insert, delete on public.saved_places to authenticated;

grant select on public.place_rankings_view to anon, authenticated;

-- -----------------------------------------------------------------------------
-- RLS policies: public.profiles
-- -----------------------------------------------------------------------------
drop policy if exists profiles_select_authenticated on public.profiles;
create policy profiles_select_authenticated
    on public.profiles
    for select
    to authenticated
    using (true);

drop policy if exists profiles_insert_self on public.profiles;
create policy profiles_insert_self
    on public.profiles
    for insert
    to authenticated
    with check ((select auth.uid()) = id and role = 'user');

drop policy if exists profiles_update_self on public.profiles;
create policy profiles_update_self
    on public.profiles
    for update
    to authenticated
    using ((select auth.uid()) = id)
    with check ((select auth.uid()) = id);

-- No DELETE policy: profiles are removed only by cascading auth.users deletion.

-- -----------------------------------------------------------------------------
-- RLS policies: public.places
-- -----------------------------------------------------------------------------
drop policy if exists places_select_public on public.places;
create policy places_select_public
    on public.places
    for select
    to anon, authenticated
    using (true);

drop policy if exists places_insert_admin on public.places;
create policy places_insert_admin
    on public.places
    for insert
    to authenticated
    with check ((select private.is_admin()));

drop policy if exists places_update_admin on public.places;
create policy places_update_admin
    on public.places
    for update
    to authenticated
    using ((select private.is_admin()))
    with check ((select private.is_admin()));

drop policy if exists places_delete_admin on public.places;
create policy places_delete_admin
    on public.places
    for delete
    to authenticated
    using ((select private.is_admin()));

-- -----------------------------------------------------------------------------
-- RLS policies: public.place_ratings
-- -----------------------------------------------------------------------------
drop policy if exists place_ratings_select_public on public.place_ratings;
create policy place_ratings_select_public
    on public.place_ratings
    for select
    to anon, authenticated
    using (true);

drop policy if exists place_ratings_insert_self on public.place_ratings;
create policy place_ratings_insert_self
    on public.place_ratings
    for insert
    to authenticated
    with check ((select auth.uid()) = user_id);

drop policy if exists place_ratings_update_self on public.place_ratings;
create policy place_ratings_update_self
    on public.place_ratings
    for update
    to authenticated
    using ((select auth.uid()) = user_id)
    with check ((select auth.uid()) = user_id);

drop policy if exists place_ratings_delete_self on public.place_ratings;
create policy place_ratings_delete_self
    on public.place_ratings
    for delete
    to authenticated
    using ((select auth.uid()) = user_id);

-- -----------------------------------------------------------------------------
-- RLS policies: public.saved_places (no UPDATE policy by design)
-- -----------------------------------------------------------------------------
drop policy if exists saved_places_select_self on public.saved_places;
create policy saved_places_select_self
    on public.saved_places
    for select
    to authenticated
    using ((select auth.uid()) = user_id);

drop policy if exists saved_places_insert_self on public.saved_places;
create policy saved_places_insert_self
    on public.saved_places
    for insert
    to authenticated
    with check ((select auth.uid()) = user_id);

drop policy if exists saved_places_delete_self on public.saved_places;
create policy saved_places_delete_self
    on public.saved_places
    for delete
    to authenticated
    using ((select auth.uid()) = user_id);

-- -----------------------------------------------------------------------------
-- RPC: public.verify_admin_code(p_code text) -> boolean
-- Compares the submitted code against `private.app_secrets` server-side.
-- -----------------------------------------------------------------------------
create or replace function public.verify_admin_code(p_code text)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
    select case
        when p_code is null or length(trim(p_code)) = 0 then false
        else exists (
            select 1
            from private.app_secrets
            where key = 'admin_access_code'
                and value = p_code
        )
    end;
$$;

revoke all on function public.verify_admin_code(text) from public;
grant execute on function public.verify_admin_code(text) to anon, authenticated;

-- -----------------------------------------------------------------------------
-- RPC: public.promote_to_admin(p_code text) -> boolean
-- Self-promotes the calling user to `admin` when the code is valid. The
-- `app.allow_role_change` setting exempts this one statement from
-- `public.prevent_role_escalation()`.
-- -----------------------------------------------------------------------------
create or replace function public.promote_to_admin(p_code text)
returns boolean
language plpgsql
security definer
set search_path = ''
as $$
declare
    v_user_id uuid := (select auth.uid());
begin
    if v_user_id is null then
        return false;
    end if;

    if not public.verify_admin_code(p_code) then
        return false;
    end if;

    perform set_config('app.allow_role_change', 'true', true);

    update public.profiles
    set role = 'admin'
    where id = v_user_id;

    return true;
end;
$$;

revoke all on function public.promote_to_admin(text) from public, anon;
grant execute on function public.promote_to_admin(text) to authenticated;

-- -----------------------------------------------------------------------------
-- RPC: public.resolve_username_email(p_username text) -> text
-- Lets the sign-in flow map a username to its email without exposing the
-- `auth.users` table to the browser.
-- -----------------------------------------------------------------------------
create or replace function public.resolve_username_email(p_username text)
returns text
language sql
stable
security definer
set search_path = ''
as $$
    select u.email
    from auth.users as u
    join public.profiles as p on p.id = u.id
    where p_username is not null
        and trim(p_username) <> ''
        and lower(p.username) = lower(trim(p_username))
    limit 1;
$$;

revoke all on function public.resolve_username_email(text) from public;
grant execute on function public.resolve_username_email(text) to anon, authenticated;
