# Spec: [FEAT-008] Browse, Place Details, Ratings CRUD, and Bookmarks
- **Status:** Ready for OpenCode
- **Branch:** `feat/browse-place-details-ratings-and-bookmarks`
- **Depends on:** `docs/specs/FEAT-004-supabase-schema-rls-and-seed.md`, `docs/specs/FEAT-006-responsive-app-shell-desktop-and-mobile.md`, `docs/specs/FEAT-007-google-maps-interactive-map-view.md`

## 1. Objective
Replace the `BrowsePage.razor` placeholder (`/browse`) in `IskolarsSaanTayo.Web` with the responsive Browse Places experience and full Place Details drawer/sheet backed by Supabase PostgREST: multi-criteria search, filtering, and sorting over `public.place_rankings_view`, deep-linking from `/browse?placeId={id}` (linked from `MapPlacePreviewDrawer`), trimming-safe `IRatingService` (`SupabaseRatingService`) for 1–5 star ratings CRUD against `public.place_ratings`, and trimming-safe `ISavedPlaceService` (`SupabaseSavedPlaceService`) for bookmarking against `public.saved_places`.

## 2. Allowed File Scope
- `IskolarsSaanTayo.Web/Program.cs` (modify — register `IRatingService` -> `SupabaseRatingService` and `ISavedPlaceService` -> `SupabaseSavedPlaceService` as scoped)
- `IskolarsSaanTayo.Web/Services/Places/PlaceModels.cs` (modify — add `PlaceSortOption`, `PlaceFilterCriteria`, and `PlaceFilterHelper.FilterAndSort(IReadOnlyList<PlaceSummary>, PlaceFilterCriteria)` while keeping the existing 3-argument `PlaceFilterHelper.Filter(places, searchQuery, selectedCategory)` overload intact for `MapPage.razor` and existing tests)
- `IskolarsSaanTayo.Web/Services/Places/RatingModels.cs` (create — `PlaceRatingItem`, `RatingFailureReason`, `RatingLoadResult`, `RatingMutationResult`)
- `IskolarsSaanTayo.Web/Services/Places/IRatingService.cs` (create — `bool IsConfigured { get; }`, `GetRatingsForPlaceAsync`, `CreateRatingAsync`, `UpdateRatingAsync`, `DeleteRatingAsync`)
- `IskolarsSaanTayo.Web/Services/Places/SupabaseRatingService.cs` (create — trimming-safe PostgREST client for `public.place_ratings` with explicit `[JsonPropertyName]` DTOs, session access-token resolution/refresh via `ISessionStorage` + `ISupabaseAuthService`, authenticated `profiles(username,display_name)` embed, and anon-safe fallback query without `profiles` embed)
- `IskolarsSaanTayo.Web/Services/Places/SavedPlaceModels.cs` (create — `SavedPlaceFailureReason`, `SavedPlacesLoadResult`, `BookmarkMutationResult`)
- `IskolarsSaanTayo.Web/Services/Places/ISavedPlaceService.cs` (create — `bool IsConfigured { get; }`, `GetSavedPlaceIdsAsync`, `SavePlaceAsync`, `UnsavePlaceAsync`)
- `IskolarsSaanTayo.Web/Services/Places/SupabaseSavedPlaceService.cs` (create — trimming-safe PostgREST client for `public.saved_places` using authenticated bearer token from `ISessionStorage` + `ISupabaseAuthService`)
- `IskolarsSaanTayo.Web/Components/Shared/StarRatingInput.razor` (create — accessible 1–5 star rating input control with `Value`, `ValueChanged`, `Disabled`, hover preview, and `min-h-[44px] min-w-[44px]` star buttons)
- `IskolarsSaanTayo.Web/Components/Shared/PlaceCard.razor` (create — reusable responsive place card with 16:9 photo + safe URL check + fallback, bookmark toggle button with `stopPropagation`, rating summary, distance from PUP Main Campus, description excerpt, and semantic `<PillTag />` chips)
- `IskolarsSaanTayo.Web/Components/Shared/PlaceDetailsDrawer.razor` (create — responsive right slide-over drawer on Desktop `>= 1024px` and full-screen sheet on Mobile `< 1024px` with hero photo, bookmark toggle, rating summary, distance + Google Maps link, semantic `<PillTag />` row, interactive 1–5 star rating create/edit/delete flow with inline delete confirmation, and student reviews list)
- `IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor` (modify — replace placeholder with full Browse page inside `MainLayout`: sticky filter/sort bar on Desktop, horizontal category chips + collapsible Filters drawer/panel on Mobile, responsive 1–4 column `<PlaceCard />` grid, `/browse?placeId={id}` query parameter deep-link support, live rating summary sync on CRUD, and `<PlaceDetailsDrawer />` integration)
- `IskolarsSaanTayo.Tests/Web/SupabasePlaceServiceTests.cs` (modify — add xUnit tests for `PlaceFilterHelper.FilterAndSort` covering budget, venue type, amenities, payment methods, saved-only filter, and all 4 sort options)
- `IskolarsSaanTayo.Tests/Web/SupabaseRatingServiceTests.cs` (create — xUnit tests for `SupabaseRatingService`)
- `IskolarsSaanTayo.Tests/Web/SupabaseSavedPlaceServiceTests.cs` (create — xUnit tests for `SupabaseSavedPlaceService`)

