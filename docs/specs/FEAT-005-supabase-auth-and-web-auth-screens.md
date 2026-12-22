# Spec: [FEAT-005] Supabase Auth Service & Responsive Web Auth Screens
- **Status:** Ready for OpenCode
- **Branch:** `feat/supabase-auth-and-web-auth-screens`
- **Depends on:** `docs/specs/FEAT-003-scaffold-blazor-wasm-and-tailwind-theme.md`, `docs/specs/FEAT-004-supabase-schema-rls-and-seed.md`

## 1. Objective
Implement trimming-safe Supabase authentication (`SupabaseAuthService`, `SupabaseAuthStateProvider`, `ISessionStorage`) over `System.Net.Http.Json` for `IskolarsSaanTayo.Web`, wire Blazor `<CascadingAuthenticationState>` / `<AuthorizeRouteView>`, and build the responsive Web Auth screens (`/auth`, `/auth/user`, `/auth/admin`) using the approved split-screen Desktop / single-column Mobile PUP layout, username-or-email login via `public.resolve_username_email`, and server-side admin verification via `public.verify_admin_code` / `public.promote_to_admin`. Keep `/` as the showcase page with a live Auth status bar and Sign In / Logout controls until `FEAT-006` replaces it with the full Dashboard shell.

## 2. Allowed File Scope
- `IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj` (modify — add `Microsoft.AspNetCore.Components.Authorization` `10.0.*`)
- `IskolarsSaanTayo.Web/Program.cs` (modify — register `SupabaseOptions`, `ISessionStorage`, `ISupabaseAuthService`, `SupabaseAuthStateProvider`, `AuthenticationStateProvider`, and `AddAuthorizationCore()`)
- `IskolarsSaanTayo.Web/_Imports.razor` (modify — add `@using Microsoft.AspNetCore.Components.Authorization`, `@using System.Security.Claims`, `@using IskolarsSaanTayo.Web.Services.Auth`, `@using IskolarsSaanTayo.Web.Components.Auth`)
- `IskolarsSaanTayo.Web/App.razor` (modify — wrap router in `<CascadingAuthenticationState>` and use `<AuthorizeRouteView>`)
- `IskolarsSaanTayo.Web/Styles/app.css` (modify — add `--color-danger`, `--color-danger-bg`, `--color-warning`, `--color-warning-bg` tokens to `@theme` matching `docs/DESIGN_SYSTEM.md`)
- `IskolarsSaanTayo.Web/Layout/MainLayout.razor` (modify — add live `<AuthorizeView>` auth status bar with Sign In link to `/auth` when signed out, or user identity pill + role badge + Logout button when signed in)
- `IskolarsSaanTayo.Web/Layout/AuthLayout.razor` (create — split-screen Desktop `>= 1024px` PUP Maroon brand panel + right white card; compact maroon header + single-column card on Mobile `< 1024px`)
- `IskolarsSaanTayo.Web/Services/Auth/SupabaseOptions.cs` (create — strongly typed `Url`, `AnonKey`, `IsConfigured` helper)
- `IskolarsSaanTayo.Web/Services/Auth/AuthModels.cs` (create — `AuthSession`, `UserProfileDto`, `WebAuthResult`, `WebAuthFailureReason`, request/response DTOs)
- `IskolarsSaanTayo.Web/Services/Auth/ISessionStorage.cs` (create — `GetSessionAsync`, `SetSessionAsync`, `ClearSessionAsync`)
- `IskolarsSaanTayo.Web/Services/Auth/BrowserSessionStorage.cs` (create — `IJSRuntime` wrapper over `localStorage` key `"iskolars.supabase.session"` with corrupt-JSON resilience)
- `IskolarsSaanTayo.Web/Services/Auth/ISupabaseAuthService.cs` (create)
- `IskolarsSaanTayo.Web/Services/Auth/SupabaseAuthService.cs` (create — trimming-safe `HttpClient` calls to GoTrue + PostgREST RPCs/profiles)
- `IskolarsSaanTayo.Web/Services/Auth/SupabaseAuthStateProvider.cs` (create — `AuthenticationStateProvider` backed by `ISessionStorage` + `ISupabaseAuthService` with token refresh on startup)
- `IskolarsSaanTayo.Web/Components/Auth/UserLoginForm.razor` (create — Username-or-Email + Password form; NO "Forgot Password?" link)
- `IskolarsSaanTayo.Web/Components/Auth/UserSignupForm.razor` (create — Username, Email, Password, Confirm Password form using `UsernameValidator`, `EmailValidator`, `PasswordValidator` + 6-char Supabase minimum)
- `IskolarsSaanTayo.Web/Pages/Auth/AccountSelectPage.razor` (create — route `/auth`)
- `IskolarsSaanTayo.Web/Pages/Auth/UserAuthPage.razor` (create — route `/auth/user` with Login / Sign Up segmented toggle)
- `IskolarsSaanTayo.Web/Pages/Auth/AdminLoginPage.razor` (create — route `/auth/admin` with Username-or-Email, Password, Admin Code)
- `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj` (modify — add `<ProjectReference Include="..\IskolarsSaanTayo.Web\IskolarsSaanTayo.Web.csproj" />`)
- `IskolarsSaanTayo.Tests/Web/SupabaseAuthServiceTests.cs` (create — xUnit tests with mocked `HttpMessageHandler` and in-memory `ISessionStorage`)
- `IskolarsSaanTayo.Tests/Web/SupabaseAuthStateProviderTests.cs` (create — xUnit tests for anonymous, restored valid session, expired refreshable session, failed refresh, and sign-out)

