# Spec: [FEAT-010] Admin Panel CRUD, Image Upload, and 1 km Map Picker
- **Status:** Ready for OpenCode
- **Branch:** `feat/admin-panel-crud-image-upload-and-map-picker`
- **Depends on:** `docs/specs/FEAT-004-supabase-schema-rls-and-seed.md`, `docs/specs/FEAT-005-supabase-auth-and-web-auth-screens.md`, `docs/specs/FEAT-006-responsive-app-shell-desktop-and-mobile.md`, `docs/specs/FEAT-007-google-maps-interactive-map-view.md`, `docs/specs/FEAT-008-browse-place-details-ratings-and-bookmarks.md`

## 1. Objective
Replace the `AdminPanelPage.razor` (`/admin`) placeholder in `IskolarsSaanTayo.Web` with a full responsive Admin Panel for managing PUP places (create, edit, delete) backed by Supabase PostgREST (`public.places`) and Supabase Storage (`place-images` public bucket, 5 MB max, JPEG/PNG/WebP), complete with an interactive Google Maps 1 km Location Picker (`LocationPickerMap.razor` + `googleMapsInterop.js` extensions) centered on PUP Main Campus (`14.5975, 121.0107`) that replaces the WPF `"Map Placeholder"`.

## 2. Allowed File Scope
- `IskolarsSaanTayo.Web/Program.cs` (modify — register `IAdminPlaceService` -> `SupabaseAdminPlaceService` as scoped)
- `IskolarsSaanTayo.Web/_Imports.razor` (modify — add `@using IskolarsSaanTayo.Web.Components.Admin` and `@using IskolarsSaanTayo.Web.Services.Admin`)
- `IskolarsSaanTayo.Web/wwwroot/js/googleMapsInterop.js` (modify — add `initLocationPicker`, `setPickerPosition`, and `disposeLocationPicker` exports using a separate `pickerInstances` Map while keeping all existing `GoogleMapCanvas` exports intact)
- `IskolarsSaanTayo.Web/Services/Admin/AdminPlaceModels.cs` (create — `PlaceUpsertRequest`, `AdminPlaceFailureReason`, `AdminPlaceMutationResult`, `AdminPlaceDeleteResult`, `PlaceImageUploadResult`, `PlaceUpsertValidator`)
- `IskolarsSaanTayo.Web/Services/Admin/IAdminPlaceService.cs` (create — `IsConfigured`, `CreatePlaceAsync`, `UpdatePlaceAsync`, `DeletePlaceAsync`, `UploadPlaceImageAsync`)
- `IskolarsSaanTayo.Web/Services/Admin/SupabaseAdminPlaceService.cs` (create — trimming-safe PostgREST + Storage REST client with `ISessionStorage` + `ISupabaseAuthService` token refresh, admin role guard, and explicit `[JsonPropertyName]` snake_case DTOs)
- `IskolarsSaanTayo.Web/Components/Map/LocationPickerMap.razor` (create — interactive Google Maps 1 km radius picker with draggable `AdvancedMarkerElement`, `google.maps.Circle` (`clickable: false`), live Haversine distance badge, `"Reset to PUP"` button, and graceful fallback when Google Maps is unconfigured or fails)
- `IskolarsSaanTayo.Web/Components/Admin/AdminPlaceForm.razor` (create — responsive Create/Edit place form with image upload via `<InputFile>`, live preview, category/budget/venue dropdowns from `PlaceConstants`, amenity/payment checkboxes, `<LocationPickerMap />`, manual lat/lng inputs, and inline validation)
- `IskolarsSaanTayo.Web/Pages/Admin/AdminPanelPage.razor` (modify — replace placeholder inside `<AuthorizeView Roles="admin">` with full Admin Panel header, search + category filter bar, place management list with Edit & inline Delete confirmation, and Add/Edit `<AdminPlaceForm />` view; keep `<NotAuthorized>` card intact)
- `IskolarsSaanTayo.Tests/Web/SupabaseAdminPlaceServiceTests.cs` (create — xUnit tests for `PlaceUpsertValidator` and `SupabaseAdminPlaceService` CRUD + image upload)

## 3. Technical Requirements & Edge Cases