## 3. Technical Requirements & Edge Cases

### DI (`Program.cs`)
- [ ] In `IskolarsSaanTayo.Web/Program.cs`, register `IRatingService` -> `SupabaseRatingService` and `ISavedPlaceService` -> `SupabaseSavedPlaceService` as scoped services:
  - `builder.Services.AddScoped<IRatingService, SupabaseRatingService>();`
  - `builder.Services.AddScoped<ISavedPlaceService, SupabaseSavedPlaceService>();`
- [ ] `_Imports.razor` already includes `@using IskolarsSaanTayo.Web.Components.Shared`, `@using IskolarsSaanTayo.Web.Services.Places`, and `@using IskolarsSaanTayo.Web.Services.UI` (no edit needed).

### Extended Filtering & Sorting (`PlaceModels.cs`)
- [ ] Keep `PlaceFilterHelper.Filter(IReadOnlyList<PlaceSummary> places, string? searchQuery, string? selectedCategory)` unchanged so `MapPage.razor` and existing `PlaceFilterHelperTests` continue to work without modification.
- [ ] Add `PlaceSortOption` enum:
  - `NameAsc`
  - `HighestRated`
  - `MostReviewed`
  - `NearestToPup`
- [ ] Add `PlaceFilterCriteria` record:
  - `string? SearchQuery`
  - `string? Category`
  - `string? Budget`
  - `string? VenueType`
  - `bool RequireWifi`
  - `bool RequireCharging`
  - `bool RequireCash`
  - `bool RequireOnlinePayment`
  - `bool SavedOnly`
  - `IReadOnlySet<string>? SavedPlaceIds`
  - `PlaceSortOption SortBy = PlaceSortOption.NameAsc`
- [ ] Add `PlaceFilterHelper.FilterAndSort(IReadOnlyList<PlaceSummary> places, PlaceFilterCriteria criteria)`:
  - Applies search + category (same semantics as `Filter`), plus exact case-insensitive `Budget` (ignoring `"All"` or blank) and `VenueType` (ignoring `"All"` or blank), boolean amenity/payment requirements (`HasWifi`, `HasCharging`, `AcceptsCash`, `AcceptsOnlinePayment`), and `SavedOnly` (matches `criteria.SavedPlaceIds?.Contains(place.PlaceId) == true` when `SavedOnly` is true).
  - Sorts deterministically:
    - `NameAsc`: `Name` ascending (`StringComparer.OrdinalIgnoreCase`), then `PlaceId` ascending.
    - `HighestRated`: `AverageRating` descending -> `ReviewCount` descending -> `Name` ascending (`StringComparer.OrdinalIgnoreCase`).
    - `MostReviewed`: `ReviewCount` descending -> `AverageRating` descending -> `Name` ascending (`StringComparer.OrdinalIgnoreCase`).
    - `NearestToPup`: places with `HasValidCoordinates == true` first, ordered by `CoordinateValidator.CalculateDistanceMeters(PlaceConstants.PupMainCampusLatitude, PlaceConstants.PupMainCampusLongitude, p.Latitude!.Value, p.Longitude!.Value)` ascending; places without valid coordinates placed last; tie-broken by `Name` ascending (`StringComparer.OrdinalIgnoreCase`).

