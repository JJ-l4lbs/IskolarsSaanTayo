# Review Log: [FEAT-008] Browse, Place Details, Ratings CRUD, and Bookmarks

## Round 1 (2026-12-22)

**Verdict:** `CHANGES REQUESTED`

### Verification Gates
- `dotnet restore IskolarsSaanTayo.slnx` — **PASS** (exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — **PASS** (`273` passed, `0` failed, `0` skipped)
- `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` — **Deferred to Round 2** (re-run after Major fix)
- **Targeted UI & Functional Verification Gate (Desktop `1440x900` & Mobile `390x844`):** **Deferred to Round 2** (blocked by Major filter-toggle defect in `BrowsePage.razor`)
- **Scope & Hygiene Check:** All FEAT-008 implementation/test files match Section 2 Allowed File Scope. `.gitignore` has an out-of-scope uncommitted edit (`+appsettings.Development.json`) that should be kept separate from the FEAT-008 commit. No `bin/`, `obj/`, `z-temp/`, or secret files staged.

### Findings

#### Critical
None.

#### Major
1. **`[Confirmed]` Feature and Saved filter toggle buttons never re-run filtering (`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor:51-57`)**
   - **Details:** The five toggle buttons in `toggleFilters` (`Wi-Fi`, `Charging`, `Cash`, `Online`, `Saved`) mutate `_requireWifi`, `_requireCharging`, `_requireCash`, `_requireOnlinePayment`, and `_savedOnly` via inline lambdas without calling `ApplyFilters()`. Clicking any of these toggles updates the active button style and `AdvancedFilterCount`, but `_filteredPlaces` is never recomputed, so the rendered place grid does not filter until another control (search, category, budget, venue, or sort) is changed.
   - **Fix:** Replace the inline boolean assignments with toggle helpers (or invoke `ApplyFilters()` inside each handler) so toggling any of the 5 filters immediately recomputes `_filteredPlaces`.

#### Minor
1. **`[Confirmed]` Deep-link warning toast fires even when initial place load fails (`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor:449-451`)**
   - **Details:** `LoadDataAsync()` sets `_hasLoaded = true` and calls `ApplyDeepLink()` unconditionally after `PlaceService.GetPlacesAsync`. If the load fails (`!_loadSucceeded`), `_places` is empty, so navigating to `/browse?placeId={id}` while offline or unconfigured shows a misleading `"That place could not be found."` warning toast on top of the load error banner.
   - **Fix:** Only call `ApplyDeepLink()` (in both `LoadDataAsync()` and `OnParametersSet()`) when `_loadSucceeded` is `true`.

2. **`[Confirmed]` Orphan `"Your rating"` heading rendered for anonymous users (`IskolarsSaanTayo.Web/Components/Shared/PlaceDetailsDrawer.razor:156-160`)**
   - **Details:** When `_authLoaded && !_isAuthenticated`, the `<section aria-labelledby="rating-form-heading">` still renders `<h3 id="rating-form-heading">Your rating</h3>` with no content below it (the sign-in prompt is rendered in a separate `<div>` above).
   - **Fix:** Render the `"Your rating"` `<section>` only when `_authLoaded && _isAuthenticated` (or move the sign-in prompt inside that section).

3. **`[Confirmed]` `LoadRatingsAsync` lacks stale-response guard if `Place` changes mid-flight (`IskolarsSaanTayo.Web/Components/Shared/PlaceDetailsDrawer.razor:449-466`)**
   - **Details:** If `Place.PlaceId` changes while an earlier `GetRatingsForPlaceAsync` request is still in flight (for example, via query-parameter navigation), the earlier response can overwrite `_ratings` or `_ratingsError` for the newly selected place.
   - **Fix:** Guard the post-`await` state assignment with `if (!string.Equals(_loadedPlaceId, placeId, StringComparison.Ordinal)) { return; }` (or cancel a per-load `CancellationTokenSource` when `_loadedPlaceId` changes).

4. **`[Confirmed]` Missing `@key` on `<PlaceCard>` and reference-based photo failure reset (`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor:260-265`, `IskolarsSaanTayo.Web/Components/Shared/PlaceCard.razor:141-147`, `IskolarsSaanTayo.Web/Components/Shared/PlaceDetailsDrawer.razor:373-379`)**
   - **Details:** `<PlaceCard>` inside `@foreach` omits `@key="place.PlaceId"`, and both `PlaceCard` and `PlaceDetailsDrawer` reset `_photoFailed = false` when `!ReferenceEquals(Place, _photoPlace)`. When `HandleRatingSummaryChanged` creates a new `PlaceSummary` record (`place with { ... }`), a place whose photo previously failed will briefly re-attempt loading the broken URL.
   - **Fix:** Add `@key="place.PlaceId"` to `<PlaceCard>` and reset `_photoFailed` only when `Place.PhotoUrl` changes (`!string.Equals(Place.PhotoUrl, _photoUrl, StringComparison.Ordinal)`).

#### Informational
1. **`[Confirmed]` Out-of-scope `.gitignore` edit in working tree (`.gitignore:22`)**
   - **Details:** `.gitignore` adds `appsettings.Development.json`, which is outside `FEAT-008`'s Allowed File Scope. Keep this change separate from the `FEAT-008` feature commit unless intentionally staged separately.

### Approved Scope Expansions
None.

### OpenCode Remediation Checklist
- [ ] **`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor`:** Call `ApplyFilters()` when toggling `Wi-Fi`, `Charging`, `Cash`, `Online`, or `Saved` filters (`lines 51-57`).
- [ ] **`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor`:** Guard `ApplyDeepLink()` with `_loadSucceeded` so load failures do not emit a misleading `"That place could not be found."` toast (`lines 449-451` and `OnParametersSet`).
- [ ] **`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor`:** Add `@key="place.PlaceId"` on `<PlaceCard />` (`line 260`).
- [ ] **`IskolarsSaanTayo.Web/Components/Shared/PlaceDetailsDrawer.razor`:** Avoid rendering an empty `"Your rating"` heading for unauthenticated users (`lines 156-160`).
- [ ] **`IskolarsSaanTayo.Web/Components/Shared/PlaceDetailsDrawer.razor`:** Guard `LoadRatingsAsync` post-`await` assignment against stale `placeId` responses (`lines 449-466`).
- [ ] **`IskolarsSaanTayo.Web/Components/Shared/PlaceCard.razor` & `PlaceDetailsDrawer.razor`:** Track `_photoUrl` (string equality) instead of `ReferenceEquals(Place, _photoPlace)` when resetting `_photoFailed` so rating updates do not re-trigger broken photo loads.
- [ ] Re-run `dotnet build IskolarsSaanTayo.slnx`, `dotnet build IskolarsSaanTayo.slnx -c Release`, `dotnet test IskolarsSaanTayo.slnx`, and `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` (removing `dist/` afterward).

## Round 2 (2026-12-22)

**Verdict:** `CHANGES REQUESTED`

### Prior Findings Reconciliation
- **Major #1** (`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor:51-57` — feature/saved filter toggles not calling `ApplyFilters()`): **RESOLVED** (`ToggleWifi`, `ToggleCharging`, `ToggleCash`, `ToggleOnlinePayment`, and `ToggleSavedOnly` now invoke `ApplyFilters()`).
- **Minor #1** (`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor:449-451` — deep-link toast firing on load failure): **RESOLVED** (guarded by `_loadSucceeded` in both `LoadDataAsync()` and `OnParametersSet()`).
- **Minor #2** (`IskolarsSaanTayo.Web/Components/Shared/PlaceDetailsDrawer.razor:156-160` — orphan `"Your rating"` heading for anonymous users): **RESOLVED** (section wrapped in `@if (_authLoaded && _isAuthenticated)`).
- **Minor #3** (`IskolarsSaanTayo.Web/Components/Shared/PlaceDetailsDrawer.razor:449-466` — stale-response guard in `LoadRatingsAsync`): **RESOLVED** (`_loadedPlaceId` checked post-`await` and in `finally`).
- **Minor #4** (`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor:260`, `PlaceCard.razor:143`, `PlaceDetailsDrawer.razor:375` — missing `@key` and reference-based photo reset): **RESOLVED** (`@key="place.PlaceId"` added; `_photoUrl` string equality used).
- **Informational #1** (`.gitignore:22` — out-of-scope edit): **STILL PRESENT** (keep separate from the `FEAT-008` feature commit).

### Verification Gates
- `dotnet restore IskolarsSaanTayo.slnx` — **PASS** (exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — **PASS** (`273` passed, `0` failed, `0` skipped)
- `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` — **PASS** (`0 Warning(s)`, `0 Error(s)`; temporary `dist/` removed)
- **Targeted UI & Functional Verification Gate (Playwright, Desktop `1440x900` on `http://127.0.0.1:5288/browse`):** **FAIL** — Unhandled Blazor WebAssembly render crash (`InvalidCharacterError: Failed to execute 'createElement' on 'Document': The tag name provided ('') is not a valid name`) aborts rendering of `/browse` immediately inside `#sort-select-desktop`.

### New Findings

#### Critical
1. **`[Confirmed]` `[In-Scope]` Invalid JSX-style `@<>...</>` `RenderFragment` crashes `/browse` at runtime (`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor:60-65`)**
   - **Details:** `RenderFragment sortOptions = @<> <option ...> ... </>;` is not valid Razor fragment syntax — Razor compiles `<>` as an HTML element with an empty tag name `""`. At runtime in Blazor WebAssembly, rendering `@sortOptions` inside `<select id="sort-select-desktop">` calls `document.createElement('')`, throwing `InvalidCharacterError: The tag name provided ('') is not a valid name` and crashing the entire `/browse` page into `#blazor-error-ui` (no place cards or filter bar render).
   - **Fix:** Remove `RenderFragment sortOptions = @<>...</>;` and render the `<option>` elements directly via `@foreach` over a static `(PlaceSortOption Value, string Label)[] SortOptions` array inside both `#sort-select-desktop` and `#sort-select-mobile`.

### Approved Scope Expansions
None.

### OpenCode Remediation Checklist
- [ ] **`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor` (`lines 60-65`, `84`, `154`):** Replace `RenderFragment sortOptions = @<>...</>;` with a `static readonly (PlaceSortOption Value, string Label)[] SortOptions` array rendered via `@foreach` inside both `<select id="sort-select-desktop">` and `<select id="sort-select-mobile">`.
- [ ] Re-run `dotnet build IskolarsSaanTayo.slnx`, `dotnet build IskolarsSaanTayo.slnx -c Release`, `dotnet test IskolarsSaanTayo.slnx`, and `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` (removing `dist/` afterward).

## Round 3 (2026-12-22)

**Verdict:** `PASS`

### Prior Findings Reconciliation
- **Round 2 Critical #1** (`IskolarsSaanTayo.Web/Pages/Dashboard/BrowsePage.razor:60-65` — invalid `@<>...</>` `RenderFragment` crashing `/browse` at runtime): **RESOLVED** (replaced with `static readonly (PlaceSortOption Value, string Label)[] SortOptions` rendered via `@foreach` in both `#sort-select-desktop` and `#sort-select-mobile`).
- **Round 1 Major #1** (`BrowsePage.razor` feature/saved filter toggles): **RESOLVED**.
- **Round 1 Minor #1–#4**: **RESOLVED**.
- **Round 1 Informational #1** (`.gitignore:22` out-of-scope edit): **STILL PRESENT** (keep separate from the `FEAT-008` commits).

### Verification Gates
- `dotnet restore IskolarsSaanTayo.slnx` — **PASS** (exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — **PASS** (`273` passed, `0` failed, `0` skipped)
- `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` — **PASS** (`0 Warning(s)`, `0 Error(s)`; temporary `dist/` removed)
- **Commit Scope Check:** `82e9422` (`feat(web): implement browse, place details, ratings CRUD, and bookmarks (FEAT-008)`) touches the exact 15 files listed in Section 2 Allowed File Scope.
- **Targeted UI & Functional Verification Gate (Playwright on `http://127.0.0.1:5288`):** **PASS**
  - **Desktop (`1440x900`):** Loaded 6 places on `/browse` with `0` console errors and `scrollWidth (1425) <= innerWidth (1440)` (no horizontal overflow). `Wi-Fi` toggle immediately filtered to `4 of 6 places`; `Clear` reset to `6 places`. Unauthenticated bookmark click showed `"Sign in to bookmark places."` toast without opening the drawer. `PlaceDetailsDrawer` opened with photo fallback, semantic pills, distance (`340 m from PUP Main Campus`), Google Maps link, anonymous sign-in prompt, no orphan `"Your rating"` heading (`#rating-form-heading` absent), and `"No ratings yet — be the first!"`; `Escape` closed the drawer. `/browse?placeId=nonexistent-test-id` displayed `"That place could not be found."`. Clicking `View Full Details` from `/` (`MapPlacePreviewDrawer`) navigated to `/browse?placeId=c4e8b1a7-2d5f-4a63-b0c9-8d7e6f5a4b32` and auto-opened `PlaceDetailsDrawer`, and `Escape` reset the URL to `/browse`.
  - **Mobile (`390x844`):** Rendered 1-column feed (`singleColumn: true`), horizontal category chips, `scrollWidth (375) <= innerWidth (390)` (no horizontal overflow), `"Filters (0)"` expanded `#browse-mobile-filters`, and `PlaceDetailsDrawer` opened as a full-height sheet and closed cleanly via `"Close place details"` with `0` console errors.
  - *(Note: Authenticated rating create/edit/delete and bookmark persistence remain verified by the unit test suite in `SupabaseRatingServiceTests` and `SupabaseSavedPlaceServiceTests`.)*

### New Findings
None.

### Approved Scope Expansions
None.