## 3. Technical Requirements & Edge Cases

### Package, CSS Tokens & DI Wiring
- [ ] Add `<PackageReference Include="Microsoft.AspNetCore.Components.Authorization" Version="10.0.*" />` to `IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj`.
- [ ] In `IskolarsSaanTayo.Web/Styles/app.css` (`@theme`), add the four feedback tokens from `docs/DESIGN_SYSTEM.md`:
  - `--color-danger: #B91C1C;`
  - `--color-danger-bg: #FEF2F2;`
  - `--color-warning: #92400E;`
  - `--color-warning-bg: #FFFBEB;`
- [ ] Create `IskolarsSaanTayo.Web/Services/Auth/SupabaseOptions.cs` with `Url` (`string`, default `""`), `AnonKey` (`string`, default `""`), and `IsConfigured` (`!string.IsNullOrWhiteSpace(Url) && !string.IsNullOrWhiteSpace(AnonKey) && Uri.TryCreate(Url, UriKind.Absolute, out _)`).
- [ ] In `IskolarsSaanTayo.Web/Program.cs`:
  - Bind `SupabaseOptions` from `builder.Configuration.GetSection("Supabase")` and register it as a singleton/scoped instance. Never throw or crash on startup if `Supabase:Url` or `Supabase:AnonKey` is empty.
  - Register `ISessionStorage` -> `BrowserSessionStorage` (scoped).
  - Register `ISupabaseAuthService` -> `SupabaseAuthService` (scoped, using a dedicated `HttpClient` or the scoped `HttpClient` without mutating shared `BaseAddress`).
  - Register `SupabaseAuthStateProvider` as scoped, and `AuthenticationStateProvider` forwarding to the exact same scoped `SupabaseAuthStateProvider` instance (`sp => sp.GetRequiredService<SupabaseAuthStateProvider>()`).
  - Call `builder.Services.AddAuthorizationCore();`.
- [ ] In `IskolarsSaanTayo.Web/_Imports.razor`, add `@using Microsoft.AspNetCore.Components.Authorization`, `@using System.Security.Claims`, `@using IskolarsSaanTayo.Web.Services.Auth`, and `@using IskolarsSaanTayo.Web.Components.Auth`.
- [ ] In `IskolarsSaanTayo.Web/App.razor`, wrap `<Router>` in `<CascadingAuthenticationState>` and replace `<RouteView>` with `<AuthorizeRouteView>` (preserving the `NotFound` layout).

### Trimming-Safe Supabase REST/GoTrue Client (`SupabaseAuthService`)
- [ ] **No third-party Supabase NuGet packages:** Implement all calls directly with `System.Net.Http.Json` and explicit DTO classes with `[JsonPropertyName]` attributes so Blazor WASM IL trimming in `Release` publish never breaks serialization.
- [ ] **Headers:** Every request to `{Url.TrimEnd('/')}/...` MUST include `apikey: {AnonKey}`. Anonymous RPC calls (`resolve_username_email`, `verify_admin_code`) include `Authorization: Bearer {AnonKey}`; authenticated requests (`profiles`, `promote_to_admin`, `logout`) include `Authorization: Bearer {AccessToken}`.
- [ ] **Configuration Guard:** If `!_options.IsConfigured`, auth methods return `WebAuthResult.Failure(WebAuthFailureReason.NotConfigured, "Supabase authentication is not configured for this environment.")` without making network requests.
- [ ] **Username-or-Email Resolution:**
  - If the trimmed identifier does not contain `@`, call `POST {Url}/rest/v1/rpc/resolve_username_email` with `{ "p_username": identifier.Trim() }`.
  - If the RPC returns `null`, empty string, or HTTP error, return `WebAuthResult.Failure(WebAuthFailureReason.InvalidCredentials, "Invalid username/email or password.")` to prevent account enumeration.
