# Spec: [FEAT-007] Google Maps Interactive Map View (Desktop & Mobile)
- **Status:** Ready for OpenCode
- **Branch:** `feat/google-maps-interactive-map-view`
- **Depends on:** `docs/specs/FEAT-004-supabase-schema-rls-and-seed.md`, `docs/specs/FEAT-006-responsive-app-shell-desktop-and-mobile.md`

## 1. Objective
Replace the `MapPage.razor` placeholder (`/` and `/map`) in `IskolarsSaanTayo.Web` with the interactive Google Maps workspace backed by live place data from Supabase `public.place_rankings_view`: a trimming-safe `IPlaceService` (`SupabasePlaceService`), a Google Maps JS API ES module (`wwwroot/js/googleMapsInterop.js`) using `AdvancedMarkerElement`, a reusable `<GoogleMapCanvas />` component, a full-bleed `MapLayout.razor`, a responsive Desktop (`>= 1024px`) 3-zone workspace (left searchable/filterable place list rail + full-height Google Map + right slide-over place preview drawer), and a Mobile (`< 1024px`) full-bleed map with floating search/category chips and an expandable bottom sheet.

## 2. Allowed File Scope
- `IskolarsSaanTayo.Web/wwwroot/appsettings.json` (modify — add `"MapId": ""` under `"GoogleMaps"` alongside existing `"ApiKey": ""`)
- `IskolarsSaanTayo.Web/Program.cs` (modify — bind `GoogleMapsOptions` from `GoogleMaps` config section as singleton; register `IPlaceService` -> `SupabasePlaceService` as scoped)
- `IskolarsSaanTayo.Web/_Imports.razor` (modify — add `@using IskolarsSaanTayo.Models`, `@using IskolarsSaanTayo.Web.Components.Map`, `@using IskolarsSaanTayo.Web.Components.Shared`, `@using IskolarsSaanTayo.Web.Services.Map`, `@using IskolarsSaanTayo.Web.Services.Places`)
- `IskolarsSaanTayo.Web/Services/Map/GoogleMapsOptions.cs` (create — `ApiKey`, `MapId`, `IsConfigured`, `EffectiveMapId` defaulting to `"DEMO_MAP_ID"` when `MapId` is blank)
- `IskolarsSaanTayo.Web/Services/Places/PlaceModels.cs` (create — trimming-safe `PlaceSummary` record/model with `Place` properties + `AverageRating` (`double`), `ReviewCount` (`int`), `PlaceLoadResult` / `PlaceLoadFailureReason` for graceful unconfigured/network/HTTP error handling, and `PlaceFilterHelper` pure static helper for case-insensitive search + category filtering)
- `IskolarsSaanTayo.Web/Services/Places/IPlaceService.cs` (create — `bool IsConfigured { get; }`, `Task<PlaceLoadResult> GetPlacesAsync(CancellationToken cancellationToken = default)`)
- `IskolarsSaanTayo.Web/Services/Places/SupabasePlaceService.cs` (create — calls `GET {SupabaseUrl}/rest/v1/place_rankings_view?select=*&order=name.asc` with `apikey` header and `Authorization: Bearer <token-or-anon-key>` using explicit `System.Net.Http.Json` snake_case DTOs so IL trimming never breaks deserialization)
- `IskolarsSaanTayo.Web/wwwroot/js/googleMapsInterop.js` (create — ES module dynamically loading Google Maps JS API v3 `maps` and `marker` libraries via `loading=async`, managing per-element map instances with `initMap`, `setMarkers`, `focusPlace`, `fitCampusBounds`, and `disposeMap`, rendering PUP Main Campus origin pin + category-colored `AdvancedMarkerElement` pins with selected highlight state, and invoking `[JSInvokable] OnMarkerSelected(placeId)` on pin click)
- `IskolarsSaanTayo.Web/Layout/MapLayout.razor` (create — full-bleed `h-dvh flex flex-col overflow-hidden bg-canvas text-ink-primary` layout mounting `<DesktopTopNav />`, `<MobileTopHeader />`, `<main class="relative flex-1 overflow-hidden pb-[calc(3.5rem+env(safe-area-inset-bottom))] lg:pb-0">@Body</main>`, and `<MobileBottomNav />` so `MainLayout.razor` stays untouched for scrolling pages)
- `IskolarsSaanTayo.Web/Components/Shared/PillTag.razor` (create — reusable semantic pill tag component mapping budget, venue type, amenities, and payment methods to `.pill-base` + `.pill-price-low` / `.pill-price-mid` / `.pill-price-high` / `.pill-amenity` / `.pill-payment` / `.pill-env` from `Styles/app.css`)
- `IskolarsSaanTayo.Web/Components/Map/GoogleMapCanvas.razor` (create — `@implements IAsyncDisposable`, imports `./js/googleMapsInterop.js`, initializes map centered at `PlaceConstants.PupMainCampusLatitude` / `PlaceConstants.PupMainCampusLongitude` / `PlaceConstants.PupDefaultMapZoom`, syncs filtered `Places` and `SelectedPlaceId` markers, exposes `FocusPlaceAsync(double lat, double lng)` and `RecenterCampusAsync()`, handles `[JSInvokable] OnMarkerSelected(string placeId)`, and renders a clean accessible fallback panel when `GoogleMapsOptions.IsConfigured` is false or Google Maps fails to load)
- `IskolarsSaanTayo.Web/Components/Map/MapPlacePreviewDrawer.razor` (create — selected place preview panel reused inside Desktop right slide-over drawer `w-[440px]` and Mobile bottom sheet detail mode: photo with fallback placeholder, category badge, star rating summary `average_rating` + `review_count`, address + Haversine distance from PUP Main Campus via `CoordinateValidator.CalculateDistanceMeters`, description, semantic `PillTag` chips, `"Open in Google Maps"` external link `https://www.google.com/maps/search/?api=1&query={lat},{lng}`, `"View Full Details"` link to `/browse?placeId={id}`, and close button)
- `IskolarsSaanTayo.Web/Pages/Dashboard/MapPage.razor` (modify — `@layout MapLayout`, full Desktop 3-zone workspace + Mobile full-bleed map/floating filter chips/expandable bottom sheet, loads places via `IPlaceService`, supports search + category filtering using `PlaceConstants.Categories`, pin/card bi-directional selection, recenter button, loading/empty/error/unconfigured states)
- `IskolarsSaanTayo.Tests/Web/SupabasePlaceServiceTests.cs` (create — xUnit tests for `SupabasePlaceService`, `GoogleMapsOptions`, and `PlaceFilterHelper`)

