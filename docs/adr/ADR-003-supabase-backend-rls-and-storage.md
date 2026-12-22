---
status: active
project: IskolarsSaanTayo
updated: 2026-12-22
---

# ADR-003: Supabase PostgreSQL, Row Level Security, Server-Side Admin RPCs & Storage

## Context
Following [ADR-001](ADR-001-extract-core-domain-library.md) and [ADR-002](ADR-002-blazor-wasm-and-tailwind-v4-architecture.md), the Blazor WebAssembly companion (`IskolarsSaanTayo.Web`) runs entirely in the user's browser as static assets served from Vercel's CDN without a custom ASP.NET backend server. The legacy WPF desktop app stores data in local JSON files (`data/`), compares plaintext passwords, checks a hardcoded `"ISKOLAR"` admin secret in `Services/AdminAuthService.cs`, and reads images from `data/place-images/`. Exposing those patterns in a browser-delivered WASM binary would leak admin credentials and allow unauthorized writes.

## Decision
- **Relational Schema & Rankings View:** Store web data in Supabase PostgreSQL across four tables (`public.profiles`, `public.places`, `public.place_ratings`, `public.saved_places`) with foreign-key and RLS-column indexes, `updated_at` triggers, an `auth.users` signup trigger (`handle_new_user`), and a `security_invoker = true` `public.place_rankings_view` aggregating average stars and review counts.
- **Database-Enforced Row Level Security (RLS):** Enable RLS on all public tables and `private.app_secrets`, wrapping `auth.uid()` as `(select auth.uid())` and `private.is_admin()` as `(select private.is_admin())` for Postgres initPlan caching. Attach a `prevent_role_escalation` trigger on `public.profiles` so clients cannot update `role` directly.
- **Server-Side Admin Verification & Promotion (`SECURITY DEFINER` RPCs):** Store the admin access code in an unexposed `private.app_secrets` table and expose `verify_admin_code(p_code)`, `promote_to_admin(p_code)`, and `resolve_username_email(p_username)` as `SECURITY DEFINER` functions with `search_path = ''`, eliminating hardcoded admin secrets from client WASM binaries.
- **Object Storage:** Store place photos in a public-read, admin-write Supabase Storage bucket (`place-images`, 5 MB limit, `image/jpeg`, `image/png`, `image/webp`).

## Consequences
- **Benefits:** Zero custom API server to deploy or maintain; authorization, role protection, and file upload rules are enforced server-side by PostgreSQL/Supabase regardless of client manipulation; schema constraints align 1:1 with `IskolarsSaanTayo.Core` constants.
- **Constraints / Trade-offs:** `SUPABASE_SERVICE_ROLE_KEY` must never be bundled into `IskolarsSaanTayo.Web` (used only by operator/CI scripts such as `scripts/seed-places-from-json.mjs --apply`); operators must set the production `admin_access_code` in `private.app_secrets` via Supabase SQL Editor after running migrations.
