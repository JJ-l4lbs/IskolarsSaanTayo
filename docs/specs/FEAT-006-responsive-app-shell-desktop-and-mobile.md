# Spec: [FEAT-006] Responsive App Shell (Desktop & Mobile) & Toast Host
- **Status:** Ready for OpenCode
- **Branch:** `feat/responsive-app-shell-desktop-and-mobile`
- **Depends on:** `docs/specs/FEAT-003-scaffold-blazor-wasm-and-tailwind-theme.md`, `docs/specs/FEAT-005-supabase-auth-and-web-auth-screens.md`

## 1. Objective
Replace the temporary `FEAT-003`/`FEAT-005` showcase shell in `IskolarsSaanTayo.Web` with the production responsive App Shell: a Desktop (`>= 1024px`) top maroon navigation bar with inline tabs, user gold identity pill, role-gated Admin Panel toggle, and Logout/Sign In controls; a Mobile (`< 1024px`) compact top header paired with a fixed bottom navigation bar (`Map`, `Browse`, `Rankings`, `Profile`, plus `Admin` for admins); a trimming-safe `IToastService` + floating `<ToastHost />` mounted globally; and clean, role-aware placeholder pages (`/`, `/map`, `/browse`, `/rankings`, `/profile`, `/admin`) ready for `FEAT-007` through `FEAT-010`.

## 2. Allowed File Scope
- `IskolarsSaanTayo.Web/Program.cs` (modify — register `IToastService` -> `ToastService` as scoped)
- `IskolarsSaanTayo.Web/_Imports.razor` (modify — add `@using IskolarsSaanTayo.Web.Components.Layout` and `@using IskolarsSaanTayo.Web.Services.UI`)
- `IskolarsSaanTayo.Web/App.razor` (modify — mount `<ToastHost />` inside `<CascadingAuthenticationState>` and update `<NotFound>` link text to `"Explore Map"`)
- `IskolarsSaanTayo.Web/Layout/MainLayout.razor` (modify — replace showcase header with `<DesktopTopNav />`, `<MobileTopHeader />`, `<main>` with bottom-nav clearance `pb-20 lg:pb-0`, and `<MobileBottomNav />`)
- `IskolarsSaanTayo.Web/Pages/Home.razor` (delete — replaced by `Pages/Dashboard/MapPage.razor` at `/` and `/map`)
- `IskolarsSaanTayo.Web/Services/UI/ToastLevel.cs` (create — `Info`, `Success`, `Warning`, `Error`)
- `IskolarsSaanTayo.Web/Services/UI/ToastMessage.cs` (create — immutable `record`)
- `IskolarsSaanTayo.Web/Services/UI/IToastService.cs` (create)
- `IskolarsSaanTayo.Web/Services/UI/ToastService.cs` (create — scoped service with `IDisposable`, max 4 queued toasts, `CancellationTokenSource`-backed auto-dismiss)
- `IskolarsSaanTayo.Web/Components/Layout/DesktopTopNav.razor` (create — `>= 1024px` maroon top bar `h-16`, inline nav tabs, gold user pill, admin toggle button, logout/sign-in)
- `IskolarsSaanTayo.Web/Components/Layout/MobileTopHeader.razor` (create — `< 1024px` compact maroon top bar `h-14`, brand + compact user pill / logout or sign-in)
- `IskolarsSaanTayo.Web/Components/Layout/MobileBottomNav.razor` (create — `< 1024px` fixed bottom tab bar with safe-area padding, 4 tabs for guests/users and 5 tabs including `Admin` for admins)
- `IskolarsSaanTayo.Web/Components/Layout/ToastHost.razor` (create — floating toast stack with `IDisposable` cleanup, accessible `role="status"` / `role="alert"`, dismiss buttons)
- `IskolarsSaanTayo.Web/Pages/Dashboard/MapPage.razor` (create — `@page "/"` and `@page "/map"` shell placeholder for `FEAT-007`)
- `IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor` (create — `@page "/browse"` shell placeholder for `FEAT-008`)
- `IskolarsSaanTayo.Web/Pages/Dashboard/RankingsPage.razor` (create — `@page "/rankings"` shell placeholder for `FEAT-009`)
- `IskolarsSaanTayo.Web/Pages/Dashboard/ProfilePage.razor` (create — `@page "/profile"` shell placeholder for `FEAT-009` with `<AuthorizeView>` signed-in identity summary and guest sign-in prompt)
- `IskolarsSaanTayo.Web/Pages/Admin/AdminPanelPage.razor` (create — `@page "/admin"` shell placeholder for `FEAT-010` guarded by `<AuthorizeView Roles="admin">` with non-admin access-denied card)
- `IskolarsSaanTayo.Tests/Web/ToastServiceTests.cs` (create — xUnit tests for `ToastService`)