## 3. Technical Requirements & Edge Cases

### Configuration & DI (`GoogleMapsOptions`, `Program.cs`, `_Imports.razor`)
- [ ] In `IskolarsSaanTayo.Web/wwwroot/appsettings.json`, update `"GoogleMaps"` to include `"MapId": ""` alongside `"ApiKey": ""`.
- [ ] Create `IskolarsSaanTayo.Web/Services/Map/GoogleMapsOptions.cs`:
  - `public string ApiKey { get; set; } = string.Empty;`
  - `public string MapId { get; set; } = string.Empty;`
  - `public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);`
  - `public string EffectiveMapId => string.IsNullOrWhiteSpace(MapId) ? "DEMO_MAP_ID" : MapId.Trim();`
- [ ] In `IskolarsSaanTayo.Web/Program.cs`:
  - Bind `GoogleMapsOptions` from `builder.Configuration.GetSection("GoogleMaps")` (or `GoogleMaps:ApiKey` / `GoogleMaps:MapId`) and register as singleton (`builder.Services.AddSingleton(googleMapsOptions);`).
  - Register `builder.Services.AddScoped<IPlaceService, SupabasePlaceService>();`.
- [ ] In `IskolarsSaanTayo.Web/_Imports.razor`, add `@using IskolarsSaanTayo.Models`, `@using IskolarsSaanTayo.Web.Components.Map`, `@using IskolarsSaanTayo.Web.Components.Shared`, `@using IskolarsSaanTayo.Web.Services.Map`, and `@using IskolarsSaanTayo.Web.Services.Places`.

### Supabase Places Service (`IPlaceService`, `SupabasePlaceService`, `PlaceModels`)
- [ ] `PlaceSummary` model in `PlaceModels.cs`:
  - Properties: `PlaceId` (`string`), `Name` (`string`), `Category` (`string`), `Description` (`string`), `PhotoUrl` (`string`), `Budget` (`string`), `VenueType` (`string`), `HasWifi` (`bool`), `HasCharging` (`bool`), `AcceptsCash` (`bool`), `AcceptsOnlinePayment` (`bool`), `Latitude` (`double?`), `Longitude` (`double?`), `Address` (`string`), `AverageRating` (`double`), `ReviewCount` (`int`).
  - Include a helper `HasValidCoordinates => Latitude.HasValue && Longitude.HasValue && CoordinateValidator.IsValidCoordinate(Latitude.Value, Longitude.Value);`.
