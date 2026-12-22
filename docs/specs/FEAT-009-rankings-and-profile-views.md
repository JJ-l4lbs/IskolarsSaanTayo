# Spec: [FEAT-009] Rankings and Profile Views
- **Status:** Ready for OpenCode
- **Branch:** `feat/rankings-and-profile-views`
- **Depends on:** `docs/specs/FEAT-004-supabase-schema-rls-and-seed.md`, `docs/specs/FEAT-006-responsive-app-shell-desktop-and-mobile.md`, `docs/specs/FEAT-008-browse-place-details-ratings-and-bookmarks.md`

## 1. Objective
Replace the `RankingsPage.razor` (`/rankings`) and `ProfilePage.razor` (`/profile`) placeholders in `IskolarsSaanTayo.Web` with full responsive views backed by Supabase PostgREST: a PUP-branded Rankings podium (1st & 2nd place), ranked list (3+), category filter chips, and summary stats over `public.place_rankings_view`; and a Profile workspace with a maroon hero banner, `DisplayName`/`Bio` editing via `EditProfileModal.razor` synced with `ISessionStorage` and `SupabaseAuthStateProvider`, `Saved Places` tab (reusing `PlaceCard`), `My Reviews` tab (with view/edit via `PlaceDetailsDrawer` and inline delete confirmation), and a trimming-safe `IProfileService` (`SupabaseProfileService`).

## 2. Allowed File Scope
- `IskolarsSaanTayo.Web/Program.cs` (modify — register `IProfileService` -> `SupabaseProfileService` as scoped)
- `IskolarsSaanTayo.Web/_Imports.razor` (modify — add `@using IskolarsSaanTayo.Web.Services.Profile`)
- `IskolarsSaanTayo.Web/Services/Auth/SupabaseAuthStateProvider.cs` (modify — add `public void NotifySessionUpdated()` that calls `NotifyAuthenticationStateChanged(GetAuthenticationStateAsync())`)
- `IskolarsSaanTayo.Web/Services/Places/PlaceModels.cs` (modify — add `RankingsStats`, `PlaceRankingsResult`, and `PlaceRankingsHelper.Build(IReadOnlyList<PlaceSummary> places, string? category = null)` while keeping existing `PlaceFilterHelper` methods intact)
- `IskolarsSaanTayo.Web/Services/Profile/ProfileModels.cs` (create — `UserProfileItem`, `UserReviewItem`, `ProfileFailureReason`, `ProfileLoadResult`, `ProfileUpdateResult`, `UserReviewsLoadResult`)
- `IskolarsSaanTayo.Web/Services/Profile/IProfileService.cs` (create — `bool IsConfigured { get; }`, `GetCurrentProfileAsync`, `UpdateProfileAsync`, `GetMyReviewsAsync`)
- `IskolarsSaanTayo.Web/Services/Profile/SupabaseProfileService.cs` (create — trimming-safe PostgREST client for `public.profiles` GET/PATCH and `public.place_ratings` user reviews with `places(name,category)` embed, token refresh via `ISessionStorage` + `ISupabaseAuthService`, and `ISessionStorage` `DisplayName` sync on update)
- `IskolarsSaanTayo.Web/Components/Shared/EditProfileModal.razor` (create — responsive modal on Desktop `>= 1024px` and full-screen sheet on Mobile `< 1024px` for editing `DisplayName` and `Bio`)
- `IskolarsSaanTayo.Web/Pages/Dashboard/RankingsPage.razor` (modify — replace placeholder with full Rankings page inside `MainLayout`, category filter chips, 1st/2nd podium cards, 3+ ranked rows, stats summary card, and `<PlaceDetailsDrawer />` integration)
- `IskolarsSaanTayo.Web/Pages/Dashboard/ProfilePage.razor` (modify — replace placeholder with full Profile page inside `MainLayout`, maroon hero banner, stats counters, `Saved Places` and `My Reviews` tabs, `<EditProfileModal />`, and `<PlaceDetailsDrawer />` integration)
- `IskolarsSaanTayo.Tests/Web/SupabasePlaceServiceTests.cs` (modify — add xUnit tests for `PlaceRankingsHelper.Build`)
- `IskolarsSaanTayo.Tests/Web/SupabaseProfileServiceTests.cs` (create — xUnit tests for `SupabaseProfileService`)