### Supabase Ratings Service (`IRatingService`, `SupabaseRatingService`, `RatingModels.cs`)
- [ ] `PlaceRatingItem` record in `RatingModels.cs`:
  - `string Id`, `string PlaceId`, `string UserId`, `int Stars`, `string Comment`, `DateTimeOffset CreatedAt`, `DateTimeOffset UpdatedAt`, `string ReviewerDisplayName`, `string ReviewerUsername`.
  - Include helper `EffectiveReviewerName`: returns `!string.IsNullOrWhiteSpace(ReviewerDisplayName) ? ReviewerDisplayName : (!string.IsNullOrWhiteSpace(ReviewerUsername) ? $"@{ReviewerUsername}" : "PUP Iskolar")`.
- [ ] `RatingFailureReason` enum:
  - `None`, `NotConfigured`, `AuthRequired`, `ValidationFailed`, `DuplicateRating`, `NotFound`, `NetworkError`, `Timeout`, `ServerError`.
- [ ] `RatingLoadResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`, `IReadOnlyList<PlaceRatingItem> Ratings`, with `Success(...)` and `Failure(...)` factory methods.
- [ ] `RatingMutationResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`, `PlaceRatingItem? Rating`, with `Success(PlaceRatingItem? rating = null)` and `Failure(...)` factory methods.
- [ ] `IRatingService`:
  - `bool IsConfigured { get; }`
  - `Task<RatingLoadResult> GetRatingsForPlaceAsync(string placeId, CancellationToken cancellationToken = default);`
  - `Task<RatingMutationResult> CreateRatingAsync(string placeId, int stars, string? comment, CancellationToken cancellationToken = default);`
  - `Task<RatingMutationResult> UpdateRatingAsync(string ratingId, int stars, string? comment, CancellationToken cancellationToken = default);`
  - `Task<RatingMutationResult> DeleteRatingAsync(string ratingId, CancellationToken cancellationToken = default);`
- [ ] `SupabaseRatingService`:
  - Session helper reads `AuthSession` from `ISessionStorage.GetSessionAsync(cancellationToken)`. If `session` has a non-empty `AccessToken` and `session.ExpiresAtUtc <= DateTimeOffset.UtcNow.AddSeconds(60)` with a non-empty `RefreshToken`, refreshes via `ISupabaseAuthService.RefreshSessionAsync(session.RefreshToken, cancellationToken)`.
  - **RLS-Aware Read (`GetRatingsForPlaceAsync`):**
    - Per `supabase/migrations/20261222000002_rls_and_rpcs.sql`, `public.place_ratings` grants `SELECT` to `anon, authenticated`, whereas `public.profiles` grants `SELECT` to `authenticated` ONLY.
    - When an authenticated `AccessToken` is available: send `Authorization: Bearer {accessToken}` and request `GET {Url}/rest/v1/place_ratings?place_id=eq.{Uri.EscapeDataString(placeId)}&select=id,place_id,user_id,stars,comment,created_at,updated_at,profiles(username,display_name)&order=updated_at.desc`.
    - When unauthenticated: send `Authorization: Bearer {AnonKey}` and request `GET {Url}/rest/v1/place_ratings?place_id=eq.{Uri.EscapeDataString(placeId)}&select=id,place_id,user_id,stars,comment,created_at,updated_at&order=updated_at.desc` (omitting `profiles` embed so PostgREST never returns 401/403).
  - **Write Operations (require authenticated session; otherwise return `RatingFailureReason.AuthRequired` without issuing any HTTP request):**
    - Validate `stars` in `[1..5]` and `(comment ?? string.Empty).Trim().Length <= 500`; if invalid, return `RatingFailureReason.ValidationFailed` without issuing any HTTP request.
    - `CreateRatingAsync`: `POST {Url}/rest/v1/place_ratings` with `Prefer: return=representation` and JSON body `{ "place_id", "user_id", "stars", "comment" }`. Map HTTP `409 Conflict` to `DuplicateRating`.
    - `UpdateRatingAsync`: `PATCH {Url}/rest/v1/place_ratings?id=eq.{Uri.EscapeDataString(ratingId)}&user_id=eq.{Uri.EscapeDataString(session.UserId)}` with `Prefer: return=representation` and JSON body `{ "stars", "comment" }`. If the returned array is empty, return `RatingFailureReason.NotFound`.
    - `DeleteRatingAsync`: `DELETE {Url}/rest/v1/place_ratings?id=eq.{Uri.EscapeDataString(ratingId)}&user_id=eq.{Uri.EscapeDataString(session.UserId)}`.
  - All DTOs use explicit `[JsonPropertyName]` snake_case attributes so Release IL trimming never breaks deserialization.
  - Catch `HttpRequestException` -> `NetworkError`, `TaskCanceledException` (when `!cancellationToken.IsCancellationRequested`) -> `Timeout`, `401`/`403` -> `AuthRequired`, `JsonException` / `NotSupportedException` / other non-2xx -> `ServerError`. Never throw unhandled exceptions.