- [ ] `PlaceLoadFailureReason` enum: `None`, `NotConfigured`, `NetworkError`, `Timeout`, `ServerError`.
- [ ] `PlaceLoadResult`:
  - `IsSuccess`, `FailureReason`, `ErrorMessage`, `IReadOnlyList<PlaceSummary> Places`.
  - Factory methods: `Success(IReadOnlyList<PlaceSummary> places)` and `Failure(PlaceLoadFailureReason reason, string errorMessage)`.
- [ ] `SupabasePlaceService`:
  - Checks `_supabaseOptions.IsConfigured`; if false, returns `PlaceLoadResult.Failure(PlaceLoadFailureReason.NotConfigured, ...)` immediately without issuing any HTTP request.
  - Queries `GET {Url.TrimEnd('/')}/rest/v1/place_rankings_view?select=*&order=name.asc` with `apikey: {AnonKey}` and `Authorization: Bearer {AnonKey}` (using `public.place_rankings_view` `anon` + `authenticated` `SELECT` grant from `20261222000002_rls_and_rpcs.sql`).
  - Deserializes via explicit `System.Net.Http.Json` snake_case DTOs (`[JsonPropertyName]` for `id`, `name`, `category`, `description`, `photo_url`, `budget`, `venue_type`, `has_wifi`, `has_charging`, `accepts_cash`, `accepts_online_payment`, `latitude`, `longitude`, `address`, `average_rating`, `review_count`) so Release IL trimming never breaks deserialization.
  - Catches `HttpRequestException` -> `NetworkError`, `TaskCanceledException` (when `!cancellationToken.IsCancellationRequested`) -> `Timeout`, and non-2xx HTTP status codes or `JsonException` -> `ServerError`. Never throws unhandled exceptions to the UI.
- [ ] `PlaceFilterHelper.Filter(IReadOnlyList<PlaceSummary> places, string? searchQuery, string? selectedCategory)`:
  - When `selectedCategory` is non-empty and not `"All"` (case-insensitive), filters to exact category match (`StringComparison.OrdinalIgnoreCase`) aligned with `PlaceConstants.Categories` (`"Chill & Fun"`, `"Study Nook"`, `"Food Trip"`).
  - When `searchQuery` is non-whitespace after trimming, filters by case-insensitive substring match against `Name`, `Address`, `Description`, `Category`, `Budget`, and `VenueType`.

### Google Maps JS Interop (`wwwroot/js/googleMapsInterop.js`) & `GoogleMapCanvas.razor`
- [ ] `wwwroot/js/googleMapsInterop.js` (ES module):
  - Singleton promise loader for `https://maps.googleapis.com/maps/api/js?key=${encodeURIComponent(apiKey)}&v=weekly&loading=async` so navigating away and back to `/` never double-loads the script.
  - Exports:
    - `initMap(elementId, apiKey, mapId, centerLat, centerLng, zoom, dotNetRef)`: awaits `google.maps.importLibrary("maps")` and `google.maps.importLibrary("marker")`, creates `google.maps.Map` with `mapId`, `center`, `zoom`, `mapTypeControl: false`, `streetViewControl: false`, `fullscreenControl: false`, and renders the PUP Main Campus anchor `AdvancedMarkerElement` at `(centerLat, centerLng)` with a `"PUP"` gold/maroon badge.
    - `setMarkers(elementId, places, selectedPlaceId)`: clears prior place markers for `elementId`, skips places without valid finite coordinates, and creates category-colored `AdvancedMarkerElement` pins:
      - `"Food Trip"` -> `#8B0000` (PUP Maroon)
      - `"Study Nook"` -> `#1E88E5` (Amenity Blue)
      - `"Chill & Fun"` -> `#2E7D32` (Success Green)
      - Selected pin scales up (`scale(1.2)`) with a `#FFD700` (PUP Gold) outer ring and higher `zIndex`.
      - Clicking a marker pans smoothly to the marker and calls `dotNetRef.invokeMethodAsync("OnMarkerSelected", place.placeId)`.
    - `focusPlace(elementId, lat, lng, zoom = 17)`: smoothly pans and zooms to `(lat, lng)`.
    - `recenterCampus(elementId, lat, lng, zoom)`: pans and resets zoom to PUP Main Campus.
    - `disposeMap(elementId)`: removes listeners, clears marker references, and deletes the instance entry for `elementId`.
