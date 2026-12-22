# Spec: [FEAT-002] Extract Shared Core Domain Library (`IskolarsSaanTayo.Core`)
- **Status:** Ready for OpenCode
- **Branch:** `feat/extract-core-domain-library`

## 1. Objective
Extract the platform-agnostic domain models and input validators from the WPF project into a new `net10.0` shared class library (`IskolarsSaanTayo.Core`) wired into `IskolarsSaanTayo.slnx`, `IskolarsSaanTayo.csproj`, and `IskolarsSaanTayo.Tests`. Extend `Place` with backward-compatible geospatial fields (`Latitude`, `Longitude`, `Address`), add canonical place/campus constants and a 1 km PUP Haversine `CoordinateValidator`, and add unit tests proving coordinate validation and legacy JSON backward compatibility while keeping the existing WPF app and test suite green.

## 2. Allowed File Scope
- `IskolarsSaanTayo.Core/IskolarsSaanTayo.Core.csproj` (create)
- `IskolarsSaanTayo.Core/Models/Admin.cs` (create — moved from `Models/Admin.cs`)
- `IskolarsSaanTayo.Core/Models/AdminData.cs` (create — moved from `Models/AdminData.cs`)
- `IskolarsSaanTayo.Core/Models/Place.cs` (create — moved from `Models/Place.cs` and extended)
- `IskolarsSaanTayo.Core/Models/PlaceRating.cs` (create — moved from `Models/PlaceRating.cs`)
- `IskolarsSaanTayo.Core/Models/User.cs` (create — moved from `Models/User.cs`)
- `IskolarsSaanTayo.Core/Models/UserData.cs` (create — moved from `Models/UserData.cs`)
- `IskolarsSaanTayo.Core/Models/UserDataModels/UserProfile.cs` (create — moved from `Models/UserDataModels/UserProfile.cs`)
- `IskolarsSaanTayo.Core/Validation/EmailValidator.cs` (create — moved from `Validation/EmailValidator.cs`)
- `IskolarsSaanTayo.Core/Validation/PasswordValidator.cs` (create — moved from `Validation/PasswordValidator.cs`)
- `IskolarsSaanTayo.Core/Validation/UsernameValidator.cs` (create — moved from `Validation/UsernameValidator.cs`)
- `IskolarsSaanTayo.Core/Validation/CoordinateValidator.cs` (create)
- `IskolarsSaanTayo.Core/Constants/PlaceConstants.cs` (create)
- `Models/Admin.cs` (delete)
- `Models/AdminData.cs` (delete)
- `Models/Place.cs` (delete)
- `Models/PlaceRating.cs` (delete)
- `Models/User.cs` (delete)
- `Models/UserData.cs` (delete)
- `Models/UserDataModels/UserProfile.cs` (delete)
- `Validation/EmailValidator.cs` (delete)
- `Validation/PasswordValidator.cs` (delete)
- `Validation/UsernameValidator.cs` (delete)
- `IskolarsSaanTayo.slnx` (modify)
- `IskolarsSaanTayo.csproj` (modify)
- `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj` (modify)
- `IskolarsSaanTayo.Tests/Validation/CoordinateValidatorTests.cs` (create)
- `IskolarsSaanTayo.Tests/Models/PlaceSerializationTests.cs` (create)
- `AGENTS.md` (modify)

## 3. Technical Requirements & Edge Cases
- **Core Class Library & Solution Wiring:**
  - [ ] Create `IskolarsSaanTayo.Core/IskolarsSaanTayo.Core.csproj` using `<Project Sdk="Microsoft.NET.Sdk">` with `<TargetFramework>net10.0</TargetFramework>`, `<RootNamespace>IskolarsSaanTayo</RootNamespace>`, `<Nullable>enable</Nullable>`, and `<ImplicitUsings>enable</ImplicitUsings>`. Do NOT include `-windows`, `<UseWPF>`, or any WPF/WebView2 dependencies.
  - [ ] Add `IskolarsSaanTayo.Core/IskolarsSaanTayo.Core.csproj` to `IskolarsSaanTayo.slnx` (e.g., via `dotnet sln IskolarsSaanTayo.slnx add IskolarsSaanTayo.Core/IskolarsSaanTayo.Core.csproj`).
  - [ ] In `IskolarsSaanTayo.csproj`:
    - Update `<DefaultItemExcludes>` to exclude `IskolarsSaanTayo.Core\**` alongside `IskolarsSaanTayo.Tests\**`: `<DefaultItemExcludes>$(DefaultItemExcludes);IskolarsSaanTayo.Tests\**;IskolarsSaanTayo.Core\**</DefaultItemExcludes>` (prevents the root SDK project from double-compiling files under `IskolarsSaanTayo.Core/`).
    - Add `<ProjectReference Include="IskolarsSaanTayo.Core\IskolarsSaanTayo.Core.csproj" />`.
  - [ ] In `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj`:
    - Add `<ProjectReference Include="..\IskolarsSaanTayo.Core\IskolarsSaanTayo.Core.csproj" />` alongside the existing `..\IskolarsSaanTayo.csproj` reference.