## 3. Technical Requirements & Edge Cases

### DI & Imports (`Program.cs`, `_Imports.razor`)
- [ ] In `IskolarsSaanTayo.Web/Program.cs`, register `IProfileService` -> `SupabaseProfileService` as scoped:
  - `builder.Services.AddScoped<IProfileService, SupabaseProfileService>();`
- [ ] In `IskolarsSaanTayo.Web/_Imports.razor`, add `@using IskolarsSaanTayo.Web.Services.Profile`.

### Auth State Refresh (`SupabaseAuthStateProvider.cs`)
- [ ] Add `public void NotifySessionUpdated() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());` to `SupabaseAuthStateProvider` so updating `DisplayName` in `ProfilePage` immediately refreshes the gold user badge in `DesktopTopNav.razor` and `MobileTopHeader.razor` without breaking any existing `ISupabaseAuthService` mocks.

### Rankings Logic (`PlaceModels.cs`)
- [ ] Keep all existing `PlaceFilterHelper` methods and overloads intact.
- [ ] Add `RankingsStats(int TotalRanked, int TotalReviews, double AverageRating)` record.
- [ ] Add `PlaceRankingsResult(IReadOnlyList<PlaceSummary> RankedPlaces, RankingsStats Stats)` record.
- [ ] Add `PlaceRankingsHelper.Build(IReadOnlyList<PlaceSummary> places, string? category = null)`:
  - Throws `ArgumentNullException` if `places` is `null`.
  - Excludes places with `ReviewCount <= 0` (matching WPF `RankingsView.xaml.cs`).
  - Applies case-insensitive `category` filter when `PlaceFilterHelper.IsCategoryFilterActive(category)` is `true`.
  - Sorts deterministically: `AverageRating` descending -> `ReviewCount` descending -> `Name` ascending (`StringComparer.OrdinalIgnoreCase`) -> `PlaceId` ascending (`StringComparer.OrdinalIgnoreCase`).
  - Computes `Stats`:
    - `TotalRanked = ranked.Count`
    - `TotalReviews = ranked.Sum(p => p.ReviewCount)`
    - `AverageRating = ranked.Count > 0 ? Math.Round(ranked.Average(p => p.AverageRating), 2) : 0.0`

### Profile Service (`Services/Profile/`)
- [ ] `UserProfileItem(string Id = "", string Username = "", string Email = "", string DisplayName = "", string Bio = "", string Role = "user")` record in `ProfileModels.cs`:
  - `EffectiveDisplayName`: returns `!string.IsNullOrWhiteSpace(DisplayName) ? DisplayName : (!string.IsNullOrWhiteSpace(Username) ? Username : "PUP Iskolar")`.
  - `AvatarInitial`: returns the first non-whitespace character of `EffectiveDisplayName` uppercased (`"I"` fallback).
- [ ] `UserReviewItem(string Id = "", string PlaceId = "", string PlaceName = "", string PlaceCategory = "", int Stars = 0, string Comment = "", DateTimeOffset CreatedAt = default, DateTimeOffset UpdatedAt = default)` record in `ProfileModels.cs`:
  - `EffectivePlaceName`: returns `!string.IsNullOrWhiteSpace(PlaceName) ? PlaceName : "Unnamed Place"`.
- [ ] `ProfileFailureReason` enum:
  - `None`, `NotConfigured`, `AuthRequired`, `ValidationFailed`, `NotFound`, `NetworkError`, `Timeout`, `ServerError`.