- [ ] `GoogleMapCanvas.razor` (`@implements IAsyncDisposable`):
  - Parameters: `Places` (`IReadOnlyList<PlaceSummary>`), `SelectedPlaceId` (`string?`), `OnPlaceSelected` (`EventCallback<string>`).
  - Initializes the map in `OnAfterRenderAsync(bool firstRender)` when `GoogleMapsOptions.IsConfigured` is true; syncs markers in `OnParametersSetAsync()` / after init whenever `Places` or `SelectedPlaceId` changes.
  - Exposes `FocusPlaceAsync(double lat, double lng)` and `RecenterCampusAsync()` for parent `MapPage.razor`.
  - `[JSInvokable] public async Task OnMarkerSelected(string placeId)` invokes `OnPlaceSelected.InvokeAsync(placeId)`.
  - `DisposeAsync()` calls `disposeMap` (catching `JSDisconnectedException` and `ObjectDisposedException`), disposes `IJSObjectReference`, and disposes `DotNetObjectReference<GoogleMapCanvas>`.
  - **Graceful Fallback:** When `GoogleMapsOptions.IsConfigured` is false or JS map initialization throws/fails, `<GoogleMapCanvas />` renders a non-crashing, accessible fallback panel showing PUP Main Campus coordinates (`14.5975, 121.0107`) and clear guidance to configure `GoogleMaps:ApiKey`, while keeping the place rail, filters, and preview drawer 100% interactive.

### Map View Scope Boundary
- [ ] `FEAT-007` is read-only for places: it displays rating summaries (`average_rating`, `review_count`), semantic pills, distance from PUP Main Campus, external `"Open in Google Maps"` link, and `"View Full Details"` link to `/browse?placeId={id}`. Rating submission/editing and `saved_places` bookmarking are intentionally deferred to `FEAT-008`.

### Automated Unit Tests
- [ ] Create `IskolarsSaanTayo.Tests/Web/SupabasePlaceServiceTests.cs` covering:
  - Deserializing valid `place_rankings_view` JSON rows into `PlaceSummary` (verifying `id`, `photo_url`, `budget`, `venue_type`, boolean flags, `latitude`, `longitude`, `average_rating`, `review_count`).
  - Returning `PlaceLoadFailureReason.NotConfigured` when `SupabaseOptions` is empty without issuing HTTP calls.
  - Returning `NetworkError` on `HttpRequestException`, `Timeout` on `TaskCanceledException`, and `ServerError` on non-2xx HTTP status codes.
  - `GoogleMapsOptions.IsConfigured` and `EffectiveMapId` fallback to `"DEMO_MAP_ID"`.
  - `PlaceFilterHelper.Filter` for `"All"` vs specific category, case-insensitive search on `Name`/`Address`/`Description`, trimmed whitespace, and empty results.

## 4. UI & UX Specification
Approved via `ui-ux-designer` against `docs/DESIGN_SYSTEM.md`.

- **Host & Viewport Targets:** Full-bleed `MapLayout.razor` (`h-dvh`), verified at **Desktop (`1440x900`, `>= 1024px`)** and **Mobile (`390x844`, `< 1024px`)**.
- **Layout Wireframes:**
  ```text
  Desktop (>= 1024px):
  ┌──────────────────────────────────────────────────────────────────────────────────┐
  │ DesktopTopNav (h-16, bg-pup-maroon)                                              │
  ├─────────────────────────┬────────────────────────────────────────────────────────┤
  │ Left Rail (w-[360px])   │ Center Map (flex-1, relative)                          │
  │ [Search places...]      │                                  ┌───────────────────┐ │
  │ [All][Chill][Study][Food│      GoogleMapCanvas             │ Right Drawer      │ │
  │ "{N} places"            │      (PUP + Category Pins)       │ (w-[440px], when  │ │
  │ ┌─────────────────────┐ │                                  │ place selected)   │ │
  │ │ Place Card (active) │ │                                  │ [Photo / Rating]  │ │
  │ ├─────────────────────┤ │  [Recenter on PUP]               │ [Pills / Actions] │ │
  │ │ Place Card          │ │                                  └───────────────────┘ │
  └─────────────────────────┴────────────────────────────────────────────────────────┘

  Mobile (< 1024px):
  ┌──────────────────────────────────────────────┐
  │ MobileTopHeader (h-14, bg-pup-maroon)        │
  ├──────────────────────────────────────────────┤
  │ [ Search places...                         ] │  <- Floating top overlay
  │ [All] [Chill & Fun] [Study Nook] [Food Trip] │
  │                                              │
  │             Full-bleed Map                   │
  │                                  [Recenter]  │
  │ ┌──────────────────────────────────────────┐ │
  │ │ ──  Bottom Sheet (Collapsed/Half/Full)   │ │  <- Drag handle / snap toggle
  │ │ List of places OR MapPlacePreviewDrawer  │ │
  │ └──────────────────────────────────────────┘ │
  ├──────────────────────────────────────────────┤
  │ MobileBottomNav (fixed bottom)               │
  └──────────────────────────────────────────────┘
  ```
