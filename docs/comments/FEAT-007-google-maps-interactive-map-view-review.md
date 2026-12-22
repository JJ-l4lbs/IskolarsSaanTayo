# Review Log: [FEAT-007] Google Maps Interactive Map View (Desktop & Mobile)

## Round 1 (2026-12-22)

- **Branch:** `feat/google-maps-interactive-map-view`
- **Spec:** `docs/specs/FEAT-007-google-maps-interactive-map-view.md`
- **Verdict:** **`PASS`**

### Verification Gates
- **File Scope Check:** `git diff --stat main...HEAD` — All 14 files in commit `668b552` (`IskolarsSaanTayo.Web/wwwroot/appsettings.json`, `IskolarsSaanTayo.Web/Program.cs`, `IskolarsSaanTayo.Web/_Imports.razor`, `IskolarsSaanTayo.Web/Services/Map/GoogleMapsOptions.cs`, `IskolarsSaanTayo.Web/Services/Places/PlaceModels.cs`, `IskolarsSaanTayo.Web/Services/Places/IPlaceService.cs`, `IskolarsSaanTayo.Web/Services/Places/SupabasePlaceService.cs`, `IskolarsSaanTayo.Web/wwwroot/js/googleMapsInterop.js`, `IskolarsSaanTayo.Web/Layout/MapLayout.razor`, `IskolarsSaanTayo.Web/Components/Shared/PillTag.razor`, `IskolarsSaanTayo.Web/Components/Map/GoogleMapCanvas.razor`, `IskolarsSaanTayo.Web/Components/Map/MapPlacePreviewDrawer.razor`, `IskolarsSaanTayo.Web/Pages/Dashboard/MapPage.razor`, and `IskolarsSaanTayo.Tests/Web/SupabasePlaceServiceTests.cs`) match Section 2 Allowed File Scope exactly. Working tree also contains untracked `docs/specs/FEAT-007-google-maps-interactive-map-view.md` and an out-of-scope `.gitignore` edit adding `appsettings.Development.json`. Zero `bin/`, `obj/`, `z-temp/`, `dist/`, or secret files staged/untracked.
- **Restore & Debug Build:** `dotnet restore IskolarsSaanTayo.slnx` and `dotnet build IskolarsSaanTayo.slnx --no-restore` — Exit code `0`, `0 Warning(s)`, `0 Error(s)` (Tailwind CSS v4.3.5 compiled cleanly).
- **Release Build:** `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` — Exit code `0`, `0 Warning(s)`, `0 Error(s)`.
- **Unit Tests:** `dotnet test IskolarsSaanTayo.slnx --no-build` — Exit code `0`; `Failed: 0, Passed: 202, Skipped: 0, Total: 202` (includes all new tests in `SupabasePlaceServiceTests.cs`).
- **Release Publish:** `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` — Exit code `0`, `0 Warning(s)`, `0 Error(s)`; temporary `dist/` directory removed afterward.
- **Targeted UI & Functional Verification (Playwright against `http://127.0.0.1:5178` with local `appsettings.Development.json` configured):**
  - **Desktop (`1440x900`):** Verified `/` and `/map` render full-bleed inside `MapLayout` (`1440x900`, `0` horizontal overflow), left rail (`Places list`) displays search input, 4 category chips (`All`, `Chill & Fun`, `Study Nook`, `Food Trip`), and 6 places from Supabase `public.place_rankings_view`; Google Map renders `PUP Main Campus` anchor badge + 6 `AdvancedMarkerElement` pins; filtering by `"Study Nook"` + `"Pureza"` updates both the rail count (`1 of 6 places`) and map markers simultaneously; clicking `"Pureza Study Hub"` pans/zooms the map (`14.5941, 121.0101`) and opens `MapPlacePreviewDrawer` (`Place details`) with rating summary, distance (`380 m from PUP Main Campus`), semantic `PillTag` chips, `"View Full Details"` (`/browse?placeId=...`), and `"Open in Google Maps"` link; pressing `Escape` closes the drawer.
  - **Mobile (`390x844`):** Verified full-bleed map (`390x844`, `0` horizontal overflow), floating search + category chips, bottom sheet (`Places near PUP`) positioned cleanly above `MobileBottomNav` (`sheetRect.bottom = 788`, `navRect.top = 787`), `Recenter on PUP` button (`bottom = 700`) clearing the collapsed sheet, and selecting a place card opens `MapPlacePreviewDrawer` in detail mode with `Expand to full height` / `Collapse to half height` controls.
  - **Browser Console:** `0` errors and `0` warnings across all tested interactions.
  - **Note on Unconfigured Fallback State:** Because local `appsettings.Development.json` supplies both `GoogleMaps:ApiKey` and `Supabase` keys, the unconfigured fallback banners/panels were verified via static code audit and `SupabasePlaceServiceTests` / `GoogleMapsOptionsTests` unit coverage.

### Findings

#### Critical
- None.

#### Major
- None.

#### Minor
1. **`IskolarsSaanTayo.Web/wwwroot/js/googleMapsInterop.js:225-247, 286-292`** (`Confirmed`): `setMarkers` attaches a DOM `"gmp-click"` listener on each `AdvancedMarkerElement` and pushes a cleanup closure to `instance.listeners`, but `removeMarker` only calls `google.maps.event.clearInstanceListeners(marker)` (which does not detach DOM `EventTarget` listeners) and never invokes or removes the per-marker cleanup closure. Repeated search/category filtering retains removed `AdvancedMarkerElement` instances and closures in `instance.listeners` until `disposeMap` runs. Fix: store the cleanup callback per `placeId` (e.g., alongside the marker in `instance.markers`) and invoke it inside `removeMarker`.

#### Informational
1. **`IskolarsSaanTayo.Web/Components/Map/GoogleMapCanvas.razor:102-135`** (`Confirmed`): `FocusPlaceAsync` and `RecenterCampusAsync` catch `JSDisconnectedException` but not `JSException`, unlike `SyncMarkersAsync` which catches both and logs `JSException`. Catching `JSException` and logging a warning would keep map pan/zoom errors non-fatal if the Maps instance ever throws at runtime.
2. **`IskolarsSaanTayo.Web/Services/Places/SupabasePlaceService.cs:1`** (`Confirmed`): Unused `using System.Net;` directive (no compiler warning because `ImplicitUsings` is enabled).

### Out-of-Scope Pre-Existing Bugs
- None encountered.

### Approved Scope Expansions
- None.
