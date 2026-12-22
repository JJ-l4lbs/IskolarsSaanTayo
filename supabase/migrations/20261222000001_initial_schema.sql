-- =============================================================================
-- Migration 20261222000001: Initial schema
-- Project: Iskolar's Saan Tayo?
-- Related ADR: docs/adr/ADR-003-supabase-backend-rls-and-storage.md
-- Related spec: docs/specs/FEAT-004-supabase-schema-rls-and-seed.md
--
-- Creates the unexposed `private` schema, the application tables
-- (`profiles`, `places`, `place_ratings`, `saved_places`), supporting indexes,
-- `updated_at` / signup / role-escalation triggers, and the
-- `place_rankings_view` aggregate view.
--
-- Category, budget and venue type CHECK constraints MUST stay byte-identical
-- to `IskolarsSaanTayo.Core/Constants/PlaceConstants.cs` (note the en-dash
-- U+2013 in the budget ranges and the peso sign U+20B1).
-- =============================================================================

-- -----------------------------------------------------------------------------
-- Private schema: never exposed through PostgREST.
-- -----------------------------------------------------------------------------
create schema if not exists private;

revoke all on schema private from public, anon, authenticated;

create table if not exists private.app_secrets (
    key text primary key,
    value text not null,
    updated_at timestamptz not null default now()
);

revoke all on private.app_secrets from public, anon, authenticated;

-- -----------------------------------------------------------------------------
-- public.profiles
-- -----------------------------------------------------------------------------
create table if not exists public.profiles (
    id uuid primary key references auth.users (id) on delete cascade,
    username text not null,
    display_name text not null default '',
    bio text not null default '',
    role text not null default 'user' check (role in ('user', 'admin')),
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now()
);

-- -----------------------------------------------------------------------------
-- public.places
-- -----------------------------------------------------------------------------
create table if not exists public.places (
    id uuid primary key default gen_random_uuid(),
    name text not null check (length(trim(name)) > 0),
    category text not null check (category in ('Chill & Fun', 'Study Nook', 'Food Trip')),
    description text not null default '',
    photo_url text not null default '',
    budget text not null check (budget in ('Petsa de Peligro (₱1–100)', 'Sakto Lang (₱100–150)', 'Treat Yourself (₱150+)')),
    venue_type text not null check (venue_type in ('Air-Conditioned', 'Open Air')),
    has_wifi boolean not null default false,
    has_charging boolean not null default false,
    accepts_cash boolean not null default false,
    accepts_online_payment boolean not null default false,
    latitude double precision not null check (latitude between -90 and 90),
    longitude double precision not null check (longitude between -180 and 180),
    address text not null default '',
    created_by uuid references public.profiles (id) on delete set null,
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now()
);

-- -----------------------------------------------------------------------------
-- public.place_ratings
-- -----------------------------------------------------------------------------
create table if not exists public.place_ratings (
    id uuid primary key default gen_random_uuid(),
    place_id uuid not null references public.places (id) on delete cascade,
    user_id uuid not null references public.profiles (id) on delete cascade,
    stars int not null check (stars between 1 and 5),
    comment text not null default '',
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now(),
    unique (place_id, user_id)
);

-- -----------------------------------------------------------------------------
-- public.saved_places
-- -----------------------------------------------------------------------------
create table if not exists public.saved_places (
    user_id uuid not null references public.profiles (id) on delete cascade,
    place_id uuid not null references public.places (id) on delete cascade,
    created_at timestamptz not null default now(),
    primary key (user_id, place_id)
);

-- -----------------------------------------------------------------------------
-- Indexes: foreign keys, RLS filter columns and case-insensitive usernames.
-- -----------------------------------------------------------------------------
create unique index if not exists profiles_username_lower_uidx on public.profiles (lower(username));
create index if not exists places_category_idx on public.places (category);
create index if not exists places_created_by_idx on public.places (created_by);
create index if not exists place_ratings_place_id_idx on public.place_ratings (place_id);
create index if not exists place_ratings_user_id_idx on public.place_ratings (user_id);
create index if not exists saved_places_place_id_idx on public.saved_places (place_id);

-- -----------------------------------------------------------------------------
-- Trigger function: stamp updated_at on every row update.
-- -----------------------------------------------------------------------------
create or replace function public.set_updated_at()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
    new.updated_at = now();
    return new;
end;
$$;

drop trigger if exists profiles_set_updated_at on public.profiles;
create trigger profiles_set_updated_at
    before update on public.profiles
    for each row
    execute function public.set_updated_at();

drop trigger if exists places_set_updated_at on public.places;
create trigger places_set_updated_at
    before update on public.places
    for each row
    execute function public.set_updated_at();

drop trigger if exists place_ratings_set_updated_at on public.place_ratings;
create trigger place_ratings_set_updated_at
    before update on public.place_ratings
    for each row
    execute function public.set_updated_at();

-- -----------------------------------------------------------------------------
-- Trigger function: create a matching public.profiles row on signup.
-- Usernames are normalized to lowercase; a deterministic fallback derived from
-- the email prefix and the user id is used when signup metadata is missing.
-- -----------------------------------------------------------------------------
create or replace function public.handle_new_user()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
declare
    v_username text;
    v_display_name text;
begin
    v_username := lower(trim(coalesce(new.raw_user_meta_data ->> 'username', '')));

    if v_username = '' then
        v_username := lower(
            regexp_replace(
                split_part(coalesce(new.email, 'user'), '@', 1),
                '[^a-zA-Z0-9_]+',
                '',
                'g'
            )
        ) || '_' || left(new.id::text, 8);
    end if;

    v_display_name := coalesce(nullif(trim(new.raw_user_meta_data ->> 'display_name'), ''), v_username);

    insert into public.profiles (id, username, display_name, role)
    values (new.id, v_username, v_display_name, 'user')
    on conflict (id) do nothing;

    return new;
end;
$$;

drop trigger if exists on_auth_user_created on auth.users;
create trigger on_auth_user_created
    after insert on auth.users
    for each row
    execute function public.handle_new_user();

-- -----------------------------------------------------------------------------
-- Trigger function: block direct profile role escalation from clients.
-- Operators (postgres / supabase_admin / service_role) and server-side RPCs
-- that set `app.allow_role_change` are exempt.
-- -----------------------------------------------------------------------------
create or replace function public.prevent_role_escalation()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
    if new.role is distinct from old.role
        and coalesce(current_setting('app.allow_role_change', true), '') <> 'true'
        and current_user not in ('postgres', 'supabase_admin', 'service_role')
    then
        raise exception 'Updating profile role directly is not permitted';
    end if;

    return new;
end;
$$;

drop trigger if exists profiles_prevent_role_escalation on public.profiles;
create trigger profiles_prevent_role_escalation
    before update on public.profiles
    for each row
    execute function public.prevent_role_escalation();

-- -----------------------------------------------------------------------------
-- Rankings view: places joined with aggregated rating statistics.
-- `security_invoker = true` makes the view respect the caller's RLS policies
-- on `public.places` and `public.place_ratings`.
-- -----------------------------------------------------------------------------
create or replace view public.place_rankings_view
with (security_invoker = true)
as
select
    p.*,
    coalesce(round(avg(r.stars)::numeric, 2), 0)::numeric(3, 2) as average_rating,
    count(r.id)::int as review_count
from public.places as p
left join public.place_ratings as r on r.place_id = p.id
group by p.id;