### Supabase Saved Places Service (`ISavedPlaceService`, `SupabaseSavedPlaceService`, `SavedPlaceModels.cs`)
- [ ] `SavedPlaceFailureReason` enum: `None`, `NotConfigured`, `AuthRequired`, `NetworkError`, `Timeout`, `ServerError`.
- [ ] `SavedPlacesLoadResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`, `IReadOnlySet<string> SavedPlaceIds`.
- [ ] `BookmarkMutationResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`.
- [ ] `ISavedPlaceService`:
  - `bool IsConfigured { get; }`
  - `Task<SavedPlacesLoadResult> GetSavedPlaceIdsAsync(CancellationToken cancellationToken = default);`
  - `Task<BookmarkMutationResult> SavePlaceAsync(string placeId, CancellationToken cancellationToken = default);`
  - `Task<BookmarkMutationResult> UnsavePlaceAsync(string placeId, CancellationToken cancellationToken = default);`
- [ ] `SupabaseSavedPlaceService`:
  - `GetSavedPlaceIdsAsync`: if `!IsConfigured`, return `SavedPlaceFailureReason.NotConfigured`; if unauthenticated (no valid session), return `SavedPlacesLoadResult.Success(new HashSet<string>())` without issuing an HTTP request so anonymous browsing works seamlessly; if authenticated, `GET {Url}/rest/v1/saved_places?select=place_id&user_id=eq.{Uri.EscapeDataString(session.UserId)}` with `apikey` and `Authorization: Bearer {accessToken}`.
  - `SavePlaceAsync`: requires auth (`AuthRequired` if not signed in); `POST {Url}/rest/v1/saved_places` with `Prefer: return=minimal,resolution=ignore-duplicates` and JSON body `{ "user_id", "place_id" }`.
  - `UnsavePlaceAsync`: requires auth (`AuthRequired` if not signed in); `DELETE {Url}/rest/v1/saved_places?user_id=eq.{Uri.EscapeDataString(session.UserId)}&place_id=eq.{Uri.EscapeDataString(placeId)}`.
  - Uses explicit `[JsonPropertyName]` DTOs and handles network/timeout/HTTP/JSON errors without throwing unhandled exceptions.

### Browse Page & Deep-Link Behavior (`BrowsePage.razor`)
- [ ] `@page "/browse"` inside default `MainLayout`.
- [ ] Supports `[SupplyParameterFromQuery(Name = "placeId")] public string? PlaceId { get; set; }`. When `PlaceId` matches a loaded place, opens `<PlaceDetailsDrawer />` automatically. If `PlaceId` is non-empty and not found after load, shows a warning toast `"That place could not be found."` via `IToastService` without crashing. Closing the drawer clears selection and replaces the URL to `/browse` when `placeId` was present.
- [ ] Guards per-place bookmark toggling with `HashSet<string> _bookmarkBusyIds` so rapid double-clicks cannot race; displays `IToastService` feedback (`"Place saved!"`, `"Removed from saved places."`, or `"Sign in to bookmark places."` when anonymous).
- [ ] When `PlaceDetailsDrawer` notifies `OnRatingSummaryChanged` with `(PlaceId, AverageRating, ReviewCount)`, `BrowsePage` updates that `PlaceSummary` record in memory (`place with { AverageRating = ..., ReviewCount = ... }`) so card ratings and sort order stay immediately in sync.

