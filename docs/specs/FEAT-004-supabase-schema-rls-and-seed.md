# Spec: [FEAT-004] Supabase Schema, RLS Policies, Admin RPCs & Seed Pipeline
- **Status:** Ready for OpenCode
- **Branch:** `feat/supabase-schema-rls-and-seed`
- **Depends on:** `docs/specs/FEAT-002-extract-core-domain-library.md`
- **Related ADR:** `docs/adr/ADR-003-supabase-backend-rls-and-storage.md`

## 1. Objective
Create the versioned Supabase PostgreSQL schema (`profiles`, `places`, `place_ratings`, `saved_places`, and `place_rankings_view`), Row Level Security (RLS) policies, `SECURITY DEFINER` admin verification/promotion and username-resolution RPCs, the public-read/admin-write `place-images` Storage bucket, an idempotent SQL seed plus Node.js data-migration helper from `data/places/places.json`, and automated xUnit static validation tests verifying alignment with `IskolarsSaanTayo.Core`.

## 2. Allowed File Scope
- `supabase/config.toml` (create)
- `supabase/README.md` (create)
- `supabase/migrations/20261222000001_initial_schema.sql` (create)
- `supabase/migrations/20261222000002_rls_and_rpcs.sql` (create)
- `supabase/migrations/20261222000003_storage_place_images.sql` (create)
- `supabase/seed.sql` (create)
- `scripts/seed-places-from-json.mjs` (create)
- `IskolarsSaanTayo.Tests/Supabase/SchemaValidationTests.cs` (create)
- `AGENTS.md` (modify — document `supabase/` and `scripts/` in Directory Map)

## 3. Technical Requirements & Edge Cases
- **Supabase Local Config (`supabase/config.toml`):**
  - [ ] Minimal valid Supabase CLI config (`project_id = "iskolars-saan-tayo"`) with `[db.seed]` `enabled = true` and `sql_paths = ["./seed.sql"]`.
- **Migration 1 — Initial Schema (`supabase/migrations/20261222000001_initial_schema.sql`):**
  - [ ] Create `private` schema (`create schema if not exists private; revoke all on schema private from public, anon, authenticated;`) and `private.app_secrets` (`key text primary key`, `value text not null`, `updated_at timestamptz not null default now()`). Revoke all privileges on `private.app_secrets` from `public, anon, authenticated`.
  - [ ] Create `public.profiles`:
    - `id uuid primary key references auth.users(id) on delete cascade`
    - `username text not null`
    - `display_name text not null default ''`
    - `bio text not null default ''`
    - `role text not null default 'user' check (role in ('user', 'admin'))`
    - `created_at timestamptz not null default now()`
    - `updated_at timestamptz not null default now()`
  - [ ] Create `public.places`:
    - `id uuid primary key default gen_random_uuid()`
    - `name text not null check (length(trim(name)) > 0)`
    - `category text not null check (category in ('Chill & Fun', 'Study Nook', 'Food Trip'))` (exact match to `PlaceConstants.Categories`)
    - `description text not null default ''`
    - `photo_url text not null default ''`
    - `budget text not null check (budget in ('Petsa de Peligro (₱1–100)', 'Sakto Lang (₱100–150)', 'Treat Yourself (₱150+)'))` (exact match to `PlaceConstants.Budgets`, using en-dash `–` U+2013 and peso sign `₱`)
    - `venue_type text not null check (venue_type in ('Air-Conditioned', 'Open Air'))` (exact match to `PlaceConstants.VenueTypes`)
    - `has_wifi boolean not null default false`
    - `has_charging boolean not null default false`
    - `accepts_cash boolean not null default false`
    - `accepts_online_payment boolean not null default false`
    - `latitude double precision not null check (latitude between -90 and 90)`
    - `longitude double precision not null check (longitude between -180 and 180)`
    - `address text not null default ''`
    - `created_by uuid references public.profiles(id) on delete set null`
    - `created_at timestamptz not null default now()`
    - `updated_at timestamptz not null default now()`
  - [ ] Create `public.place_ratings`:
    - `id uuid primary key default gen_random_uuid()`
    - `place_id uuid not null references public.places(id) on delete cascade`
    - `user_id uuid not null references public.profiles(id) on delete cascade`
    - `stars int not null check (stars between 1 and 5)`
    - `comment text not null default ''`
    - `created_at timestamptz not null default now()`
    - `updated_at timestamptz not null default now()`
    - `unique (place_id, user_id)`
  - [ ] Create `public.saved_places`:
    - `user_id uuid not null references public.profiles(id) on delete cascade`
    - `place_id uuid not null references public.places(id) on delete cascade`
    - `created_at timestamptz not null default now()`
    - `primary key (user_id, place_id)`
  - [ ] **Indexes (foreign keys, RLS columns, case-insensitive username):**
    - `create unique index profiles_username_lower_uidx on public.profiles (lower(username));`
    - `create index places_category_idx on public.places (category);`
    - `create index places_created_by_idx on public.places (created_by);`
    - `create index place_ratings_place_id_idx on public.place_ratings (place_id);`
    - `create index place_ratings_user_id_idx on public.place_ratings (user_id);`
    - `create index saved_places_place_id_idx on public.saved_places (place_id);`
  - [ ] **Triggers:**
    - `public.set_updated_at()` (`language plpgsql set search_path = ''`) attached `before update` on `public.profiles`, `public.places`, and `public.place_ratings`.
    - `public.handle_new_user()` (`language plpgsql security definer set search_path = ''`) attached `after insert on auth.users` to insert a `public.profiles` row with `id = new.id`, normalized lowercase `username` from `new.raw_user_meta_data->>'username'` (falling back to sanitized email prefix + `_` + `left(new.id::text, 8)` if missing), `display_name` from `coalesce(nullif(trim(new.raw_user_meta_data->>'display_name'), ''), username)`, and `role = 'user'`.
    - `public.prevent_role_escalation()` (`language plpgsql set search_path = ''`) attached `before update on public.profiles`: if `new.role is distinct from old.role` and `coalesce(current_setting('app.allow_role_change', true), '') <> 'true'` and `current_user not in ('postgres', 'supabase_admin', 'service_role')`, raise an exception `'Updating profile role directly is not permitted'`.
  - [ ] **Rankings View:**
    - `public.place_rankings_view` created with `with (security_invoker = true)` so underlying table RLS is respected:
      - Selects all columns of `public.places`, plus `coalesce(round(avg(r.stars)::numeric, 2), 0)::numeric(3,2) as average_rating` and `count(r.id)::int as review_count`.
