# Review Log: [FEAT-010] Admin Panel CRUD, Image Upload, and 1 km Map Picker

## Round 1 (2026-12-22)

**Verdict:** `PASS`

### Verification Gates
- `dotnet restore IskolarsSaanTayo.slnx` — **PASS** (exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — **PASS** (`315` passed, `0` failed, `0` skipped; includes `+22` new test cases in `SupabaseAdminPlaceServiceTests`)
- `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` — **PASS** (exit code `0`; temporary `dist/` removed)
- **Scope & Hygiene Check:** Commit `587dc0f` (`feat(admin): implement admin panel CRUD, image upload, and 1 km map picker (FEAT-010)`) modifies/creates the exact 10 files listed in Section 2 Allowed File Scope. No `bin/`, `obj/`, `z-temp/`, or secret files staged.
- **Targeted UI & Functional Verification Gate (Playwright on `http://127.0.0.1:5290`):** **PASS**
  - **Desktop (`1440x900`):** `/admin` rendered the non-admin guard (`Admin Access Required`, `Sign in as Admin`, `Back to Map`), `0` console errors, `#blazor-error-ui` hidden, and `scrollWidth (1440) <= innerWidth (1440)`.
  - **Mobile (`390x844`):** `/admin` rendered cleanly with `0` console errors and `scrollWidth (390) <= innerWidth (390)` (no horizontal overflow).
  - *(Note: Authenticated admin CRUD, 5 MB / MIME image upload validation, token refresh, and 1 km Haversine radius enforcement are verified by the 22 unit tests in `SupabaseAdminPlaceServiceTests`. For a quick authenticated smoke test, sign in via `/auth/admin`, visit `/admin`, test search/category filters, add/edit a place with the 1 km map picker + photo upload, and confirm inline delete.)*

### Findings

#### Critical
None.

#### Major
None.

#### Minor
1. **`[Confirmed]` Leading-slash relative `PhotoUrl` paths fail `PlaceUpsertValidator.IsValidPhotoUrl` in Blazor WebAssembly (`IskolarsSaanTayo.Web/Services/Admin/AdminPlaceModels.cs:298-308`)**
   - **Details:** `IsValidPhotoUrl` calls `Uri.TryCreate(value, UriKind.Absolute, out Uri? absoluteUri)` before falling back to `UriKind.Relative`. On Windows (where `IskolarsSaanTayo.Tests` runs), `"/images/local-spot.webp"` is not treated as an absolute URI so it passes `UriKind.Relative`. On Unix-like runtimes including `browser-wasm`, .NET parses leading-`/` strings as implicit `file://` absolute URIs (`absoluteUri.IsFile == true`), which then fails the `http`/`https` scheme check—rejecting paths like `/images/...` advertised in `AdminPlaceForm.razor:106`. Protocol-relative URLs (`//example.com/...`) also pass `UriKind.Relative` on Windows.
   - **Fix (optional follow-up):** Accept single-leading-slash relative paths explicitly (`value.StartsWith('/') && !value.StartsWith("//", StringComparison.Ordinal)`) before calling `Uri.TryCreate(..., UriKind.Absolute, ...)`, and reject `//` protocol-relative URLs.

2. **`[Confirmed]` `LocationPickerMap.InitializePickerAsync` lacks a post-await disposal guard (`IskolarsSaanTayo.Web/Components/Map/LocationPickerMap.razor:214-249`)**
   - **Details:** If the user navigates away or clicks `"Back to List"` while `initLocationPicker` is still awaiting Google Maps script/library loading, `DisposeAsync()` runs before `pickerInstances` contains `_elementId`. When `initLocationPicker` subsequently resolves, `_mapReady` is set to `true`, `StateHasChanged()` is called on a disposed component, and the JS picker instance remains registered in `pickerInstances`.
   - **Fix (optional follow-up):** Check `if (_disposed)` immediately after `await _module.InvokeVoidAsync("initLocationPicker", ...)`, call `disposeLocationPicker`, and return without mutating state or calling `StateHasChanged()`.

3. **`[Confirmed]` Missing `@key` on place cards and `aria-pressed` on category filter chips (`IskolarsSaanTayo.Web/Pages/Admin/AdminPanelPage.razor:53-68`, `IskolarsSaanTayo.Web/Pages/Admin/AdminPanelPage.razor:123-127`)**
   - **Details:** `<article>` items inside `@foreach (PlaceSummary place in FilteredPlaces)` omit `@key="place.PlaceId"`, and category filter chip buttons omit `aria-pressed` (unlike the filter chips on Browse/Rankings pages).
   - **Fix (optional follow-up):** Add `@key="place.PlaceId"` to each `<article>` and `aria-pressed="@string.Equals(_selectedCategory, category, StringComparison.OrdinalIgnoreCase)"` to each category chip button.

#### Informational
1. **`[Confirmed]` Uncommitted working-tree files outside `587dc0f` (`.gitignore:22`, `docs/specs/FEAT-010-admin-panel-crud-image-upload-and-map-picker.md`)**
   - **Details:** `.gitignore` has an out-of-scope uncommitted edit (`+appsettings.Development.json`) that should be kept separate from the `FEAT-010` feature commit. `docs/specs/FEAT-010-admin-panel-crud-image-upload-and-map-picker.md` is currently untracked and can be committed alongside this review log on `feat/admin-panel-crud-image-upload-and-map-picker` during the post-`PASS` flow.

### Approved Scope Expansions
None.
