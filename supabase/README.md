# Supabase Backend — Schema, RLS, Storage & Seed

This directory contains the versioned Supabase PostgreSQL backend for the Blazor
WebAssembly companion app:

- `config.toml` — minimal Supabase CLI configuration (`project_id = "iskolars-saan-tayo"`), with `[db.seed]` enabled so `supabase start` / `supabase db reset` load `seed.sql`.
- `migrations/20261222000001_initial_schema.sql` — `private` schema + `private.app_secrets`, `public.profiles`, `public.places`, `public.place_ratings`, `public.saved_places`, indexes, `updated_at` / signup / role-escalation triggers, and the `security_invoker = true` `public.place_rankings_view`.
- `migrations/20261222000002_rls_and_rpcs.sql` — Row Level Security policies and the `SECURITY DEFINER` RPCs (`verify_admin_code`, `promote_to_admin`, `resolve_username_email`) plus `private.is_admin()`.
- `migrations/20261222000003_storage_place_images.sql` — the public-read, admin-write `place-images` Storage bucket (5 MB limit, JPEG/PNG/WebP).
- `seed.sql` — idempotent local-development placeholder admin code and six curated PUP Sta. Mesa sample places.

Related documents:

- `docs/adr/ADR-003-supabase-backend-rls-and-storage.md`
- `docs/specs/FEAT-004-supabase-schema-rls-and-seed.md`

> **Never commit real secrets.** `private.app_secrets.admin_access_code` is a
> database-side value, not a repository value. The placeholder in `seed.sql`
> (`CHANGE_ME_LOCAL_ADMIN_CODE`) is for local development only.

---

## 1. Apply Migrations

### Option A — Supabase CLI (recommended)

```bash
supabase link --project-ref <your-project-ref>
supabase db push
```

`supabase db push` applies the three files in `migrations/` in timestamp order.
Local development also works offline:

```bash
supabase start          # applies migrations + seed.sql automatically
supabase db reset       # re-applies everything from scratch
```

Or paste `seed.sql` into the local database after a push:

```bash
supabase db push
psql "$(supabase status -o env | grep SUPABASE_DB_URL | cut -d= -f2)" -f supabase/seed.sql
```

### Option B — Supabase Dashboard SQL Editor

Open **Dashboard → SQL Editor** and run, in order:

1. `migrations/20261222000001_initial_schema.sql`
2. `migrations/20261222000002_rls_and_rpcs.sql`
3. `migrations/20261222000003_storage_place_images.sql`
4. `seed.sql` *(optional — local/sample data only; skip on production or edit the placeholder first)*

Each migration is safe to run against a freshly created project. The seed is
idempotent (`on conflict ... do nothing`).

---

## 2. Rotate the Admin Access Code

The admin access code lives **only** in `private.app_secrets` (unexposed to
PostgREST; all privileges revoked from `public`, `anon`, and `authenticated`).
Clients verify a code via `public.verify_admin_code(p_code)` and self-promote
via `public.promote_to_admin(p_code)`; neither returns or stores the code in the
browser bundle.

After applying the migrations to a production project, replace the local
placeholder immediately in **Dashboard → SQL Editor**:

```sql
update private.app_secrets
set value = '<your-new-strong-admin-code>',
    updated_at = now()
where key = 'admin_access_code';
```

Guidelines:

- Use a long, random, unique value (e.g. a password-manager generated secret).
- Do **not** reuse the legacy desktop admin code.
- Share the code out-of-band only with intended admins.
- To rotate later, re-run the same `update` statement. Revoke admin rights with
  `update public.profiles set role = 'user' where id = '<user-uuid>';`.
- Prefer `service_role`/Dashboard SQL for the `update`; the
  `prevent_role_escalation` trigger does not block it because it runs as an
  operator role.

---

## 3. Seed Legacy JSON Data (`scripts/seed-places-from-json.mjs`)

The legacy desktop WPF app stored places in `data/places/places.json` (a
dictionary keyed by `placeId`, usually without coordinates) and images in
`data/place-images/`. The zero-dependency Node.js (>= 22) helper migrates those
fixtures into `public.places` and the `place-images` bucket.

### Preview (default, safe)

```bash
node scripts/seed-places-from-json.mjs --dry-run
```

- Prints a sanitized `insert into public.places (...) values (...) on conflict (id) do nothing;` preview to stdout.
- Makes **no** network calls and requires **no** environment variables.
- Missing `latitude`/`longitude` default to PUP Main Campus (`14.5975, 121.0107`) with a warning on stderr; missing `photoUrl`/`address` default to `''`.

### Apply

Set the project credentials in your shell (never commit them, never add them to
`IskolarsSaanTayo.Web`):

```powershell
$env:SUPABASE_URL = "https://<your-project-ref>.supabase.co"
$env:SUPABASE_SERVICE_ROLE_KEY = "<service-role-key-from-dashboard>"
node scripts/seed-places-from-json.mjs --apply
```

```bash
export SUPABASE_URL="https://<your-project-ref>.supabase.co"
export SUPABASE_SERVICE_ROLE_KEY="<service-role-key-from-dashboard>"
node scripts/seed-places-from-json.mjs --apply
```

`--apply`:

1. Ensures `SUPABASE_URL` and `SUPABASE_SERVICE_ROLE_KEY` are set; exits non-zero with a clear message otherwise.
2. Uploads every referenced image found in `data/place-images/` to the `place-images` bucket (upsert, inferred `image/jpeg` / `image/png` / `image/webp` content type) and rewrites `photo_url` to the public object URL.
3. Upserts all rows through PostgREST (`POST /rest/v1/places?on_conflict=id`, `Prefer: resolution=merge-duplicates`) using the exact `PlaceConstants` category/budget/venue-type strings.

The service role key bypasses Row Level Security. Treat it as a server-side
operator secret and rotate it immediately if it is ever exposed.

---

## 4. Schema Reference (quick)

| Table | Purpose | RLS summary |
| --- | --- | --- |
| `public.profiles` | One row per `auth.users` account (auto-created by `handle_new_user`), `role` in `user`/`admin` | Read: authenticated; insert/update: self only, `role` forced to `user` on insert and protected by `prevent_role_escalation`; no delete |
| `public.places` | Campus-area places | Read: anon + authenticated; writes: admin only (`private.is_admin()`) |
| `public.place_ratings` | 1–5 star reviews, one per user per place | Read: anon + authenticated; writes: owning user only |
| `public.saved_places` | Per-user saved place list | All operations: owning user only; no update |
| `private.app_secrets` | Server-only secrets (`admin_access_code`) | RLS enabled, zero client privileges |
| `public.place_rankings_view` | Places + `average_rating` + `review_count` | `security_invoker = true` (inherits table RLS) |

Storage bucket `place-images`: public read; insert/update/delete limited to
`authenticated` users where `private.is_admin()` is true; 5 MB max file size;
MIME allow-list `image/jpeg`, `image/png`, `image/webp`.

Static alignment with `IskolarsSaanTayo.Core` (constants, coordinates, RLS,
`security_invoker`, and secret scanning) is enforced by
`IskolarsSaanTayo.Tests/Supabase/SchemaValidationTests.cs` via `dotnet test`.