### Automated Unit Tests
- [ ] Modify `IskolarsSaanTayo.Tests/Web/SupabasePlaceServiceTests.cs`: extend `PlaceFilterHelperTests` to test `PlaceFilterHelper.FilterAndSort` for budget, venue type, Wi-Fi, charging, cash, online payment, saved-only filtering, and all 4 `PlaceSortOption` values (`NameAsc`, `HighestRated`, `MostReviewed`, `NearestToPup` including places missing coordinates).
- [ ] Create `IskolarsSaanTayo.Tests/Web/SupabaseRatingServiceTests.cs` covering:
  - Authenticated `GetRatingsForPlaceAsync` with `profiles(username,display_name)` embed mapping and `EffectiveReviewerName` fallback chain.
  - Anonymous `GetRatingsForPlaceAsync` omitting `profiles` embed and falling back to `"PUP Iskolar"`.
  - `CreateRatingAsync` (headers, payload, `409 Conflict` -> `DuplicateRating`, invalid stars/comment -> `ValidationFailed`, unauthenticated -> `AuthRequired`).
  - `UpdateRatingAsync` (`PATCH` URL, empty response array -> `NotFound`).
  - `DeleteRatingAsync` (`DELETE` URL) and unconfigured/network/timeout/HTTP error handling.
- [ ] Create `IskolarsSaanTayo.Tests/Web/SupabaseSavedPlaceServiceTests.cs` covering:
  - `GetSavedPlaceIdsAsync` (anonymous returns empty success without HTTP call; authenticated fetches and maps `place_id` set).
  - `SavePlaceAsync` (`POST` + `resolution=ignore-duplicates` header) and `UnsavePlaceAsync` (`DELETE` URL).
  - Unauthenticated guard (`AuthRequired`) and unconfigured/network/timeout/HTTP error handling.

## 4. UI & UX Specification
Approved via `ui-ux-designer` against `docs/DESIGN_SYSTEM.md`.

- **Host & Viewport Targets:** Default `MainLayout.razor` (`max-w-7xl` scrolling container), verified at **Desktop (`1440x900`, `>= 1024px`)** and **Mobile (`390x844`, `< 1024px`)**.
- **Layout Wireframes:**
  ```text
  Desktop (>= 1024px):
  ┌──────────────────────────────────────────────────────────────────────────────────┐
  │ DesktopTopNav (h-16, bg-pup-maroon)                                              │
  ├──────────────────────────────────────────────────────────────────────────────────┤
  │ Browse places                                        "{N} places"  [Sort v]      │
  │ ┌──────────────────────────────────────────────────────────────────────────────┐ │
  │ │ Sticky Filter Bar (bg-surface-card, rounded-[var(--radius-card)])            │ │
  │ │ [Search places...]  [All][Chill & Fun][Study Nook][Food Trip]                │ │
  │ │ [Budget v] [Venue v] [Wi-Fi] [Charging] [Cash] [Online] [Saved] [Clear]      │ │
  │ └──────────────────────────────────────────────────────────────────────────────┘ │
  │ ┌──────────────┐ ┌──────────────┐ ┌──────────────┐ ┌──────────────┐              │
  │ │ PlaceCard    │ │ PlaceCard    │ │ PlaceCard    │ │ PlaceCard    │  (2-4 cols)  │
  │ └──────────────┘ └──────────────┘ └──────────────┘ └──────────────┘              │
  │                                  ┌─────────────────────────────────────────────┐ │
  │ (When place selected)            │ PlaceDetailsDrawer (w-full max-w-[480px])   │ │
  │  bg-black/40 backdrop            │ [Hero Photo + Bookmark] [Rating + Distance] │ │
  │                                  │ [Pills] [My Rating Form / Reviews List]     │ │
  │                                  └─────────────────────────────────────────────┘ │
  └──────────────────────────────────────────────────────────────────────────────────┘

  Mobile (< 1024px):
  ┌──────────────────────────────────────────────┐
  │ MobileTopHeader (h-14, bg-pup-maroon)        │
  ├──────────────────────────────────────────────┤
  │ Browse places                   "{N} places" │
  │ [ Search places...                         ] │
  │ [All] [Chill & Fun] [Study Nook] [Food Trip] │  <- Horizontal scroll chips
  │ [ Filters (count) ]            [ Sort v ]    │  <- Collapsible filter panel
  │ ┌──────────────────────────────────────────┐ │
  │ │ PlaceCard (1-column feed)                │ │
  │ └──────────────────────────────────────────┘ │
  │ (When place selected: full-screen inset-0    │
  │  PlaceDetailsDrawer sheet)                   │
  ├──────────────────────────────────────────────┤
  │ MobileBottomNav (fixed bottom)               │
  └──────────────────────────────────────────────┘
  ```