- **Tokens & Visual Styling (`Styles/app.css` & `docs/DESIGN_SYSTEM.md`):**
  - **Active Place Card (Desktop Rail & Mobile List):** `rounded-[var(--radius-card)] border border-pup-maroon bg-cream-card ring-1 ring-pup-maroon/30 p-3.5`. Inactive card: `border-black/10 bg-surface-card hover:border-cream-border hover:bg-cream-card/50`.
  - **Category Filter Chips:** Active chip `bg-pup-maroon text-white font-semibold`; inactive chip `bg-surface-card text-ink-primary border border-black/10 hover:bg-surface-muted`.
  - **Semantic Pills (`PillTag.razor`):** Uses `.pill-base` paired with `.pill-price-low`, `.pill-price-mid`, `.pill-price-high`, `.pill-amenity`, `.pill-payment`, and `.pill-env` from `Styles/app.css`.
  - **Preview Drawer (`MapPlacePreviewDrawer.razor`):** Cream-tinted header (`bg-cream-card border-b border-cream-border`), star rating (`text-rating-star`), distance from PUP Main Campus (`CoordinateValidator.CalculateDistanceMeters`), `"Open in Google Maps"` external button, and `"View Full Details"` primary CTA (`bg-pup-maroon text-white hover:bg-pup-maroon-bright`).
  - **Mobile Bottom Sheet Snap States:**
    - `Collapsed` (`h-20`): shows `"{N} places near PUP"` or selected place mini-summary + `"Show list"` / `"Details"` button.
    - `Half` (`h-[48%]`): shows scrollable filtered place list OR selected `<MapPlacePreviewDrawer />` with `"Back to list"` button.
    - `Expanded` (`h-[82%]`): full reading view for place list or selected place details.
    - Selecting a map marker on Mobile automatically opens the sheet to `Half` in detail mode; closing detail returns to list mode.
- **Interactive, Loading, Empty & Error States:**
  - **Loading:** Skeleton cards (`animate-pulse`) in the rail/sheet + centered loading pill on the map.
  - **Empty Filter Match:** `"No places match your filter"` state with a `"Clear filters"` button (`min-h-[44px]`).
  - **Supabase Unconfigured / Load Error:** `bg-warning-bg border-warning/30 text-warning` or `bg-danger-bg border-danger/30 text-danger` banner with `"Retry"` button (`min-h-[44px]`).
  - **Google Maps Unconfigured / Script Error:** Clean fallback canvas showing PUP Main Campus coordinates (`14.5975, 121.0107`) and configuration hint while keeping the rail and drawer interactive.
  - **Missing/Broken Photo URL:** Renders a clean maroon-tinted placeholder with the place's category label (no broken image icon).
- **Accessibility & Keyboard Flow:**
  - Semantic `<aside aria-label="Places list">`, `<aside aria-label="Place details" role="region">`, and `<section aria-label="Interactive PUP campus map">`.
  - Search input has `<label class="sr-only">` and clear button (`aria-label="Clear search"`).
  - Category chips use `aria-pressed="@isSelected"`.
  - All interactive controls have `min-h-[44px]`, `cursor-pointer`, and `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-pup-gold focus-visible:ring-offset-2`.
  - Pressing `Escape` closes the open Desktop right drawer or collapses the Mobile detail view (`@onkeydown` on the workspace container).
  - Decorative SVG icons have `aria-hidden="true"`.

## 5. Acceptance Criteria (Definition of Done)
- [ ] `dotnet restore IskolarsSaanTayo.slnx` succeeds with exit code `0`.
- [ ] `dotnet build IskolarsSaanTayo.slnx` and `dotnet build IskolarsSaanTayo.slnx -c Release` pass with 0 errors and 0 warnings (WPF + Core + Web + Tests).
- [ ] `dotnet test IskolarsSaanTayo.slnx` passes with exit code `0` (all existing tests plus new `SupabasePlaceServiceTests`, 0 failed, 0 skipped).
- [ ] `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` succeeds with 0 errors and 0 warnings; remove temporary `dist/` afterward.
- [ ] Verified in browser at Desktop (`1440x900`) and Mobile (`390x844`):
  - `/` and `/map` render full-bleed inside `MapLayout` without horizontal overflow or bottom-nav overlap.
  - Search and category chips filter both the place list and map markers simultaneously.
  - Selecting a place card or map marker opens `MapPlacePreviewDrawer` with semantic pills, distance from PUP, rating summary, and Google Maps link.
  - When `GoogleMaps:ApiKey` is blank, the fallback map panel renders cleanly with 0 unhandled console errors and the rail/drawer remain fully usable.