### DI & Imports (`Program.cs`, `_Imports.razor`)
- [ ] In `IskolarsSaanTayo.Web/Program.cs`, register `IAdminPlaceService` -> `SupabaseAdminPlaceService` as scoped:
  - `builder.Services.AddScoped<IAdminPlaceService, SupabaseAdminPlaceService>();`
- [ ] In `IskolarsSaanTayo.Web/_Imports.razor`, add:
  - `@using IskolarsSaanTayo.Web.Components.Admin`
  - `@using IskolarsSaanTayo.Web.Services.Admin`

### Admin Place Models & Validation (`Services/Admin/AdminPlaceModels.cs`)
- [ ] `PlaceUpsertRequest` record:
  - `Name` (`string`), `Category` (`string`), `Description` (`string`), `PhotoUrl` (`string`), `Budget` (`string`), `VenueType` (`string`), `HasWifi` (`bool`), `HasCharging` (`bool`), `AcceptsCash` (`bool`), `AcceptsOnlinePayment` (`bool`), `Latitude` (`double?`), `Longitude` (`double?`), `Address` (`string`).
- [ ] `AdminPlaceFailureReason` enum:
  - `None = 0`, `NotConfigured`, `AuthRequired`, `Forbidden`, `ValidationFailed`, `NotFound`, `FileTooLarge`, `UnsupportedFileType`, `NetworkError`, `Timeout`, `ServerError`.
- [ ] Result wrappers with `Success(...)` and `Failure(...)` factory methods:
  - `AdminPlaceMutationResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`, `PlaceSummary? Place`.
  - `AdminPlaceDeleteResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`.
  - `PlaceImageUploadResult`: `IsSuccess`, `FailureReason`, `ErrorMessage`, `string PublicUrl`.
- [ ] `PlaceUpsertValidator.Validate(PlaceUpsertRequest request)` returning `(bool IsValid, string ErrorMessage, PlaceUpsertRequest Normalized)`:
  - Throws `ArgumentNullException` if `request` is `null`.
  - `Name`: trimmed non-empty, `<= 120` chars.
  - `Category`: must match an entry in `PlaceConstants.Categories` (`"Chill & Fun"`, `"Study Nook"`, `"Food Trip"`).
  - `Description`: trimmed, `<= 1000` chars.
  - `Budget`: must match an entry in `PlaceConstants.Budgets` (`"Petsa de Peligro (₱1–100)"`, `"Sakto Lang (₱100–150)"`, `"Treat Yourself (₱150+)"` — exact Unicode peso `₱` U+20B1 and en-dash `–` U+2013 matching `20261222000001_initial_schema.sql`).
  - `VenueType`: must match an entry in `PlaceConstants.VenueTypes` (`"Air-Conditioned"`, `"Open Air"`).
  - `Address`: trimmed, `<= 250` chars.
  - `PhotoUrl`: optional; if non-empty, trimmed `<= 500` chars, contains no whitespace, and is either a valid `http`/`https` absolute URI or a relative path.
  - `Latitude` and `Longitude`: both required (`HasValue`), `CoordinateValidator.IsValidCoordinate(lat, lng)`, AND `CoordinateValidator.IsWithinPupRadius(lat, lng, PlaceConstants.MaxCampusRadiusMeters)` (`1000.0` m from PUP Main Campus `14.5975, 121.0107`).

### Admin Place Service (`Services/Admin/IAdminPlaceService.cs`, `SupabaseAdminPlaceService.cs`)
- [ ] `IAdminPlaceService`:
  - `bool IsConfigured { get; }`
  - `Task<AdminPlaceMutationResult> CreatePlaceAsync(PlaceUpsertRequest request, CancellationToken cancellationToken = default);`
  - `Task<AdminPlaceMutationResult> UpdatePlaceAsync(string placeId, PlaceUpsertRequest request, CancellationToken cancellationToken = default);`
  - `Task<AdminPlaceDeleteResult> DeletePlaceAsync(string placeId, CancellationToken cancellationToken = default);`
  - `Task<PlaceImageUploadResult> UploadPlaceImageAsync(byte[] content, string fileName, string contentType, CancellationToken cancellationToken = default);`