- **Namespace-Preserving Move of `Models/` and `Validation/`:**
  - [ ] Move all 7 files from `Models/` (`Admin.cs`, `AdminData.cs`, `Place.cs`, `PlaceRating.cs`, `User.cs`, `UserData.cs`, `UserDataModels/UserProfile.cs`) into `IskolarsSaanTayo.Core/Models/` and remove the original root `Models/` files (and empty folders).
  - [ ] Move all 3 files from `Validation/` (`EmailValidator.cs`, `PasswordValidator.cs`, `UsernameValidator.cs`) into `IskolarsSaanTayo.Core/Validation/` and remove the original root `Validation/` files (and empty folder).
  - [ ] Preserve all existing namespaces (`IskolarsSaanTayo.Models`, `IskolarsSaanTayo.Models.UserDataModels`, `IskolarsSaanTayo.Validation`) and public APIs so existing WPF views, services, storage classes, and tests require zero namespace edits.
- **Backward-Compatible Geospatial Fields on `Place` (`IskolarsSaanTayo.Core/Models/Place.cs`):**
  - [ ] Add the following properties to `Place`:
    - `public double? Latitude { get; set; }`
    - `public double? Longitude { get; set; }`
    - `public string Address { get; set; } = string.Empty;`
  - [ ] Preserve all three existing constructors (`Place()`, 10-arg constructor, 11-arg constructor) and existing methods (`UpdateBasicInfo`, `UpdateTags`) with identical signatures and behavior.
  - [ ] Add `public void UpdateLocation(double? latitude, double? longitude, string? address)` that sets `Latitude = latitude`, `Longitude = longitude`, and `Address = address ?? string.Empty`.
  - [ ] Existing JSON records in `data/places/places.json` (which omit `latitude`, `longitude`, and `address`) MUST continue to deserialize cleanly via `JsonPlaceStorageService` / `JsonOptions.Default` with `Latitude == null`, `Longitude == null`, and `Address == string.Empty`.
- **Canonical Constants (`IskolarsSaanTayo.Core/Constants/PlaceConstants.cs`):**
  - [ ] Create `public static class PlaceConstants` in namespace `IskolarsSaanTayo.Constants` with verified values from `Assets/html/pup_map.html` and `Views/Dashboard/AdminPlaceFormView.xaml.cs`:
    - `public const double PupMainCampusLatitude = 14.5975;`
    - `public const double PupMainCampusLongitude = 121.0107;`
    - `public const int PupDefaultMapZoom = 16;`
    - `public const double MaxCampusRadiusMeters = 1000.0;`
    - `public static readonly IReadOnlyList<string> Categories = ["Chill & Fun", "Study Nook", "Food Trip"];`
    - `public static readonly IReadOnlyList<string> Budgets = ["Petsa de Peligro (₱1–100)", "Sakto Lang (₱100–150)", "Treat Yourself (₱150+)"];`
    - `public static readonly IReadOnlyList<string> VenueTypes = ["Air-Conditioned", "Open Air"];`
- **Coordinate Validation & 1 km PUP Haversine Distance (`IskolarsSaanTayo.Core/Validation/CoordinateValidator.cs`):**
  - [ ] Create `public static class CoordinateValidator` in namespace `IskolarsSaanTayo.Validation`:
    - `public static bool IsValidCoordinate(double latitude, double longitude)`: returns `false` if either value is `NaN` or infinite (`double.IsNaN` / `double.IsInfinity`), or if `latitude < -90.0 || latitude > 90.0 || longitude < -180.0 || longitude > 180.0`; otherwise `true`.
    - `public static double CalculateDistanceMeters(double lat1, double lng1, double lat2, double lng2)`: validates both coordinate pairs via `IsValidCoordinate` (throwing `ArgumentOutOfRangeException` on invalid coordinates) and returns the Haversine great-circle distance in meters using Earth mean radius `6_371_000.0` meters. Clamp the intermediate `a` value to `[0.0, 1.0]` before `Math.Sqrt` to guard against floating-point drift on antipodal points.
    - `public static bool IsWithinPupRadius(double latitude, double longitude, double maxRadiusMeters = PlaceConstants.MaxCampusRadiusMeters)`: returns `false` if `!IsValidCoordinate(latitude, longitude)` or `double.IsNaN(maxRadiusMeters)` or `double.IsInfinity(maxRadiusMeters)` or `maxRadiusMeters < 0.0`; otherwise returns `CalculateDistanceMeters(PlaceConstants.PupMainCampusLatitude, PlaceConstants.PupMainCampusLongitude, latitude, longitude) <= maxRadiusMeters`.