## 3. Technical Requirements & Edge Cases

### DI Wiring, Global Imports & Route Ownership
- [ ] In `IskolarsSaanTayo.Web/Program.cs`, register `builder.Services.AddScoped<IToastService, ToastService>();`.
- [ ] In `IskolarsSaanTayo.Web/_Imports.razor`, add `@using IskolarsSaanTayo.Web.Components.Layout` and `@using IskolarsSaanTayo.Web.Services.UI`.
- [ ] Delete `IskolarsSaanTayo.Web/Pages/Home.razor` so `/` has a single route owner (`Pages/Dashboard/MapPage.razor`) with zero Blazor duplicate-route ambiguity.
- [ ] In `IskolarsSaanTayo.Web/App.razor`:
  - Mount `<ToastHost />` inside `<CascadingAuthenticationState>` (alongside `<Router>`) so toasts remain visible across `MainLayout` and `AuthLayout` route transitions.
  - Update the `<NotFound>` link text from `"PUP Token & Pill Showcase"` to `"Explore Map"` pointing to `/`.

### Toast Service & Host (`IToastService`, `ToastService`, `ToastHost.razor`)
- [ ] `ToastLevel` enum: `Info`, `Success`, `Warning`, `Error`.
- [ ] `ToastMessage` immutable record: `(Guid Id, string Message, ToastLevel Level, DateTimeOffset CreatedAtUtc)`.
- [ ] `IToastService`:
  - `IReadOnlyList<ToastMessage> Toasts { get; }`
  - `event Action? OnChange;`
  - `void Show(string message, ToastLevel level = ToastLevel.Info, TimeSpan? duration = null);`
  - `void ShowSuccess(string message, TimeSpan? duration = null);`
  - `void ShowError(string message, TimeSpan? duration = null);`
  - `void ShowWarning(string message, TimeSpan? duration = null);`
  - `void Dismiss(Guid id);`
  - `void Clear();`
- [ ] `ToastService` (`IDisposable`):
  - Default auto-dismiss duration is `TimeSpan.FromMilliseconds(3500)` (`3.5s`).
  - Ignore `null` or whitespace-only messages (no-op, do not raise `OnChange`).
  - Trim `message` before storing.
  - Cap visible queue at **4** toasts; when adding a 5th toast, evict and cancel the timer of the oldest toast first.
  - Back each toast's auto-dismiss timer with a `CancellationTokenSource` + `Task.Delay(effectiveDuration, cts.Token)` (no `System.Threading.Timer` thread-affinity issues in WASM, and zero reflection/trimming dependencies).
  - `Dismiss(Guid id)` and `Clear()` cancel and dispose the associated `CancellationTokenSource`(s), remove the toast(s), and invoke `OnChange`.
  - `Dispose()` cancels and disposes all active `CancellationTokenSource` instances cleanly without throwing.
  - Support an optional `Func<TimeSpan, CancellationToken, Task>? delayAsync` internal/test constructor or `TimeProvider` so `ToastServiceTests` can deterministically verify auto-dismiss without flaky real-clock sleeps.
- [ ] `ToastHost.razor` (`@implements IDisposable`):
  - Subscribe to `ToastService.OnChange` in `OnInitialized()` and unsubscribe in `Dispose()`.
  - Trigger re-renders via `InvokeAsync(StateHasChanged)`.
  - Render nothing when `ToastService.Toasts.Count == 0`.
  - Each toast renders a dismiss button (`min-h-[44px] min-w-[44px]`, `aria-label="Dismiss notification"`) wired to `ToastService.Dismiss(toast.Id)`.

### Responsive Navigation, Active State & Logout Behavior
- [ ] `MainLayout.razor`:
  - Wrap shell in `<div class="min-h-screen flex flex-col bg-canvas text-ink-primary">`.
  - Render `<DesktopTopNav />` (visible `hidden lg:block`) and `<MobileTopHeader />` (visible `lg:hidden`).
  - Render `<main class="flex-1 pb-20 lg:pb-0">@Body</main>` so Mobile content clears the fixed bottom navigation bar.
  - Render `<MobileBottomNav />` (visible `lg:hidden`).
- [ ] Active-route tracking in `DesktopTopNav.razor` and `MobileBottomNav.razor` (`@implements IDisposable`):
  - Subscribe to `NavigationManager.LocationChanged` in `OnInitialized()` and unsubscribe in `Dispose()`.
  - Normalize the current relative path (`NavigationManager.ToBaseRelativePath(NavigationManager.Uri)` stripped of query/fragment and trailing `/`).
  - `Map` tab is active when the normalized path is `""` (root `/`) or `"map"` (case-insensitive).
  - `Browse` is active on `"browse"`, `Rankings` on `"rankings"`, `Profile` on `"profile"`, and `Admin` on `"admin"`.
  - In `DesktopTopNav.razor`, the role-gated `"Admin Panel"` button toggles between `/admin` and `/`: when currently on `/admin`, its label reads `"Close Admin"` and clicking navigates to `/`; otherwise it reads `"Admin Panel"` and clicking navigates to `/admin`.