- [ ] Result wrappers in `ProfileModels.cs` with `Success(...)` and `Failure(...)` factory methods:
  - `ProfileLoadResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`, `UserProfileItem? Profile`.
  - `ProfileUpdateResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`, `UserProfileItem? Profile`.
  - `UserReviewsLoadResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`, `IReadOnlyList<UserReviewItem> Reviews`.
- [ ] `IProfileService`:
  - `bool IsConfigured { get; }`
  - `Task<ProfileLoadResult> GetCurrentProfileAsync(CancellationToken cancellationToken = default);`
  - `Task<ProfileUpdateResult> UpdateProfileAsync(string? displayName, string? bio, CancellationToken cancellationToken = default);`
  - `Task<UserReviewsLoadResult> GetMyReviewsAsync(CancellationToken cancellationToken = default);`
- [ ] `SupabaseProfileService`:
  - Uses the same `GetValidSessionAsync` pattern as `SupabaseRatingService`: reads `AuthSession` from `ISessionStorage.GetSessionAsync(cancellationToken)`; if `session` has a non-empty `AccessToken` and `session.ExpiresAtUtc <= DateTimeOffset.UtcNow.AddSeconds(60)` with a non-empty `RefreshToken`, refreshes via `ISupabaseAuthService.RefreshSessionAsync(session.RefreshToken, cancellationToken)`.
  - All 3 methods check `IsConfigured` first (returning `ProfileFailureReason.NotConfigured` without issuing any HTTP request) and require an authenticated session with non-empty `AccessToken` and `UserId` (returning `ProfileFailureReason.AuthRequired` without issuing any HTTP request).
  - `GetCurrentProfileAsync`: `GET {Url}/rest/v1/profiles?id=eq.{Uri.EscapeDataString(session.UserId)}&select=id,username,display_name,bio,role` with `apikey` and `Authorization: Bearer {accessToken}`. Empty array -> `ProfileFailureReason.NotFound`. Hydrates `Email` from `session.Email`.
  - `UpdateProfileAsync(string? displayName, string? bio)`:
    - Trims `displayName` and `bio` (`string trimmedDisplayName = (displayName ?? string.Empty).Trim();`, `string trimmedBio = (bio ?? string.Empty).Trim();`).
    - Validates `trimmedDisplayName.Length <= 80` and `trimmedBio.Length <= 300`; if exceeded, returns `ProfileFailureReason.ValidationFailed` without issuing any HTTP request.
    - Sends `PATCH {Url}/rest/v1/profiles?id=eq.{Uri.EscapeDataString(session.UserId)}` with `Prefer: return=representation` and JSON body `{ "display_name", "bio" }` (NEVER sends `"role"`, respecting the `profiles_prevent_role_escalation` trigger).
    - If the returned array is empty, returns `ProfileFailureReason.NotFound`.
    - On success, updates `session.DisplayName = updated.DisplayName` and persists via `ISessionStorage.SetSessionAsync(session, cancellationToken)`. Hydrates `Email` from `session.Email`.
  - `GetMyReviewsAsync`: `GET {Url}/rest/v1/place_ratings?user_id=eq.{Uri.EscapeDataString(session.UserId)}&select=id,place_id,user_id,stars,comment,created_at,updated_at,places(name,category)&order=updated_at.desc` with `apikey` and `Authorization: Bearer {accessToken}`. Handles null `places` embed gracefully (falls back to empty `PlaceName`/`PlaceCategory`).
  - All DTOs use explicit `[JsonPropertyName]` snake_case attributes so Release IL trimming never breaks (de)serialization.
  - Catch `HttpRequestException` -> `NetworkError`, `TaskCanceledException` (when `!cancellationToken.IsCancellationRequested`) -> `Timeout`, `401`/`403` -> `AuthRequired`, `JsonException` / `NotSupportedException` / other non-2xx -> `ServerError`. Never throw unhandled exceptions.