- **Migration 2 — RLS Policies & RPCs (`supabase/migrations/20261222000002_rls_and_rpcs.sql`):**
  - [ ] Enable RLS on `private.app_secrets`, `public.profiles`, `public.places`, `public.place_ratings`, and `public.saved_places`.
  - [ ] Helper `private.is_admin()` (`returns boolean language sql stable security definer set search_path = ''`) checking `exists (select 1 from public.profiles where id = (select auth.uid()) and role = 'admin')`. Grant `usage on schema private to authenticated;` and `execute on function private.is_admin() to authenticated;` (while keeping `private` unexposed to PostgREST and all privileges on `private.app_secrets` revoked from `public, anon, authenticated`).
  - [ ] All RLS policies MUST wrap `auth.uid()` as `(select auth.uid())` and `private.is_admin()` as `(select private.is_admin())` for Postgres initPlan caching:
    - `profiles`: `SELECT` for `authenticated` (`using (true)`), `INSERT` for `authenticated` (`with check ((select auth.uid()) = id and role = 'user')`), `UPDATE` for `authenticated` (`using ((select auth.uid()) = id) with check ((select auth.uid()) = id)`), no `DELETE` policy.
    - `places`: `SELECT` for `anon, authenticated` (`using (true)`), `INSERT`/`UPDATE`/`DELETE` for `authenticated` using/checking `(select private.is_admin())`.
    - `place_ratings`: `SELECT` for `anon, authenticated` (`using (true)`), `INSERT` for `authenticated` (`with check ((select auth.uid()) = user_id)`), `UPDATE` for `authenticated` (`using ((select auth.uid()) = user_id) with check ((select auth.uid()) = user_id)`), `DELETE` for `authenticated` (`using ((select auth.uid()) = user_id)`).
    - `saved_places`: `SELECT`/`INSERT`/`DELETE` for `authenticated` scoped to `(select auth.uid()) = user_id`, no `UPDATE` policy.
  - [ ] `SECURITY DEFINER` RPCs (all with `set search_path = ''`):
    - `public.verify_admin_code(p_code text) returns boolean`: returns `false` if `p_code is null` or empty; otherwise returns `exists (select 1 from private.app_secrets where key = 'admin_access_code' and value = p_code)`. Revoke from `public`; grant `execute` to `anon, authenticated`.
    - `public.promote_to_admin(p_code text) returns boolean`: requires `(select auth.uid()) is not null` and `public.verify_admin_code(p_code)` is `true`; executes `perform set_config('app.allow_role_change', 'true', true);`, updates `public.profiles set role = 'admin' where id = (select auth.uid())`, returns `true` (else `false`). Revoke from `public, anon`; grant `execute` to `authenticated`.
    - `public.resolve_username_email(p_username text) returns text`: returns `u.email` from `auth.users u join public.profiles p on p.id = u.id where lower(p.username) = lower(trim(p_username))` (or `null` if blank/not found). Revoke from `public`; grant `execute` to `anon, authenticated`.