- [ ] `SupabaseAdminPlaceService`:
  - Constants: `MaxImageSizeBytes = 5_242_880` (5 MB, matching `20261222000003_storage_place_images.sql`), `AllowedImageMimeTypes = ["image/jpeg", "image/png", "image/webp"]`.
  - `GetValidAdminSessionAsync`:
    - Checks `IsConfigured` first (returning `NotConfigured` without issuing any HTTP request).
    - Reads `AuthSession` from `ISessionStorage.GetSessionAsync(cancellationToken)`; if `session` has a non-empty `AccessToken` and `session.ExpiresAtUtc <= DateTimeOffset.UtcNow.AddSeconds(60)` with a non-empty `RefreshToken`, refreshes via `ISupabaseAuthService.RefreshSessionAsync(session.RefreshToken, cancellationToken)`.
    - Requires non-empty `AccessToken` and `UserId` (otherwise `AuthRequired` without issuing any HTTP request).
    - Requires `string.Equals(session.Role, "admin", StringComparison.OrdinalIgnoreCase)` (otherwise `Forbidden` without issuing any HTTP request).
  - `CreatePlaceAsync`:
    - Validates `request` with `PlaceUpsertValidator.Validate` (returns `ValidationFailed` without HTTP call if invalid), then checks `GetValidAdminSessionAsync`.
    - `POST {Url}/rest/v1/places` with `apikey`, `Authorization: Bearer {accessToken}`, `Prefer: return=representation`, and JSON payload containing snake_case place fields + `created_by = session.UserId`.
    - Maps first returned row to `PlaceSummary` (`AverageRating = 0`, `ReviewCount = 0`).
  - `UpdatePlaceAsync`:
    - Validates non-empty `placeId` and `request` via `PlaceUpsertValidator.Validate`, then checks `GetValidAdminSessionAsync`.
    - `PATCH {Url}/rest/v1/places?id=eq.{Uri.EscapeDataString(placeId.Trim())}` with `Prefer: return=representation` and snake_case place fields (omits `created_by`).
    - Empty returned array -> `NotFound`.
  - `DeletePlaceAsync`:
    - Validates non-empty `placeId`, then checks `GetValidAdminSessionAsync`.
    - `DELETE {Url}/rest/v1/places?id=eq.{Uri.EscapeDataString(placeId.Trim())}` with `Prefer: return=representation`.
    - Empty returned array -> `NotFound`.
  - `UploadPlaceImageAsync`:
    - Checks `IsConfigured`, then `GetValidAdminSessionAsync`.
    - Validates `content is { Length: > 0 }` (`ValidationFailed`), `content.Length <= MaxImageSizeBytes` (`FileTooLarge`), and normalized `contentType` in `AllowedImageMimeTypes` (`UnsupportedFileType`) before issuing any HTTP request.
    - Generates sanitized object key `places/{Guid.NewGuid():N}.{ext}` (`jpg` for `image/jpeg`, `png` for `image/png`, `webp` for `image/webp`).
    - Sends `POST {Url}/storage/v1/object/place-images/{objectKey}` with `apikey`, `Authorization: Bearer {accessToken}`, `x-upsert: true`, and `ByteArrayContent(content)` with `Content-Type` header.
    - On 2xx success, returns `{Url}/storage/v1/object/public/place-images/{objectKey}`.
  - Trimming-safe explicit `[JsonPropertyName]` snake_case DTOs (`PlaceMutationPayloadDto`, `PlaceRowDto`).
  - Maps `401` -> `AuthRequired`, `403` -> `Forbidden`, `400`/`422` -> `ValidationFailed`, `404` -> `NotFound`, `413` -> `FileTooLarge`, `HttpRequestException` -> `NetworkError`, `TaskCanceledException` (when `!cancellationToken.IsCancellationRequested`) -> `Timeout`, `JsonException` / `NotSupportedException` / other non-2xx -> `ServerError`. Never throws unhandled exceptions.