- **Unit Tests:**
  - [ ] Create `IskolarsSaanTayo.Tests/Validation/CoordinateValidatorTests.cs` covering:
    - `IsValidCoordinate`: PUP center, valid boundary values (`-90, -180`, `90, 180`, `0, 0`), out-of-range latitude/longitude (`-90.1`, `90.1`, `-180.1`, `180.1`), `double.NaN`, `double.PositiveInfinity`, `double.NegativeInfinity`.
    - `CalculateDistanceMeters`: identical coordinates return `0.0`, known distance check (e.g., `1.0` degree latitude delta at equator/PUP ≈ `111_195` m within reasonable tolerance, and a nearby point ~500 m from PUP), and `ArgumentOutOfRangeException` for invalid coordinates.
    - `IsWithinPupRadius`: PUP Main Campus center (`14.5975, 121.0107`) returns `true`, a point ~500 m away returns `true`, a point ~1.5 km away returns `false`, boundary just inside vs just outside `1000.0` m, and invalid coordinates / `NaN` / negative `maxRadiusMeters` return `false`.
  - [ ] Create `IskolarsSaanTayo.Tests/Models/PlaceSerializationTests.cs` covering:
    - Deserializing a legacy JSON object matching `data/places/places.json` (without `latitude`, `longitude`, `address`) via `JsonOptions.Default` succeeds with `Latitude == null`, `Longitude == null`, `Address == string.Empty`, and all legacy fields preserved.
    - Round-trip serialization/deserialization of a `Place` with `Latitude`, `Longitude`, and `Address` set preserves all fields via `JsonOptions.Default`.
    - `Place.UpdateLocation` updates coordinates and normalizes `null` address to `string.Empty`.
- **Docs Update (`AGENTS.md`):**
  - [ ] Update the **Directory Map** in `AGENTS.md` to document `IskolarsSaanTayo.Core/` (`Models/`, `Validation/`, `Constants/`) and remove the stale root `Models/` and `Validation/` bullets.

## 4. UI & UX Specification
N/A — Domain library extraction, validation, and unit test spec with no UI/UX changes.

## 5. Acceptance Criteria (Definition of Done)
- [ ] `dotnet restore IskolarsSaanTayo.slnx` succeeds with exit code `0`.
- [ ] `dotnet build IskolarsSaanTayo.Core/IskolarsSaanTayo.Core.csproj` succeeds with 0 errors and 0 warnings as a pure `net10.0` library (no Windows/WPF target).
- [ ] `dotnet build IskolarsSaanTayo.slnx` and `dotnet build IskolarsSaanTayo.slnx -c Release` pass with 0 errors and 0 warnings.
- [ ] `dotnet test IskolarsSaanTayo.slnx` passes with exit code `0` (all existing tests plus new `CoordinateValidatorTests` and `PlaceSerializationTests` pass, 0 skipped, 0 failed).
- [ ] Root `Models/` and `Validation/` directories no longer exist; all moved types live under `IskolarsSaanTayo.Core/` with original namespaces preserved.
- [ ] No files under `data/` are created or modified (`git status` shows `data/` untouched).
- [ ] Only files listed in Section 2 (Allowed File Scope) are created, modified, or deleted.

#### Assumptions & Open Questions
- Preserving the original namespaces (`IskolarsSaanTayo.Models`, `IskolarsSaanTayo.Models.UserDataModels`, `IskolarsSaanTayo.Validation`) via `<RootNamespace>IskolarsSaanTayo</RootNamespace>` avoids unnecessary churn across the WPF app and existing tests while keeping `IskolarsSaanTayo.Core` cleanly referenceable by `IskolarsSaanTayo.Web` in `FEAT-003`.
- `Json/` and `Exceptions/` remain in the WPF project for now because `JsonOptions` / `JavaLocalDateTimeConverter` and `StorageReadException` / `StorageWriteException` / `UserNotFoundException` are specific to the local JSON file storage layer; they can be evaluated later only if needed by the web project.