- **Tokens & Visual Styling (`Styles/app.css` & `docs/DESIGN_SYSTEM.md`):**
  - **Place Cards (`PlaceCard.razor`):** `rounded-[var(--radius-card)] border border-black/10 bg-surface-card shadow-card hover:border-cream-border hover:shadow-overlay transition`.
  - **Bookmark Toggle:** `text-save-star` (`#F59E0B`) filled star when saved, `text-ink-secondary` outline star when unsaved, over `bg-white/90 backdrop-blur-xs rounded-full` on the card photo (`stopPropagation` so clicking bookmark does not open the drawer).
  - **Drawer Header (`PlaceDetailsDrawer.razor`):** `bg-cream-card border-b border-cream-border` (aligned with `MapPlacePreviewDrawer.razor` and WPF `PlaceDetailsView.xaml`).
  - **Already-Rated Box:** `bg-success-bg border border-success/30 rounded-[var(--radius-pill)] p-4` with `"Edit Rating"` and `"Delete Rating"` buttons (plus inline confirm/cancel for delete).
  - **Star Display & `StarRatingInput`:** `text-rating-star` (`#FBC02D`) for filled stars, `text-black/20` for unfilled stars.
  - **Semantic Pills:** Reuse `<PillTag />` (`.pill-price-low`, `.pill-price-mid`, `.pill-price-high`, `.pill-amenity`, `.pill-payment`, `.pill-env`).
- **Interactive, Loading, Empty & Error States:**
  - **Initial Load:** 8 skeleton cards (`animate-pulse`) in the responsive grid.
  - **Empty Filter Match:** `"No places match your filters"` empty state with a `"Clear filters"` button (`min-h-[44px]`).
  - **Supabase Unconfigured / Load Error:** `bg-warning-bg border-warning/30 text-warning` or `bg-danger-bg border-danger/30 text-danger` banner with `"Retry"` button (`min-h-[44px]`).
  - **Ratings States in Drawer:** Loading skeleton rows, `"No ratings yet — be the first!"` empty state, or error banner with `"Retry"`.
  - **Unauthenticated User in Drawer:** Friendly `"Sign in to rate or bookmark this place"` banner with `"Sign in"` link to `/auth/user`.
  - **Missing/Broken Photo URL:** Renders a clean maroon-tinted placeholder with the place's category label (never a broken image icon); only absolute `http`/`https` URLs are rendered.
  - **Toast Feedback:** Via `IToastService` for rating create/update/delete and bookmark save/unsave/auth-required.
- **Accessibility & Keyboard Flow:**
  - Semantic `<section aria-labelledby="browse-heading">` and `<div role="dialog" aria-modal="true" aria-labelledby="place-details-title">` for `PlaceDetailsDrawer`.
  - Pressing `Escape` closes `PlaceDetailsDrawer`.
  - `StarRatingInput` uses `role="radiogroup"` with 5 `role="radio"` buttons (`aria-checked`, `aria-label="1 star"` through `"5 stars"`, `min-h-[44px] min-w-[44px]`).
  - All filter chips and bookmark toggles use `aria-pressed` and descriptive `aria-label`.
  - All interactive controls have `min-h-[44px]`, `cursor-pointer`, and `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-pup-gold focus-visible:ring-offset-2`.
  - Decorative SVG icons have `aria-hidden="true"`.

## 5. Acceptance Criteria (Definition of Done)
- [ ] `dotnet restore IskolarsSaanTayo.slnx` succeeds with exit code `0`.
- [ ] `dotnet build IskolarsSaanTayo.slnx` and `dotnet build IskolarsSaanTayo.slnx -c Release` pass with 0 errors and 0 warnings (WPF + Core + Web + Tests).
- [ ] `dotnet test IskolarsSaanTayo.slnx` passes with exit code `0` (all existing tests plus new `SupabaseRatingServiceTests`, `SupabaseSavedPlaceServiceTests`, and extended `PlaceFilterHelperTests`, 0 failed, 0 skipped).
- [ ] `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` succeeds with 0 errors and 0 warnings; remove temporary `dist/` afterward.
- [ ] Verified in browser at Desktop (`1440x900`) and Mobile (`390x844`):
  - Responsive grid/feed and filter/sort controls work without horizontal overflow.
  - `/browse?placeId={id}` deep-link from Map View opens `PlaceDetailsDrawer` for the selected place.
  - Drawer opens/closes cleanly (including `Escape` key) and shows semantic pills, distance from PUP, Google Maps link, and reviews.
  - Anonymous users see graceful sign-in prompts without 401/403 errors; authenticated users can create, edit, and delete ratings and toggle bookmarks with persistence across refresh.