- [ ] Logout behavior in `DesktopTopNav.razor` and `MobileTopHeader.razor`:
  - Guard double-click with `_isSigningOut`.
  - Call `await AuthService.SignOutAsync();`.
  - Emit `ToastService.ShowSuccess("You have been logged out.")`.
  - Navigate to `"/"`.

### Role-Gated Shell Placeholder Pages
- [ ] **Publicly accessible routes** (anonymous guests and authenticated users):
  - `Pages/Dashboard/MapPage.razor` (`@page "/"` and `@page "/map"`): clean shell card introducing the upcoming interactive Google Map (`FEAT-007`) with quick-link CTAs to `/browse` and `/rankings`.
  - `Pages/Dashboard/BrowsePage.razor` (`@page "/browse"`): clean shell card introducing place search, filters, and ratings (`FEAT-008`).
  - `Pages/Dashboard/RankingsPage.razor` (`@page "/rankings"`): clean shell card introducing top-rated campus rankings (`FEAT-009`).
- [ ] **Profile route** (`Pages/Dashboard/ProfilePage.razor`, `@page "/profile"`):
  - Uses `<AuthorizeView>`:
    - `<Authorized>`: displays the signed-in user's identity summary (`Name`, `"display_name"`, `Email`, `Role` badge) and notes upcoming `Saved Places` & `My Reviews` tabs (`FEAT-009`).
    - `<NotAuthorized>`: displays a friendly `"Sign in to view your profile"` card with a primary CTA link to `/auth/user` and secondary link to `/auth`.
- [ ] **Admin route** (`Pages/Admin/AdminPanelPage.razor`, `@page "/admin"`):
  - Uses `<AuthorizeView Roles="admin">`:
    - `<Authorized>`: displays the Admin Panel shell placeholder (`FEAT-010`) with a link back to `/`.
    - `<NotAuthorized>`: displays an `"Admin Access Required"` card (never rendering admin controls) with a link to `/auth/admin` (`"Sign in as Admin"`) and `/` (`"Back to Map"`).

### Automated Unit Tests
- [ ] Create `IskolarsSaanTayo.Tests/Web/ToastServiceTests.cs` covering:
  - Showing `Info`, `Success`, `Warning`, and `Error` toasts raises `OnChange` and stores trimmed messages.
  - Ignoring `null`, empty, or whitespace-only messages without raising `OnChange`.
  - Queue cap at 4 toasts evicting the oldest toast when a 5th is added.
  - Manual `Dismiss(id)` and `Clear()` remove toasts and cancel pending auto-dismiss timers.
  - Auto-dismiss removes the toast after its duration elapses.
  - `Dispose()` cancels pending timers cleanly without throwing.

## 4. UI & UX Specification
Approved via `ui-ux-designer` against `docs/DESIGN_SYSTEM.md`.

- **Host & Viewport Targets:** Browser SPA (`MainLayout.razor` + `<ToastHost />` in `App.razor`), verified at **Desktop (`1440x900`, `>= 1024px`)** and **Mobile (`390x844`, `< 1024px`)**.
- **Layout Wireframe:**
  ```text
  Desktop (>= 1024px):
  ┌──────────────────────────────────────────────────────────────────────────────────┐
  │ sticky top-0 z-40 h-16 bg-pup-maroon text-white shadow-card                      │
  │ [PUP] Iskolar's Saan Tayo? | [Map] [Browse] [Rankings] [Profile] | [Gold Pill]   │
  │                                                      [Admin Panel] [Log out]     │
  ├──────────────────────────────────────────────────────────────────────────────────┤
  │ <main class="flex-1 mx-auto w-full max-w-7xl px-6 py-6">                         │
  │   @Body                                                                          │
  └──────────────────────────────────────────────────────────────────────────────────┘
  ToastHost (Desktop): fixed bottom-5 right-5 z-50 w-full max-w-sm space-y-2

  Mobile (< 1024px):
  ┌──────────────────────────────────────────────┐
  │ sticky top-0 z-40 h-14 bg-pup-maroon         │
  │ [PUP] Iskolar's Saan Tayo?   [User] [Logout] │
  ├──────────────────────────────────────────────┤
  │ <main class="flex-1 px-4 pt-4 pb-20">        │
  │   @Body                                      │
  ├──────────────────────────────────────────────┤
  │ fixed bottom-0 inset-x-0 z-40 bg-surface-card│
  │ border-t border-black/10 pb-[env(safe-area)] │
  │  [Map]   [Browse]   [Rankings]   [Profile]   │
  │  (plus [Admin] tab when user is in "admin")  │
  └──────────────────────────────────────────────┘
  ToastHost (Mobile): fixed bottom-20 inset-x-4 z-50 space-y-2
  ```