### Rankings Page (`RankingsPage.razor`)
- [ ] `@page "/rankings"` inside default `MainLayout`.
- [ ] Loads places via `IPlaceService.GetPlacesAsync()` and saved IDs via `ISavedPlaceService.GetSavedPlaceIdsAsync()`.
- [ ] Category filter chips: `All`, `Chill & Fun`, `Study Nook`, `Food Trip` (from `PlaceConstants.Categories`).
- [ ] Computes rankings via `PlaceRankingsHelper.Build(_allPlaces, _selectedCategory)`.
- [ ] Clicking any podium card (1st / 2nd) or ranked row (3+) opens `<PlaceDetailsDrawer />`.
- [ ] Wiring `OnRatingSummaryChanged` updates the in-memory `PlaceSummary` list (`place with { AverageRating = ..., ReviewCount = ... }`) and immediately recalculates podium, ranks, and stats.
- [ ] Wiring `OnToggleBookmark` persists via `ISavedPlaceService` with `_bookmarkBusyIds` guard and `IToastService` feedback (`"Place saved!"`, `"Removed from saved places."`, or `"Sign in to bookmark places."`).

### Profile Page (`ProfilePage.razor`) & `EditProfileModal.razor`
- [ ] `@page "/profile"` inside default `MainLayout`, wrapped in `<AuthorizeView>` (keeps guest prompt in `<NotAuthorized>`).
- [ ] Loads profile (`IProfileService.GetCurrentProfileAsync`), reviews (`IProfileService.GetMyReviewsAsync`), saved IDs (`ISavedPlaceService.GetSavedPlaceIdsAsync`), and places (`IPlaceService.GetPlacesAsync`) in parallel on initialization when authenticated.
- [ ] Hero banner displays gold avatar initial, `EffectiveDisplayName`, `@username`, role badge (`Admin` in `bg-pup-gold text-ink-primary` when admin, `Iskolar` in `bg-white/15 text-white` when user), email, bio (or subtle prompt if empty), summary counts (`Saved` and `Reviews`), and `"Edit Profile"` button.
- [ ] `EditProfileModal.razor`:
  - Edits `DisplayName` (max 80) and `Bio` (max 300) with live character counters (`{len}/80`, `{len}/300`), inline validation/error banner, `Escape` key to close, and backdrop click to close (when not saving).
  - On save success: updates profile in `ProfilePage`, calls `SupabaseAuthStateProvider.NotifySessionUpdated()`, closes modal, and shows `"Profile updated!"` toast via `IToastService`.
- [ ] Segmented tabs (`Saved Places ({N})` / `My Reviews ({M})`):
  - `Saved Places`: responsive 1–3 column grid of `<PlaceCard />` items matching `SavedPlaceIds`. Clicking a card opens `<PlaceDetailsDrawer />`; clicking bookmark unsaves immediately, updates `_savedPlaceIds` + count, and shows toast.
  - `My Reviews`: list of review cards showing `EffectivePlaceName`, category pill (when non-empty), 1–5 stars, formatted `UpdatedAt`, comment, `"View & Edit"` button (opens `<PlaceDetailsDrawer />` if the place is loaded in memory, else navigates to `/browse?placeId={placeId}`), and `"Delete"` button with inline confirm/cancel calling `IRatingService.DeleteRatingAsync`, removing the review from `_reviews`, updating matching `PlaceSummary` if loaded, and showing `"Rating deleted."` toast.
  - When `PlaceDetailsDrawer` notifies `OnRatingSummaryChanged`, refreshes `GetMyReviewsAsync()` and updates the matching `PlaceSummary` in memory so both tabs stay in sync.

