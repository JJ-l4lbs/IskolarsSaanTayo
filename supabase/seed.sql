-- =============================================================================
-- Seed data for Iskolar's Saan Tayo?
-- Idempotent: safe to run repeatedly (`supabase db reset`, `supabase start`
-- with `[db.seed] enabled = true`, or pasting into the Supabase SQL Editor).
--
-- Contents:
--   1. Local-dev placeholder `admin_access_code` in `private.app_secrets`.
--   2. Six curated PUP Sta. Mesa sample places with deterministic UUIDs.
--
-- Category, budget and venue_type strings MUST stay byte-identical to
-- `IskolarsSaanTayo.Core/Constants/PlaceConstants.cs` (en-dash U+2013 in the
-- budget ranges, peso sign U+20B1).
-- =============================================================================

-- #############################################################################
-- ##  SECURITY WARNING - READ BEFORE RUNNING AGAINST A PRODUCTION PROJECT  ##
-- #############################################################################
-- The value below is a LOCAL DEVELOPMENT PLACEHOLDER only. It is intentionally
-- not a usable production secret and MUST be replaced before exposing any
-- production Supabase project.
--
-- Rotate the admin access code in the Supabase Dashboard -> SQL Editor:
--
--     update private.app_secrets
--     set value = '<your-new-strong-admin-code>',
--         updated_at = now()
--     where key = 'admin_access_code';
--
-- Never store the production admin access code in this repository, in
-- `supabase/`, in `scripts/`, or in any client bundle.
-- #############################################################################
insert into private.app_secrets (key, value)
values ('admin_access_code', 'CHANGE_ME_LOCAL_ADMIN_CODE')
on conflict (key) do nothing;

-- -----------------------------------------------------------------------------
-- Curated PUP Sta. Mesa sample places (6 rows).
-- All coordinates are within 1 km of PUP Main Campus (14.5975, 121.0107).
-- -----------------------------------------------------------------------------
insert into public.places (
    id,
    name,
    category,
    description,
    photo_url,
    budget,
    venue_type,
    has_wifi,
    has_charging,
    accepts_cash,
    accepts_online_payment,
    latitude,
    longitude,
    address
)
values
    (
        '3f6c1e42-9b7a-4c1d-8f2e-6a5b4c3d2e10',
        'Kapehan ni Isko',
        'Study Nook',
        'Quiet air-conditioned coffee shop along Teresa St. with long tables and outlets, a favorite for thesis writing and group reviews.',
        '',
        'Petsa de Peligro (₱1–100)',
        'Air-Conditioned',
        true,
        true,
        true,
        false,
        14.5989,
        121.0112,
        'Teresa St., Sta. Mesa, Manila'
    ),
    (
        '7a2d5c81-4e3b-4f9a-9c6d-2b1e0f3a4c55',
        'Teresa Street Grill',
        'Food Trip',
        'Open-air street food stall serving budget student meals and grilled favorites a short walk from the PUP Main Gate.',
        '',
        'Sakto Lang (₱100–150)',
        'Open Air',
        false,
        false,
        true,
        false,
        14.5994,
        121.0126,
        'Teresa St., Sta. Mesa, Manila'
    ),
    (
        'c4e8b1a7-2d5f-4a63-b0c9-8d7e6f5a4b32',
        'Anonas Corner Cafe',
        'Chill & Fun',
        'Cozy hangout spot near Anonas St. with board games, milk tea and dessert plates for barkada catch-ups after class.',
        '',
        'Treat Yourself (₱150+)',
        'Air-Conditioned',
        true,
        false,
        true,
        true,
        14.6002,
        121.0093,
        'Anonas St., Sta. Mesa, Manila'
    ),
    (
        '1d9f3a6b-8c2e-4b57-a1f4-3e2d1c0b9a88',
        'Pureza Study Hub',
        'Study Nook',
        'Air-conditioned co-working and study cafe along Pureza with hourly seats, fast Wi-Fi and printing services.',
        '',
        'Sakto Lang (₱100–150)',
        'Air-Conditioned',
        true,
        true,
        true,
        true,
        14.5941,
        121.0101,
        'Pureza St., Sta. Mesa, Manila'
    ),
    (
        '5b7e2c94-6a1d-4e8f-b3c2-9f8e7d6c5b44',
        'Mesa View Tambayan',
        'Chill & Fun',
        'Open-air tambayan with affordable snacks and cold drinks, a go-to spot for unwinding after org meetings.',
        '',
        'Petsa de Peligro (₱1–100)',
        'Open Air',
        false,
        false,
        true,
        false,
        14.5962,
        121.0143,
        'Old Sta. Mesa, Manila'
    ),
    (
        '9c1a4f7d-3e6b-4d28-8a5f-0c9b8a7d6e11',
        'Hipodromo Hangout',
        'Food Trip',
        'Open-air weekend food garden along Hipodromo offering sharing platters and bottomless iced tea for groups.',
        '',
        'Treat Yourself (₱150+)',
        'Open Air',
        true,
        true,
        true,
        true,
        14.6010,
        121.0134,
        'Hipodromo, Sta. Mesa, Manila'
    )
on conflict (id) do nothing;