### Google Maps 1 km Location Picker (`googleMapsInterop.js` & `LocationPickerMap.razor`)
- [ ] In `IskolarsSaanTayo.Web/wwwroot/js/googleMapsInterop.js`:
  - Keep all existing `GoogleMapCanvas` exports (`initMap`, `setMarkers`, `focusPlace`, `fitCampusBounds`, `recenterCampus`, `disposeMap`, `focusElement`) intact.
  - Add a separate `const pickerInstances = new Map();` so picker maps never collide with `GoogleMapCanvas` instances.
  - `initLocationPicker(elementId, apiKey, mapId, campusLat, campusLng, initialLat, initialLng, radiusMeters, zoom, dotNetRef)`:
    - Loads Google Maps via existing `loadGoogleMaps(apiKey)` and imports `"maps"` and `"marker"`.
    - Creates `maps.Map` centered on `{ lat: initialLat, lng: initialLng }` (with `mapId`, `zoom`, `mapTypeControl: false`, `streetViewControl: false`, `fullscreenControl: false`).
    - Renders `google.maps.Circle` centered at `{ lat: campusLat, lng: campusLng }` with `radius: Number(radiusMeters)`, `strokeColor: "#8B0000"`, `strokeOpacity: 0.75`, `strokeWeight: 2`, `fillColor: "#8B0000"`, `fillOpacity: 0.08`, and `clickable: false` (so map clicks inside the circle still fire).
    - Renders the PUP campus anchor badge using `createCampusBadge()`.
    - Renders a draggable `marker.AdvancedMarkerElement` (`gmpDraggable: true`, `title: "Selected Place Location"`) at `{ lat: initialLat, lng: initialLng }`.
    - Listens to `map.addListener("click", ...)` (moves marker to `e.latLng` and invokes `dotNetRef.invokeMethodAsync("OnLocationPicked", lat, lng)`) and `pickerMarker.addListener("dragend", ...)` (invokes `dotNetRef.invokeMethodAsync("OnLocationPicked", lat, lng)`).
  - `setPickerPosition(elementId, lat, lng, panTo = true)`: moves the picker marker to `{ lat, lng }` and optionally pans the map.
  - `disposeLocationPicker(elementId)`: clears all listeners, detaches circle/anchor/marker (`map = null`), and removes from `pickerInstances`.
- [ ] In `IskolarsSaanTayo.Web/Components/Map/LocationPickerMap.razor`:
  - Parameters: `Latitude` (`double?`), `Longitude` (`double?`), `OnLocationChanged` (`EventCallback<(double Latitude, double Longitude)>`).
  - Defaults initial pin to PUP Main Campus (`PlaceConstants.PupMainCampusLatitude`, `PlaceConstants.PupMainCampusLongitude`) when `Latitude`/`Longitude` are null.
  - Displays live Haversine distance badge computed via `CoordinateValidator.CalculateDistanceMeters`:
    - Within `1000 m`: `Within 1 km of PUP ({distance:0} m)` (`bg-success-bg text-success`).
    - Outside `1000 m`: `Outside 1 km radius ({distance:0} m)` (`bg-danger-bg text-danger`).
  - Provides `"Reset to PUP"` button that sets coordinates to PUP Main Campus and calls `setPickerPosition`.
  - Shows loading pill while initializing and graceful fallback card (with `"Retry"` button on failure, or configuration note when `GoogleMapsOptions.IsConfigured` is `false`) so admins can still use the manual Lat/Lng inputs.
  - Implements `IAsyncDisposable` to call `disposeLocationPicker` safely (catching `JSDisconnectedException` / `ObjectDisposedException`).

### Admin Form & Page (`AdminPlaceForm.razor`, `AdminPanelPage.razor`)
- [ ] `AdminPlaceForm.razor`:
  - Supports both **Add Place** (`Place is null`) and **Edit Place** (`Place is not null`).
  - Fields: `Name` (required), `Category` (`PlaceConstants.Categories`), `Description`, `Budget` (`PlaceConstants.Budgets`), `VenueType` (`PlaceConstants.VenueTypes`), `HasWifi`, `HasCharging`, `AcceptsCash`, `AcceptsOnlinePayment`, `Address`, `Photo` upload (`<InputFile OnChange="HandleImageSelected" accept="image/jpeg,image/png,image/webp" />` enforcing 5 MB limit before reading stream + uploading via `IAdminPlaceService.UploadPlaceImageAsync`), optional `PhotoUrl` text input, live image preview with `"Remove Photo"` button, `<LocationPickerMap />`, and manual `Latitude`/`Longitude` numeric inputs synced bidirectionally with the map picker.
  - Runs `PlaceUpsertValidator.Validate` before submitting; displays inline validation/server errors in an accessible `role="alert"` banner; disables buttons with busy labels (`"Uploading photo..."`, `"Saving..."`) while requests are in flight.
  - On save success: invokes `OnSaved` (`EventCallback<PlaceSummary>`). On cancel: invokes `OnCancelled`.