### Automated Unit Tests
- [ ] Modify `IskolarsSaanTayo.Tests/Web/SupabasePlaceServiceTests.cs`: add xUnit tests for `PlaceRankingsHelper.Build` covering:
  - Unrated places (`ReviewCount <= 0`) excluded.
  - Deterministic sort order (`AverageRating` desc -> `ReviewCount` desc -> `Name` asc -> `PlaceId` asc).
  - Category filtering (`All` vs specific category, case-insensitive).
  - Empty result stats (`TotalRanked = 0, TotalReviews = 0, AverageRating = 0.0`) and non-empty stats calculation.
- [ ] Create `IskolarsSaanTayo.Tests/Web/SupabaseProfileServiceTests.cs` covering:
  - `GetCurrentProfileAsync`: happy path (headers, URL, DTO mapping, `Email` hydration, `EffectiveDisplayName` / `AvatarInitial`), unconfigured (`NotConfigured`), anonymous (`AuthRequired`), expired-token refresh via `RefreshSessionAsync`, empty response array (`NotFound`), and network/timeout/HTTP errors.
  - `UpdateProfileAsync`: `PATCH` URL + `Prefer: return=representation` header + payload containing `display_name` and `bio` and omitting `role`, `ISessionStorage.SetSessionAsync` called with updated `DisplayName`, >80 display name / >300 bio -> `ValidationFailed` without HTTP call, empty response -> `NotFound`, anonymous -> `AuthRequired`, and error paths.
  - `GetMyReviewsAsync`: `GET` URL + `places(name,category)` embed mapping, null `places` embed fallback (`EffectivePlaceName`), anonymous (`AuthRequired`), and error paths.

## 4. UI & UX Specification
Approved via `ui-ux-designer` against `docs/DESIGN_SYSTEM.md`.

- **Host & Viewport Targets:** Default `MainLayout.razor` (`max-w-7xl` scrolling container), verified at **Desktop (`1440x900`, `>= 1024px`)** and **Mobile (`390x844`, `< 1024px`)**.
- **Layout Wireframes:**
  ```text
  Rankings (/rankings) — Desktop (>= 1024px):
  ┌──────────────────────────────────────────────────────────────────────────────────┐
  │ DesktopTopNav (h-16, bg-pup-maroon)                                              │
  ├──────────────────────────────────────────────────────────────────────────────────┤
  │ ┌──────────────────────────────────────────────────────────────────────────────┐ │
  │ │ Hero Banner (bg-gradient-to-r from-pup-maroon to-pup-maroon-bright)          │ │
  │ │ TOP RANKED PLACES — The best spots around PUP as rated by Iskolars!          │ │
  │ └──────────────────────────────────────────────────────────────────────────────┘ │
  │ [ All ] [ Chill & Fun ] [ Study Nook ] [ Food Trip ]                             │
  │ ┌───────────────────────────────────┐  ┌───────────────────────────────────────┐ │
  │ │ 1ST PLACE / CHAMPION (border-gold)│  │ 2ND PLACE / RUNNER-UP (border-silver) │ │
  │ │ Place Name | Category | 4.9 ★ (12)│  │ Place Name | Category | 4.7 ★ (8)     │ │
  │ └───────────────────────────────────┘  └───────────────────────────────────────┘ │
  │ ┌──────────────────────────────────────────────────────────────────────────────┐ │
  │ │ #3  Place Name  [Category]  Description excerpt                 4.5 ★ (5)    │ │
  │ └──────────────────────────────────────────────────────────────────────────────┘ │
  │ ┌──────────────────────────────────────────────────────────────────────────────┐ │
  │ │ Stats Summary (bg-cream-card, border-cream-border)                           │ │
  │ │       [ Total Ranked ]          [ Total Reviews ]        [ Average Rating ]  │ │
  │ └──────────────────────────────────────────────────────────────────────────────┘ │
  └──────────────────────────────────────────────────────────────────────────────────┘

  Rankings (/rankings) — Mobile (< 1024px):
  ┌──────────────────────────────────────────────┐
  │ MobileTopHeader (h-14, bg-pup-maroon)        │
  ├──────────────────────────────────────────────┤
  │ [ Hero Banner (compact) ]                    │
  │ [ All ] [ Chill & Fun ] [ Study Nook ] ...   │  <- Horizontal scroll chips
  │ [ 1ST PLACE / CHAMPION Card ]                │  <- Stacked 1-column
  │ [ 2ND PLACE / RUNNER-UP Card ]               │
  │ [ #3 Ranked Row ]                            │
  │ [ Stats Summary (3-col compact) ]            │
  ├──────────────────────────────────────────────┤
  │ MobileBottomNav (fixed bottom)               │
  └──────────────────────────────────────────────┘

  Profile (/profile) — Desktop (>= 1024px) & Mobile (< 1024px):
  ┌──────────────────────────────────────────────────────────────────────────────────┐
  │ Hero Banner (bg-pup-maroon, text-white, rounded-[var(--radius-card)])            │
  │ [Initial (bg-pup-gold)]  DisplayName (@username) [Role]          [Edit Profile]  │
  │                          email@pup.edu.ph  |  Bio                                │
  │                          [ N Saved ]  [ M Reviews ]                              │
  ├──────────────────────────────────────────────────────────────────────────────────┤
  │ [ Saved Places (N) ]  [ My Reviews (M) ]   (role="tablist")                      │
  ├──────────────────────────────────────────────────────────────────────────────────┤
  │ Saved Places tab: 1–3 col grid of <PlaceCard />                                  │
  │ My Reviews tab:   Review cards w/ place name, stars, date, comment,              │
  │                   [ View & Edit ]  [ Delete -> Confirm / Cancel ]                │
  └──────────────────────────────────────────────────────────────────────────────────┘

  EditProfileModal (Desktop centered max-w-lg / Mobile full-screen sheet):
  ┌──────────────────────────────────────────────────────┐
  │ Edit Profile (bg-cream-card, border-cream-border) [X]│
  ├──────────────────────────────────────────────────────┤
  │ Display Name (max 80) + live counter                 │
  │ Bio (max 300, textarea) + live counter               │
  │ [Inline error alert if validation/save fails]        │
  ├──────────────────────────────────────────────────────┤
  │                          [ Cancel ]  [ Save Changes ]│
  └──────────────────────────────────────────────────────┘
  ```
