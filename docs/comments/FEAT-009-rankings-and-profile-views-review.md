# Review Log: [FEAT-009] Rankings and Profile Views

## Round 1 (2026-12-22)

**Verdict:** `PASS`

### Verification Gates
- `dotnet restore IskolarsSaanTayo.slnx` — **PASS** (exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — **PASS** (`293` passed, `0` failed, `0` skipped; includes `+20` new tests in `SupabasePlaceServiceTests` and `SupabaseProfileServiceTests`)
- `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` — **PASS** (`0 Warning(s)`, `0 Error(s)`; temporary `dist/` removed)
- **Scope & Hygiene Check:** Commit `e3a8378` (`feat(web): implement rankings and profile views (FEAT-009)`) modifies/creates the exact 12 files listed in Section 2 Allowed File Scope. No `bin/`, `obj/`, `z-temp/`, or secret files staged.
- **Targeted UI & Functional Verification Gate (Playwright on `http://127.0.0.1:5289`):** **PASS**
  - **Desktop (`1440x900`):** `/rankings` rendered `"TOP RANKED PLACES"` hero banner, 4 category chips (`All`, `Chill & Fun`, `Study Nook`, `Food Trip`), empty state `"No rated places yet."` (live Supabase seed currently has 0 ratings), `0` console errors, `#blazor-error-ui` hidden, and `scrollWidth (1440) <= innerWidth (1440)`. Clicking `Food Trip` updated `aria-pressed="true"` and displayed `"No rated places in Food Trip yet."` with `"Show all categories"` and `"Browse Places"`. `/profile` rendered the guest prompt `"Sign in to view your profile"` cleanly with `0` console errors and `scrollWidth (1440) <= innerWidth (1440)`.
  - **Mobile (`390x844`):** Both `/rankings` and `/profile` rendered cleanly with `0` console errors and `scrollWidth (390) <= innerWidth (390)` (no horizontal overflow).
  - *(Note: Authenticated profile hero, `EditProfileModal`, `Saved Places` / `My Reviews` tabs, and podium ranking calculations are verified by the unit test suite in `SupabaseProfileServiceTests` and `PlaceRankingsHelper` tests.)*

### Findings

#### Critical
None.

#### Major
None.

#### Minor
1. **`[Confirmed]` `EditProfileModal` does not auto-focus the dialog container on open (`IskolarsSaanTayo.Web/Components/Shared/EditProfileModal.razor:5-7`)**
   - **Details:** Unlike `PlaceDetailsDrawer.razor:450-469`, `EditProfileModal` sets `tabindex="-1"` and `@onkeydown="OnKeyDown"` on the overlay wrapper without capturing `@ref` and calling `FocusAsync()` in `OnAfterRenderAsync(firstRender)`. If a user clicks `"Edit Profile"` and immediately presses `Escape` before focusing an input inside the modal, `Escape` does not close the modal (it works once focus enters the modal, and Close/Cancel/backdrop remain functional).
   - **Fix (optional follow-up):** Add `@ref="_dialogElement"` on the modal wrapper and call `await _dialogElement.FocusAsync()` in `OnAfterRenderAsync(bool firstRender)` (catching `JSException` and `InvalidOperationException`).

2. **`[Confirmed]` Missing `@key` on `<PlaceCard>` and silent failure fallback on `Saved Places` tab (`IskolarsSaanTayo.Web/Pages/Dashboard/ProfilePage.razor:148-156`, `IskolarsSaanTayo.Web/Pages/Dashboard/ProfilePage.razor:447-458`)**
   - **Details:** `<PlaceCard>` inside `@foreach (PlaceSummary place in SavedPlaces)` omits `@key="place.PlaceId"` (unlike `BrowsePage.razor:252`). Additionally, if `SavedPlaceService.GetSavedPlaceIdsAsync` or `PlaceService.GetPlacesAsync` fails in `LoadAllAsync()` while `GetCurrentProfileAsync` succeeds, the error is silently converted to an empty list and displays `"You haven't saved any places yet."` instead of a retry banner (unlike the `My Reviews` tab).
   - **Fix (optional follow-up):** Add `@key="place.PlaceId"` to `<PlaceCard />` and retain `SavedPlacesLoadResult` / `PlaceLoadResult` so the `Saved Places` tab shows an error banner with `Retry` when either load fails.

3. **`[Confirmed]` Optimistic average-rating recalculation on review delete is not clamped (`IskolarsSaanTayo.Web/Pages/Dashboard/ProfilePage.razor:522-531`)**
   - **Details:** `Math.Round(((place.AverageRating * place.ReviewCount) - review.Stars) / newCount, 2)` can theoretically drift slightly outside `[0.0, 5.0]` if `place.AverageRating` was already rounded.
   - **Fix (optional follow-up):** Wrap the computed average in `Math.Clamp(..., 0.0, 5.0)`.

#### Informational
1. **`[Confirmed]` Uncommitted working-tree files outside `e3a8378` (`.gitignore:22`, `docs/specs/FEAT-009-rankings-and-profile-views.md`)**
   - **Details:** `.gitignore` has an out-of-scope uncommitted edit (`+appsettings.Development.json`) that should be kept separate from the `FEAT-009` feature commit. `docs/specs/FEAT-009-rankings-and-profile-views.md` is currently untracked and can be committed alongside the review log on `feat/rankings-and-profile-views` during the post-`PASS` flow.

### Approved Scope Expansions
None.