- [ ] **User Sign-In (`SignInAsync(identifier, password)`):**
  - Validate non-empty identifier and `PasswordValidator.IsValid(password)`.
  - Resolve email -> `POST {Url}/auth/v1/token?grant_type=password` with `{ "email": resolvedEmail, "password": password }`.
  - On non-success HTTP status (e.g., `400`), map invalid credentials / unconfirmed email to clear user-facing errors without leaking raw JSON payloads.
  - Fetch profile `GET {Url}/rest/v1/profiles?id=eq.{userId}&select=id,username,display_name,bio,role` (using `Accept: application/json`).
  - Persist `AuthSession` via `ISessionStorage.SetSessionAsync` and notify `SupabaseAuthStateProvider`.
- [ ] **User Sign-Up (`SignUpAsync(username, email, password, confirmPassword)`):**
  - Validate with `UsernameValidator.IsValid(username)`, `EmailValidator.IsValid(email)`, `PasswordValidator.IsValid(password)`, `password.Trim().Length >= 6` (Supabase Auth minimum; do NOT modify `IskolarsSaanTayo.Core/Validation/PasswordValidator.cs`), and `password == confirmPassword`.
  - Normalize username via `UsernameValidator.Normalize(username)!` and send `POST {Url}/auth/v1/signup` with `{ "email": email.Trim(), "password": password, "data": { "username": normalizedUsername, "display_name": normalizedUsername } }`.
  - **Email-confirmation-enabled projects:** If `200 OK` returns a user payload without `access_token` (or empty `access_token`), do NOT persist an empty session; return `WebAuthResult` with `Succeeded = true`, `RequiresEmailConfirmation = true`, and a clear message prompting the user to check their email.
  - If `access_token` is returned, fetch the created `profiles` row, persist `AuthSession`, and notify auth state.
  - Map duplicate email (`"already registered"` / `user_already_exists`) and duplicate username (`23505` / `"Database error saving new user"`) to clear, user-friendly messages.
- [ ] **Admin Sign-In (`SignInAdminAsync(identifier, password, adminCode)`):**
  1. Validate non-empty `adminCode` and call `POST {Url}/rest/v1/rpc/verify_admin_code` with `{ "p_code": adminCode.Trim() }`. If `false`, return `WebAuthResult.Failure(WebAuthFailureReason.InvalidAdminCode, "Invalid admin access code.")` immediately without calling `/auth/v1/token`.
  2. Resolve username-or-email and sign in via `POST {Url}/auth/v1/token?grant_type=password`.
  3. Fetch profile. If `profile.Role != "admin"`, call `POST {Url}/rest/v1/rpc/promote_to_admin` with `{ "p_code": adminCode.Trim() }` using the new bearer token. If `promote_to_admin` returns `true`, re-fetch profile (or set role `"admin"`); if `false`, invoke `POST {Url}/auth/v1/logout` best-effort and return `WebAuthResult.Failure(WebAuthFailureReason.InvalidAdminCode, "Invalid admin access code.")`.
  4. Persist `AuthSession` and notify auth state.
  - **Security Rule:** NEVER hardcode `"ISKOLAR"` or any admin secret in C#, Razor, JS, or `appsettings.json`.
- [ ] **Session Persistence, Refresh & Sign-Out:**
  - `BrowserSessionStorage` stores `AuthSession` JSON under `localStorage` key `"iskolars.supabase.session"` via `IJSRuntime` (`localStorage.getItem`, `localStorage.setItem`, `localStorage.removeItem`). If stored JSON is corrupt or throws `JsonException`, clear the key and return `null` instead of crashing.
  - `RefreshSessionAsync(string refreshToken)` calls `POST {Url}/auth/v1/token?grant_type=refresh_token` with `{ "refresh_token": refreshToken }`, fetches the profile, persists the updated `AuthSession`, and returns it (or `null` on failure).
  - `SignOutAsync()` sends `POST {Url}/auth/v1/logout` (best-effort when an access token exists, ignoring network errors), clears `ISessionStorage`, and notifies `SupabaseAuthStateProvider`.
  - `SupabaseAuthStateProvider.GetAuthenticationStateAsync()` reads `ISessionStorage`; if `ExpiresAtUtc <= DateTimeOffset.UtcNow.AddSeconds(60)` and `RefreshToken` is non-empty, calls `RefreshSessionAsync`; if refresh fails (or no refresh token), clears `ISessionStorage` and returns an anonymous `ClaimsPrincipal`.
  - **Claims on `ClaimsIdentity("Supabase")`:**
    - `ClaimTypes.NameIdentifier` = `session.UserId`
    - `ClaimTypes.Name` = `session.Username`
    - `ClaimTypes.Email` = `session.Email`
    - `ClaimTypes.Role` = `session.Role` (`"admin"` or `"user"`)
    - `"display_name"` = `session.DisplayName`