- **Tokens & Visual Styling (`Styles/app.css` & `docs/DESIGN_SYSTEM.md`):**
  - **Rankings Hero:** `bg-gradient-to-r from-pup-maroon to-pup-maroon-bright text-white rounded-[var(--radius-card)] shadow-card`.
  - **1st Place Card:** `border-2 border-pup-gold bg-cream-card rounded-[var(--radius-card)] shadow-card hover:shadow-overlay`, badge `bg-pup-gold-champion text-ink-primary` (`1ST PLACE` / `CHAMPION`).
  - **2nd Place Card:** `border-2 border-rank-silver bg-surface-card rounded-[var(--radius-card)] shadow-card hover:border-cream-border hover:shadow-overlay`, badge `bg-rank-silver text-ink-primary` (`2ND PLACE` / `RUNNER-UP`).
  - **Desktop Podium Grid:** `grid-cols-1 lg:grid-cols-2 gap-5`.
  - **3+ Rank Rows:** `rounded-[var(--radius-card)] border border-black/10 bg-surface-card hover:border-cream-border hover:shadow-overlay`, `#3`, `#4`, ... rank badge + place name + category badge + description excerpt + star rating (`text-rating-star`) & review count.
  - **Stats Summary Card:** `rounded-[var(--radius-card)] border border-cream-border bg-cream-card` displaying `Total Ranked`, `Total Reviews`, and `Average Rating`.
  - **Profile Hero:** `bg-pup-maroon text-white rounded-[var(--radius-card)] shadow-card`, gold avatar circle (`bg-pup-gold text-pup-maroon`), `"Edit Profile"` button (`bg-pup-gold text-ink-primary hover:brightness-95`).
  - **Profile Tabs:** `role="tablist"`; active tab `bg-pup-maroon text-white`, inactive tab `border border-cream-border bg-cream-card text-ink-primary hover:bg-white`.
  - **EditProfileModal:** `role="dialog" aria-modal="true" aria-labelledby="edit-profile-title"`, `bg-cream-card border-b border-cream-border` header, `max-w-lg` centered on Desktop (`>= 1024px`), full-screen sheet on Mobile (`< 1024px`).