- **Migration 3 — Storage Bucket (`supabase/migrations/20261222000003_storage_place_images.sql`):**
  - [ ] Idempotently create `place-images` in `storage.buckets` (`id = 'place-images'`, `name = 'place-images'`, `public = true`, `file_size_limit = 5242880`, `allowed_mime_types = array['image/jpeg', 'image/png', 'image/webp']`) with `on conflict (id) do nothing`.
  - [ ] Policies on `storage.objects`:
    - `SELECT` for `public` (`bucket_id = 'place-images'`).
    - `INSERT`, `UPDATE`, `DELETE` for `authenticated` (`bucket_id = 'place-images' and (select private.is_admin())`).
- **Idempotent Seed (`supabase/seed.sql`):**
  - [ ] Insert a local-dev placeholder admin code (`'CHANGE_ME_LOCAL_ADMIN_CODE'`) into `private.app_secrets` (`key = 'admin_access_code'`) with `on conflict (key) do nothing`, accompanied by a prominent SQL comment instructing operators to update it in Supabase SQL Editor for production (never commit the real production secret or `"ISKOLAR"`).
  - [ ] Seed 6 clean, curated PUP Sta. Mesa sample places with deterministic UUIDs (`on conflict (id) do nothing`), covering all 3 categories (`Chill & Fun`, `Study Nook`, `Food Trip`), all 3 budgets (`Petsa de Peligro (₱1–100)`, `Sakto Lang (₱100–150)`, `Treat Yourself (₱150+)`), both venue types (`Air-Conditioned`, `Open Air`), realistic PUP-area addresses (e.g., Teresa St., Anonas St., Pureza, Sta. Mesa), and coordinates verified within 1 km of PUP Main Campus (`14.5975, 121.0107`).
- **Legacy Data Seed Utility (`scripts/seed-places-from-json.mjs`):**
  - [ ] Zero-dependency ESM script targeting Node.js `>= 22`.
  - [ ] Reads `data/places/places.json` (handling dictionary-keyed JSON format) and `data/place-images/`.
  - [ ] Defaults missing `latitude`/`longitude` to `14.5975, 121.0107` (with console warning) and missing `photoUrl`/`address` to `''`.
  - [ ] Supports `--dry-run` (default: prints sanitized SQL `INSERT ... ON CONFLICT (id) DO NOTHING` preview without network access) and `--apply` (requires `SUPABASE_URL` and `SUPABASE_SERVICE_ROLE_KEY` env vars; uploads existing `data/place-images/` files to `place-images` bucket and upserts places via PostgREST; exits non-zero with clear message if env vars are missing).
- **Documentation (`supabase/README.md` & `AGENTS.md`):**
  - [ ] `supabase/README.md`: Step-by-step instructions to apply migrations via Supabase CLI (`supabase db push` / `supabase start`) or Supabase Dashboard SQL Editor, how to rotate `private.app_secrets.admin_access_code`, and how to run `node scripts/seed-places-from-json.mjs --dry-run` / `--apply`.
  - [ ] `AGENTS.md`: Add `supabase/` and `scripts/` entries to Directory Map.
- **Automated Static Validation Tests (`IskolarsSaanTayo.Tests/Supabase/SchemaValidationTests.cs`):**
  - [ ] Locate repo root relative to test assembly base directory.
  - [ ] Verify all 3 migration files and `supabase/seed.sql` exist and are non-empty.
  - [ ] Parse seeded `INSERT INTO public.places` rows in `supabase/seed.sql` and assert:
    - At least 3 places are seeded, covering every value in `PlaceConstants.Categories`, `PlaceConstants.Budgets`, and `PlaceConstants.VenueTypes`.
    - Every seeded place's category, budget, and venue type is a valid constant in `PlaceConstants`.
    - Every seeded `(latitude, longitude)` passes `CoordinateValidator.IsWithinPupRadius(lat, lng)`.
  - [ ] Assert RLS is enabled on all 4 public tables (`profiles`, `places`, `place_ratings`, `saved_places`) and `private.app_secrets`, and `place_rankings_view` uses `security_invoker = true`.
  - [ ] Assert no file under `supabase/` or `scripts/` contains hardcoded `"ISKOLAR"` or real service-role JWTs (`eyJ...`).

## 4. UI & UX Specification
Not applicable (backend/database/storage spec; no UI changes).

## 5. Acceptance Criteria (Definition of Done)
- [ ] Build passes with 0 errors and 0 warnings (`dotnet build IskolarsSaanTayo.slnx`)
- [ ] All unit tests pass (`dotnet test IskolarsSaanTayo.slnx`), including new `SchemaValidationTests`
- [ ] `node scripts/seed-places-from-json.mjs --dry-run` exits with code 0 and prints valid SQL without network or secrets
- [ ] No secrets or build artifacts committed (`git status` clean of `.env`, keys, `bin/`, `obj/`)

## 6. Assumptions & Open Questions
- Assumes Supabase Postgres 15+ (standard on Supabase Cloud and Supabase CLI) so `with (security_invoker = true)` on views is supported.
- Legacy `data/places/places.json` contains developer test fixtures without coordinates; `supabase/seed.sql` ships clean PUP-area sample places while `scripts/seed-places-from-json.mjs` handles optional legacy JSON import.