### Routing & Auth Guards
- [ ] `/auth` (`AccountSelectPage.razor`) and `/auth/user` (`UserAuthPage.razor`): if the user is already authenticated, redirect to `/` (`NavigationManager.NavigateTo("/")`).
- [ ] `/auth/admin` (`AdminLoginPage.razor`): if the user is already authenticated with `Role == "admin"`, redirect to `/`; if authenticated with `Role == "user"`, allow submitting credentials + Admin Code to elevate to admin.
- [ ] `/` (`Home.razor` via `MainLayout.razor`): remains accessible to both anonymous and authenticated visitors; `MainLayout.razor` header displays `<AuthorizeView>` showing a `"Sign In"` link (`/auth`) when anonymous, or the user's gold identity pill (`@username` + `"Admin"` badge when `Role == "admin"`) and `"Log out"` button when signed in.
- [ ] **Forgot Password:** Explicitly omitted in `FEAT-005` (do NOT render a dead or unwired `"Forgot Password?"` link).

### Automated Unit Tests
- [ ] Add `<ProjectReference Include="..\IskolarsSaanTayo.Web\IskolarsSaanTayo.Web.csproj" />` to `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj`.
- [ ] `IskolarsSaanTayo.Tests/Web/SupabaseAuthServiceTests.cs`: test `NotConfigured` guard, username resolution + sign-in success, email sign-in success, invalid credentials, signup validation (invalid username, invalid email, password `< 6` chars, password mismatch), signup with immediate session, signup requiring email confirmation, admin login failing invalid code before `/auth/v1/token`, admin login succeeding + calling `promote_to_admin` for non-admin user, and sign-out clearing storage.
- [ ] `IskolarsSaanTayo.Tests/Web/SupabaseAuthStateProviderTests.cs`: test anonymous state, valid restored session claims (`Name`, `Email`, `Role`, `"display_name"`), expired session auto-refresh, failed refresh clearing storage, and `AuthenticationStateChanged` notification on sign-in / sign-out.

## 4. UI & UX Specification
Approved via `ui-ux-designer` against `docs/DESIGN_SYSTEM.md`.

- **Host & Viewport Targets:** Browser SPA (`/auth`, `/auth/user`, `/auth/admin` inside `AuthLayout.razor`, plus `MainLayout.razor` auth status bar on `/`), verified at **Desktop (`1440x900`, `>= 1024px`)** and **Mobile (`390x844`, `< 1024px`)**.
- **Layout Wireframe (`AuthLayout.razor`):**
  ```text
  Desktop (>= 1024px): lg:grid lg:grid-cols-12 min-h-screen
  ┌──────────────────────────────────┬───────────────────────────────────────────┐
  │ lg:col-span-5                    │ lg:col-span-7 bg-canvas                   │
  │ bg-gradient-to-br from-pup-maroon│ flex items-center justify-center p-10     │
  │ to-pup-maroon-bright text-white  │                                           │
  │ p-12 flex flex-col               │   ┌───────────────────────────────────┐   │
  │ justify-between                  │   │ w-full max-w-md bg-surface-card   │   │
  │                                  │   │ rounded-[var(--radius-card)]      │   │
  │ [PUP Emblem Badge]               │   │ border border-black/10 p-8        │   │
  │ "Iskolar's Saan Tayo?"           │   │ shadow-card                       │   │
  │ Tagline + 3 highlight bullets    │   │                                   │   │
  │ Footer: PUP • Sta. Mesa          │   │           @Body                   │   │
  └──────────────────────────────────┴───┴───────────────────────────────────┴───┘

  Mobile (< 1024px):
  ┌──────────────────────────────────────────────┐
  │ bg-gradient-to-r from-pup-maroon             │
  │ to-pup-maroon-bright text-white px-5 py-6    │
  │ [PUP Emblem] "Iskolar's Saan Tayo?"          │
  │ "PUP Main Campus Guide"                      │
  ├──────────────────────────────────────────────┤
  │ bg-canvas px-4 py-6                          │
  │ ┌──────────────────────────────────────────┐ │
  │ │ mx-auto w-full max-w-md bg-surface-card  │ │
  │ │ rounded-[var(--radius-card)] p-6         │ │
  │ │ shadow-card                              │ │
  │ │                 @Body                    │ │
  │ └──────────────────────────────────────────┘ │
  └──────────────────────────────────────────────┘
  ```