- **Interactive, Loading, Empty & Error States:**
  - **Rankings Loading:** Skeleton hero + 2 podium skeletons + 3 row skeletons (`animate-pulse`).
  - **Rankings Empty State:** `"No rated places yet."` (or `"No rated places in {category} yet."`) with `"Browse Places"` link to `/browse` (and `"Show all categories"` button when filtered).
  - **Profile Loading:** Skeleton hero + 3 card skeletons (`animate-pulse`).
  - **Saved Places Empty State:** `"You haven't saved any places yet."` with `"Browse Places"` link to `/browse`.
  - **My Reviews Empty State:** `"You haven't reviewed any places yet."` with `"Explore Places"` link to `/browse`.
  - **Supabase Unconfigured / Load Error:** `bg-warning-bg border-warning/30 text-warning` or `bg-danger-bg border-danger/30 text-danger` banner with `"Retry"` button (`min-h-[44px]`).
  - **Toast Feedback:** Via `IToastService` for profile save, bookmark toggle, and review delete.
- **Accessibility & Keyboard Flow:**
  - Semantic `<section aria-labelledby="rankings-heading">`, `<section aria-labelledby="profile-heading">`, `role="tablist"` / `role="tab"` (`aria-selected`), and `role="dialog" aria-modal="true" aria-labelledby="edit-profile-title"` for `EditProfileModal`.
  - Pressing `Escape` closes `EditProfileModal` (when not submitting) and `PlaceDetailsDrawer`.
  - All interactive buttons, filter chips, and tabs have `min-h-[44px]`, `cursor-pointer`, and `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-pup-gold focus-visible:ring-offset-2`.
  - Decorative SVG icons have `aria-hidden="true"`.

## 5. Acceptance Criteria (Definition of Done)
- [ ] `dotnet restore IskolarsSaanTayo.slnx` succeeds with exit code `0`.
- [ ] `dotnet build IskolarsSaanTayo.slnx` and `dotnet build IskolarsSaanTayo.slnx -c Release` pass with 0 errors and 0 warnings (WPF + Core + Web + Tests).
- [ ] `dotnet test IskolarsSaanTayo.slnx` passes with exit code `0` (all existing tests plus new `PlaceRankingsHelper` tests and `SupabaseProfileServiceTests`, 0 failed, 0 skipped).
- [ ] `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` succeeds with 0 errors and 0 warnings; remove temporary `dist/` afterward.
- [ ] Verified in browser at Desktop (`1440x900`) and Mobile (`390x844`):
  - `/rankings` renders podium (1st & 2nd), 3+ ranked rows, category filter chips, and stats summary without horizontal overflow; clicking any item opens `PlaceDetailsDrawer` and rating updates refresh rankings immediately.
  - `/profile` renders guest prompt when signed out; when signed in, renders maroon hero banner, `Saved Places` tab, `My Reviews` tab (with `View & Edit` and inline `Delete` confirmation), and `EditProfileModal` (`DisplayName`/`Bio` save updates hero and top-bar badge).

## Assumptions & Open Questions
- **Password Change Out of Scope:** Legacy WPF `EditProfileView` included an inline password change section. Per `personal/WEB_MIGRATION_PLAN.md`, `FEAT-009` scopes `ProfilePage` to `DisplayName`/`Bio` editing, `Saved Places`, and `My Reviews`. Password reset/change via Supabase GoTrue can be added in a separate future spec if needed.