- [ ] `AdminPanelPage.razor` (`@page "/admin"`):
  - Keeps `<AuthorizeView Roles="admin">` and existing `<NotAuthorized>` card intact.
  - Loads places via `IPlaceService.GetPlacesAsync()` on initialization (when authorized as admin) with loading, error (+ Retry), and empty states.
  - Header shows `"Admin Panel"`, place count summary, and `"+ Add New Place"` button (`bg-pup-gold-warm`).
  - Search input + category filter chips (`All`, `Chill & Fun`, `Study Nook`, `Food Trip`) filtering via `PlaceFilterHelper.Filter`.
  - Place rows/cards display thumbnail (or placeholder), name, category badge, budget/venue pills (`<PillTag />`), coordinates/address, `"Edit"` button, and `"Delete"` button with inline `"Confirm Delete"` / `"Cancel"` confirmation (no `window.confirm`).
  - Shows toast feedback via `IToastService` (`"Place added!"`, `"Place updated!"`, `"Place deleted."`, or error toast).

### Automated Unit Tests (`IskolarsSaanTayo.Tests/Web/SupabaseAdminPlaceServiceTests.cs`)
- [ ] Add xUnit tests covering:
  - `PlaceUpsertValidator`: valid payload normalization, empty/overlong name, invalid category/budget/venue type, invalid `PhotoUrl`, missing coordinates, out-of-bounds coordinates, coordinates outside 1 km PUP radius (`> 1000 m`), and boundary coordinates within 1 km (`<= 1000 m`).
  - `SupabaseAdminPlaceService`:
    - `CreatePlaceAsync`: `POST` URL, `Prefer: return=representation`, `created_by` populated from session, `PlaceSummary` mapping, non-admin `Forbidden`, anonymous `AuthRequired`, unconfigured `NotConfigured`, validation short-circuit without HTTP call, and expired-token refresh via `RefreshSessionAsync`.
    - `UpdatePlaceAsync`: `PATCH` URL + query, `created_by` omitted, empty array -> `NotFound`, `403` -> `Forbidden`.
    - `DeletePlaceAsync`: `DELETE` URL + query, empty array -> `NotFound`, `200` success.
    - `UploadPlaceImageAsync`: `POST` storage URL + `x-upsert: true` + `Content-Type` header + returned public URL, >5 MB -> `FileTooLarge`, unsupported MIME type -> `UnsupportedFileType`, empty bytes -> `ValidationFailed`, non-admin -> `Forbidden`.

## 4. UI & UX Specification
Approved via `ui-ux-designer` against `docs/DESIGN_SYSTEM.md` and `IskolarsSaanTayo.Web/Styles/app.css`.

