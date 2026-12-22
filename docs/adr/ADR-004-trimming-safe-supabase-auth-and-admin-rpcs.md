---
status: active
project: IskolarsSaanTayo
updated: 2026-12-22
---

# ADR-004: Trimming-Safe Direct HTTP Supabase Auth & Server-Side Admin Verification

## Context
`IskolarsSaanTayo.Web` is a Blazor WebAssembly Standalone (`net10.0`) app published with IL trimming enabled (`dotnet publish -c Release`). It needs Supabase authentication supporting username-or-email sign-in, sign-up, session persistence/refresh, and admin role elevation without embedding any hardcoded admin secret in client-side assemblies or breaking serialization under Release trimming.

## Decision
1. **Direct `HttpClient` + `System.Net.Http.Json` over Third-Party SDKs:** Implement `SupabaseAuthService` (`IskolarsSaanTayo.Web/Services/Auth/SupabaseAuthService.cs`) directly against Supabase GoTrue (`/auth/v1/*`) and PostgREST (`/rest/v1/*`) using explicit DTOs with `[JsonPropertyName]` attributes instead of `supabase-csharp`.
2. **Server-Side Username Resolution & Admin Verification RPCs:**
   - Resolve usernames to emails via `public.resolve_username_email` and map missing/failed lookups to a generic invalid-credentials error to prevent account enumeration.
   - Verify admin access codes exclusively on the server via `public.verify_admin_code` (pre-auth) and `public.promote_to_admin` (post-auth), with zero hardcoded admin secrets in client code or `appsettings.json`.
3. **Browser Session Storage & Refresh:** Persist `AuthSession` JSON in `localStorage` (`"iskolars.supabase.session"`) via `BrowserSessionStorage` with corrupt-JSON recovery, and refresh near-expiry tokens automatically inside `SupabaseAuthStateProvider`.

## Consequences
- **Pros:** Release Blazor WASM publish stays trimming-safe with zero third-party SDK bloat; admin secret never ships to the browser; all auth flows are deterministically unit-testable via mocked `HttpMessageHandler` and in-memory `ISessionStorage`.
- **Trade-offs:** Any new Supabase Auth or PostgREST endpoints require explicit DTOs and HTTP calls in `IskolarsSaanTayo.Web/Services/Auth/`.
- **References:** [FEAT-005 Spec](../specs/FEAT-005-supabase-auth-and-web-auth-screens.md), [FEAT-005 Review Log](../comments/FEAT-005-supabase-auth-and-web-auth-screens-review.md), [ADR-003](ADR-003-supabase-backend-rls-and-storage.md).