- **Screen-Specific Wireframes:**
  - **`/auth` (`AccountSelectPage.razor`):**
    - Display heading `"Welcome, Iskolar!"`, subtitle `"Select your account type to continue"`.
    - Two `min-h-[56px]` interactive choice links/buttons:
      - **User Account** (maroon accent, `"Discover, rate, and save campus spots"` -> `/auth/user`).
      - **Admin Access** (warm gold accent border/badge, `"Manage campus places & listings"` -> `/auth/admin`).
    - Subtle `"← Back to Home"` link to `/`.
  - **`/auth/user` (`UserAuthPage.razor`):**
    - `"← Change Account Type"` link to `/auth`, heading `"User Access"`.
    - Segmented tab bar (`role="tablist"`, `bg-surface-muted p-1 rounded-[var(--radius-pill)] grid grid-cols-2 gap-1`): active tab `bg-surface-card text-pup-maroon shadow-card font-semibold`, inactive `text-ink-secondary hover:text-ink-primary`, both `min-h-[44px]` with `role="tab"` and `aria-selected`.
    - `UserLoginForm`: `Username or Email` input, `Password` input (with show/hide toggle `min-h-[44px] min-w-[44px]` and `aria-label`), full-width primary maroon `"Log In"` button (`min-h-[44px]`). No "Forgot Password?" link.
    - `UserSignupForm`: `Username` (helper `"3–8 letters/numbers, starts with a letter"`), `Email`, `Password` (helper `"At least 6 characters"`), `Confirm Password`, full-width primary maroon `"Create Account"` button (`min-h-[44px]`).
  - **`/auth/admin` (`AdminLoginPage.razor`):**
    - `"← Change Account Type"` link to `/auth`, gold pill badge `"Admin Access"`, heading `"Admin Sign In"`.
    - `Username or Email`, `Password` (with show/hide toggle), `Admin Code` (password-masked input with show/hide toggle), full-width warm-gold CTA button (`bg-pup-gold-warm text-ink-primary font-bold min-h-[44px]`). No "Forgot Password?" link.
- **Interactive, Loading, Unconfigured & Error States:**
  - Unconfigured Supabase warning banner: `bg-warning-bg border border-warning/30 text-warning rounded-lg p-3 text-sm` (`role="alert"`).
  - Form-level error banner: `bg-danger-bg border border-danger/30 text-danger rounded-lg p-3 text-sm` (`role="alert"`).
  - Per-field inline validation error: `text-xs text-danger mt-1`, linked via `aria-describedby` and `aria-invalid="true"`.
  - Signup email-confirmation success banner: `bg-success-bg border border-success/30 text-success rounded-lg p-3 text-sm` (`role="status"`).
  - Submitting state: inputs and submit button disabled, button renders inline spinner + `"Signing in..."` / `"Creating account..."` / `"Verifying admin access..."`.
- **Accessibility & Keyboard Flow:**
  - Explicit `<label for="...">` on every input, `autocomplete` attributes (`username`, `email`, `current-password`, `new-password`, `one-time-code`), `aria-invalid`, `aria-describedby`.
  - All interactive controls `min-h-[44px]`, `cursor-pointer`, visible focus ring `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-pup-gold focus-visible:ring-offset-2`.

## 5. Acceptance Criteria (Definition of Done)
- [ ] `dotnet restore IskolarsSaanTayo.slnx` succeeds with exit code `0`.
- [ ] `dotnet build IskolarsSaanTayo.slnx` and `dotnet build IskolarsSaanTayo.slnx -c Release` pass with 0 errors and 0 warnings (WPF + Core + Web + Tests).
- [ ] `dotnet test IskolarsSaanTayo.slnx` passes with exit code `0` (all existing tests plus new `SupabaseAuthServiceTests` and `SupabaseAuthStateProviderTests`, 0 failed, 0 skipped).
- [ ] `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` succeeds with 0 errors and 0 warnings (verifying trimming-safe serialization); remove temporary `dist/` afterward.
- [ ] Search confirms no hardcoded `"ISKOLAR"` secret anywhere in `IskolarsSaanTayo.Web/`.
- [ ] Verified in browser at Desktop (`1440x900`) and Mobile (`390x844`): `/`, `/auth`, `/auth/user` (Login & Sign Up tabs + inline validation + unconfigured warning banner), and `/auth/admin` render cleanly with 0 browser console errors.