- **Host & Viewport Targets:** Default `MainLayout.razor` (`max-w-7xl` container), verified at **Desktop (`1440x900`, `>= 1024px`)** and **Mobile (`390x844`, `< 1024px`)**.
- **Layout Wireframes:**
  ```text
  Admin Panel — List Mode (Desktop >= 1024px):
  ┌──────────────────────────────────────────────────────────────────────────────────┐
  │ DesktopTopNav (h-16, bg-pup-maroon)                                              │
  ├──────────────────────────────────────────────────────────────────────────────────┤
  │ ┌──────────────────────────────────────────────────────────────────────────────┐ │
  │ │ Admin Header (bg-pup-maroon, rounded-t-[var(--radius-card)], px-6 py-5)      │ │
  │ │ "Administration" / "Admin Panel" + "{N} places"       [ + Add New Place ]    │ │
  │ └──────────────────────────────────────────────────────────────────────────────┘ │
  │ ┌──────────────────────────────────────────────────────────────────────────────┐ │
  │ │ Search input ("Search places by name, address...")  [All][Chill][Study][Food]│ │
  │ ├──────────────────────────────────────────────────────────────────────────────┤ │
  │ │ Place Row Card (bg-surface-card, border, shadow-card)                        │ │
  │ │ [Thumb 80x80] Name + Category + <PillTag/>s + Address      [Edit] [Delete]   │ │
  │ │               (or inline [Confirm Delete] [Cancel] when Delete clicked)      │ │
  │ └──────────────────────────────────────────────────────────────────────────────┘ │
  └──────────────────────────────────────────────────────────────────────────────────┘

  Admin Panel — Add / Edit Place Form (Desktop >= 1024px: 12-col split; Mobile: stacked):
  ┌──────────────────────────────────────────────────────────────────────────────────┐
  │ Form Header: "Add New Place" / "Edit Place: {Name}"            [ Back to List ]  │
  ├───────────────────────────────────────────┬──────────────────────────────────────┤
  │ Left (lg:col-span-7):                     │ Right (lg:col-span-5):               │
  │ - Name + Category (2-col)                 │ - Location Picker Header +           │
  │ - Description (textarea)                  │   Distance Badge (Within/Outside 1km)│
  │ - Photo Upload (<InputFile>) + URL +      │ - <LocationPickerMap />              │
  │   Preview card (h-44) + Remove button     │   (min-h-[280px] lg:min-h-[360px])   │
  │ - Tags & Details (bg-cream-card well):    │ - [Reset to PUP] + Lat / Lng inputs  │
  │   Budget, VenueType, WiFi/Charging/       │ - Address input                      │
  │   Cash/Online checkboxes                  │                                      │
  ├───────────────────────────────────────────┴──────────────────────────────────────┤
  │ Sticky/Footer Action Bar: [ Cancel ]                        [ Add / Save Place ] │
  └──────────────────────────────────────────────────────────────────────────────────┘
  ```
- **Tokens & Shared Styles (`Styles/app.css`, `docs/DESIGN_SYSTEM.md`):**
  - Header & Primary Brand: `bg-pup-maroon` (`#8B0000`), `hover:bg-pup-maroon-bright` (`#B11212`).
  - Admin Primary CTA (`+ Add New Place`): `bg-pup-gold-warm` (`#F4B400`) with `text-ink-primary` (`#1F2937`) and `font-bold`.
  - Form Wells & Cards: `bg-surface-card` (`#FFFFFF`), `bg-cream-card` (`#FFF7ED`), `border-cream-border` (`#FFCCCC`), `rounded-[var(--radius-card)]`, `shadow-card`.
  - Semantic Pills: reuse `<PillTag />` (`pill-price-low`, `pill-price-mid`, `pill-price-high`, `pill-amenity`, `pill-payment`, `pill-env`).
  - Status Feedback: `bg-success-bg text-success` (`#E8F7EC` / `#2E7D32`) for valid 1 km radius; `bg-danger-bg text-danger` (`#FEF2F2` / `#B91C1C`) for validation errors, out-of-radius coordinates, and delete confirmation.
- **Interactive, Empty & Error States:**
  - Loading skeleton/spinner while places load; error card with `"Retry"` button if `GetPlacesAsync` fails; empty state with `"Add First Place"` CTA when no places exist or `"Clear filters"` when search/category yields 0 matches.
  - Image upload shows inline progress state (`"Uploading photo..."`), disables submit while uploading, and surfaces 5 MB / MIME errors cleanly in `role="alert"`.
  - Location picker shows `"Loading map..."` pill while initializing and a non-blocking fallback card when Google Maps is unconfigured or fails so manual coordinate entry remains usable.
- **Accessibility & Keyboard Flow:**
  - Every form control has an explicit `<label for="...">` and `min-h-[44px]` touch targets.
  - All interactive controls include `cursor-pointer` and `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-pup-gold focus-visible:ring-offset-2`.
  - Validation banners use `role="alert"` and distance status uses `aria-live="polite"`.

## 5. Acceptance Criteria (Definition of Done)
- [ ] Build passes with 0 errors and 0 warnings (`dotnet build IskolarsSaanTayo.slnx`)
- [ ] All unit tests pass (`dotnet test IskolarsSaanTayo.slnx`)
- [ ] Release WebAssembly publish succeeds (`dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist`)
- [ ] Verified in app UI at Desktop (`1440x900`) and Mobile (`390x844`): non-admin guard, place list search/filter, create/edit/delete flows, image upload + preview, and 1 km map picker (plus graceful fallback when Maps key is absent)
