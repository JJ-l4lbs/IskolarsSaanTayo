# Review Log: [FEAT-004] Supabase Schema, RLS Policies, Admin RPCs & Seed Pipeline

## Round 1 (2026-12-22)

- **Reviewed Branch / State:** Uncommitted working tree on `feat/supabase-schema-rls-and-seed`
- **Verdict:** **PASS**

### Scope Check
- All 9 created/modified implementation files match Section 2 (Allowed File Scope) of `docs/specs/FEAT-004-supabase-schema-rls-and-seed.md` 1:1:
  - `supabase/config.toml`
  - `supabase/README.md`
  - `supabase/migrations/20261222000001_initial_schema.sql`
  - `supabase/migrations/20261222000002_rls_and_rpcs.sql`
  - `supabase/migrations/20261222000003_storage_place_images.sql`
  - `supabase/seed.sql`
  - `scripts/seed-places-from-json.mjs`
  - `IskolarsSaanTayo.Tests/Supabase/SchemaValidationTests.cs`
  - `AGENTS.md` (Directory Map additions only)
- Planning artifacts (`docs/specs/FEAT-004-supabase-schema-rls-and-seed.md`, `docs/adr/ADR-003-supabase-backend-rls-and-storage.md`) remain untouched in the working tree. No secrets or build artifacts (`bin/`, `obj/`, `z-temp/`, `.env`) are staged or untracked.

### Verification Gates
- `dotnet build IskolarsSaanTayo.slnx` — **PASS** (`0 Warning(s)`, `0 Error(s)`, exit code `0`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — **PASS** (`119` passed, `0` failed, `0` skipped — includes 11 new `SchemaValidationTests` cases, exit code `0`)
- `node scripts/seed-places-from-json.mjs --dry-run` — **PASS** (exit code `0`; emitted sanitized `insert into public.places ... on conflict (id) do nothing;` for 3 legacy records with expected coordinate fallback warnings and no network/secrets)
- `node scripts/seed-places-from-json.mjs --apply` (with `SUPABASE_URL` and `SUPABASE_SERVICE_ROLE_KEY` unset) — **PASS** (exited cleanly with code `1` and clear env-var guidance)
- **Targeted UI & Functional Verification:** `N/A — non-UI spec` (backend/database/storage spec)

### Findings
- **Critical:** None
- **Major:** None
- **Minor:** None
- **Informational:**
  - `supabase/migrations/20261222000002_rls_and_rpcs.sql:232-238` (`Confirmed`) — `public.promote_to_admin` returns `true` unconditionally after the `UPDATE public.profiles` statement. Because `public.handle_new_user` creates a profile row on signup, every authenticated user has a matching row in normal operation; returning `found` instead of `true` is an optional hardening improvement for a future pass if a profile row were ever absent.

### Approved Scope Expansions
- None