- **Tokens & Visual Styling (`IskolarsSaanTayo.Web/Styles/app.css` & `docs/DESIGN_SYSTEM.md`):**
  - **Desktop Top Bar (`DesktopTopNav.razor`):** `bg-pup-maroon text-white shadow-card`; brand badge `bg-pup-gold text-pup-maroon font-display font-extrabold`; active nav tab `bg-white/20 text-white font-semibold border-b-2 border-pup-gold`; inactive nav tab `text-white/85 hover:bg-white/10 hover:text-white`; user identity pill `bg-pup-gold text-ink-primary font-semibold rounded-full` (with `bg-pup-maroon text-white` `"Admin"` chip when in role `"admin"`); `"Admin Panel"` / `"Close Admin"` CTA `bg-pup-gold-warm text-ink-primary font-bold rounded-[var(--radius-pill)]`; `"Log out"` button `border border-white/40 bg-white/15 text-white hover:bg-white/25`; `"Sign In"` CTA `bg-pup-gold text-ink-primary font-bold`.
  - **Mobile Top Header (`MobileTopHeader.razor`):** `h-14 bg-pup-maroon text-white shadow-card px-4 flex items-center justify-between gap-2`; compact gold user badge (`max-w-[120px] truncate`) + `min-h-[44px]` `"Log out"` or `"Sign In"` button.
  - **Mobile Bottom Nav (`MobileBottomNav.razor`):** `bg-surface-card border-t border-black/10 shadow-overlay`; `grid-cols-4` for guests/users and `grid-cols-5` when `context.User.IsInRole("admin")`; each tab is `min-h-[56px] flex flex-col items-center justify-center gap-0.5 text-[11px]`; active tab `text-pup-maroon font-bold` with a top `2px` `bg-pup-maroon` indicator; inactive tab `text-ink-secondary hover:text-ink-primary`.
  - **Toast Variants (`ToastHost.razor`):**
    - `Info`: `bg-surface-card border-black/15 text-ink-primary`
    - `Success`: `bg-success-bg border-success/35 text-success`
    - `Warning`: `bg-warning-bg border-warning/35 text-warning`
    - `Error`: `bg-danger-bg border-danger/35 text-danger`
    - Each toast uses `rounded-[var(--radius-card)] border px-4 py-3 shadow-overlay flex items-start justify-between gap-3`.
- **Interactive, Unauthorized & Edge States:**
  - Logging out disables the button (`disabled:opacity-60 disabled:cursor-not-allowed`) and shows `"Logging out..."` on Desktop.
  - Guest `/profile` and non-admin `/admin` states render elevated `bg-surface-card rounded-[var(--radius-card)] border border-black/10 p-6 shadow-card` cards with clear CTAs (`min-h-[44px]`).
- **Accessibility & Keyboard Flow:**
  - Use semantic `<header>`, `<nav aria-label="Primary navigation">`, `<nav aria-label="Mobile navigation">`, and `<main>`.
  - Set `aria-current="page"` on the active navigation link in both `DesktopTopNav` and `MobileBottomNav`.
  - Set `aria-hidden="true"` on all decorative inline SVG icons.
  - All clickable controls have `cursor-pointer`, `min-h-[44px]`, and `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-pup-gold focus-visible:ring-offset-2`.
  - Toast container uses `aria-live="polite"` for `Info`/`Success`/`Warning` items (`role="status"`) and `role="alert"` (`aria-live="assertive"`) for `Error` toasts.

## 5. Acceptance Criteria (Definition of Done)
- [ ] `dotnet restore IskolarsSaanTayo.slnx` succeeds with exit code `0`.
- [ ] `dotnet build IskolarsSaanTayo.slnx` and `dotnet build IskolarsSaanTayo.slnx -c Release` pass with 0 errors and 0 warnings (WPF + Core + Web + Tests).
- [ ] `dotnet test IskolarsSaanTayo.slnx` passes with exit code `0` (all existing tests plus new `ToastServiceTests`, 0 failed, 0 skipped).
- [ ] `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` succeeds with 0 errors and 0 warnings; remove temporary `dist/` afterward.
- [ ] Verified in browser at Desktop (`1440x900`) and Mobile (`390x844`):
  - `/` (`MapPage`), `/map`, `/browse`, `/rankings`, `/profile` (guest prompt), `/admin` (access-denied guard for non-admin), and `/auth` render cleanly with 0 console errors.
  - Active navigation tab highlights update across route changes on both Desktop top bar and Mobile bottom bar.
  - Mobile `<main>` content has bottom clearance above the fixed bottom bar.
  - Toasts render, auto-dismiss, and dismiss manually without overlapping controls.
