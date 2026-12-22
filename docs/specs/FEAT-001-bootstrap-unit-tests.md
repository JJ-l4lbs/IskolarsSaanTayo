# Spec: [FEAT-001] Bootstrap xUnit Unit Test Project
- **Status:** Ready for OpenCode
- **Branch:** `feat/bootstrap-unit-tests`

## 1. Objective
Bootstrap a deterministic xUnit unit test project (`IskolarsSaanTayo.Tests`) wired into `IskolarsSaanTayo.slnx`, add a focused starter test suite covering pure C# layers (`Validation/`, `Json/`, and temp-directory-isolated `Storage/Impl/`), and update `AGENTS.md` and `docs/specs/TEMPLATE.md` to standardize on `dotnet build IskolarsSaanTayo.slnx` and `dotnet test IskolarsSaanTayo.slnx`.

## 2. Allowed File Scope
- `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj` (create)
- `IskolarsSaanTayo.slnx` (modify)
- `Storage/Impl/JsonUserStorageService.cs` (modify)
- `Storage/Impl/JsonPlaceRatingStorageService.cs` (modify)
- `IskolarsSaanTayo.Tests/Validation/EmailValidatorTests.cs` (create)
- `IskolarsSaanTayo.Tests/Validation/PasswordValidatorTests.cs` (create)
- `IskolarsSaanTayo.Tests/Validation/UsernameValidatorTests.cs` (create)
- `IskolarsSaanTayo.Tests/Json/JavaLocalDateTimeConverterTests.cs` (create)
- `IskolarsSaanTayo.Tests/Storage/JsonUserStorageServiceTests.cs` (create)
- `IskolarsSaanTayo.Tests/Storage/JsonPlaceRatingStorageServiceTests.cs` (create)
- `AGENTS.md` (modify)
- `docs/specs/TEMPLATE.md` (modify)

## 3. Technical Requirements & Edge Cases
- **Test Project & Solution Wiring:**
  - [ ] Create `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj` targeting `net10.0-windows` with `<UseWPF>true</UseWPF>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<IsPackable>false</IsPackable>`, and `<IsTestProject>true</IsTestProject>`.
  - [ ] Add package references for `Microsoft.NET.Test.Sdk`, `xunit`, and `xunit.runner.visualstudio` (with `PrivateAssets="all"` and `IncludeAssets="runtime; build; native; contentfiles; analyzers; buildtransitive"`), plus `<ProjectReference Include="..\IskolarsSaanTayo.csproj" />`.
  - [ ] Add `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj` to `IskolarsSaanTayo.slnx` via `dotnet sln IskolarsSaanTayo.slnx add IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj`.
- **Backward-Compatible Temp-Directory Injection for `Storage/Impl/`:**
  - [ ] In `Storage/Impl/JsonUserStorageService.cs`: replace the `private static readonly string DataDir` field with an instance field `private readonly string _dataDir`, keep the parameterless constructor `public JsonUserStorageService() : this(Path.Combine(AppContext.BaseDirectory, "data", "users")) { }`, add `public JsonUserStorageService(string dataDir)` (throwing `ArgumentException` if `string.IsNullOrWhiteSpace(dataDir)`), and update `ResolveFile` to an instance method using `_dataDir`. Preserve all existing public method signatures and behavior.
  - [ ] In `Storage/Impl/JsonPlaceRatingStorageService.cs`: replace the `private static readonly string BaseDir` field with an instance field `private readonly string _baseDir`, keep the parameterless constructor `public JsonPlaceRatingStorageService() : this(Path.Combine(AppContext.BaseDirectory, "data", "place-ratings")) { }`, add `public JsonPlaceRatingStorageService(string baseDir)` (throwing `ArgumentException` if `string.IsNullOrWhiteSpace(baseDir)`), and update `ResolveFile` to an instance method using `_baseDir`. Preserve all existing public method signatures and behavior.
- **Starter Unit Test Suite (mirroring source folders, aligned with `.agents/skills/add-dotnet-test/SKILL.md`):**
  - [ ] `IskolarsSaanTayo.Tests/Validation/EmailValidatorTests.cs`: Test `EmailValidator.IsValid` with valid emails (standard, trimmed whitespace, subdomains) and invalid inputs (`null`, empty, whitespace-only, embedded spaces, missing `@`, multiple `@`, leading `@`, missing `.` after `@`, `.` immediately after `@` e.g. `a@.com`, trailing `.`).
  - [ ] `IskolarsSaanTayo.Tests/Validation/PasswordValidatorTests.cs`: Test `PasswordValidator.IsValid` with valid passwords (exact 4-char boundary, longer passwords, padded strings whose trimmed length is `>= 4`) and invalid inputs (`null`, empty, whitespace-only, 3-char trimmed length).
  - [ ] `IskolarsSaanTayo.Tests/Validation/UsernameValidatorTests.cs`: Test `UsernameValidator.Normalize` (`null` -> `null`, trims and lowercases) and `UsernameValidator.IsValid` (valid 3-char and 8-char alphanumeric starting with a letter, mixed case/whitespace normalized; invalid: `null`, empty, `< 3` chars, `> 8` chars, starts with `"admin"` case-insensitively, starts with a digit, contains non-alphanumeric characters such as `_` or `-`).
  - [ ] `IskolarsSaanTayo.Tests/Json/JavaLocalDateTimeConverterTests.cs`: Test serialization and deserialization through `JsonOptions.Default` and `JsonOptions.Indented` (camelCase, case-insensitive deserialization, `JavaLocalDateTimeConverter` formatting `yyyy-MM-dd'T'HH:mm:ss.fffffff`, round-trip `DateTime`, whitespace/empty string reading as `default(DateTime)`, and `PlaceRating` round-trip).
  - [ ] `IskolarsSaanTayo.Tests/Storage/JsonUserStorageServiceTests.cs`: Implement `IDisposable` with a unique temp directory (`Path.Combine(Path.GetTempPath(), "IskolarsSaanTayo.Tests", Guid.NewGuid().ToString("N"))`) cleaned up in `Dispose()`. Cover `SaveUser`, `UsernameExists` (case-insensitive), `GetUserData` (found + `UserNotFoundException`), `EmailExists` (case-insensitive, trimmed, `null` -> `false`), `UpdatePassword`, `Load` by `userId` (found + missing -> `null`), empty username `ArgumentException`, and corrupt JSON throwing `StorageReadException`. Never read or mutate `data/`.
  - [ ] `IskolarsSaanTayo.Tests/Storage/JsonPlaceRatingStorageServiceTests.cs`: Implement `IDisposable` with a unique temp directory cleaned up in `Dispose()`. Cover `LoadRatings` when the file does not exist (returns empty list), `SaveRatings` + `LoadRatings` round-trip preserving `PlaceId`, `UserId`, `Stars`, `Comment`, and `Timestamp`, overwriting existing ratings, and corrupt JSON throwing `StorageReadException`. Never read or mutate `data/`.
- **Docs Updates:**
  - [ ] `AGENTS.md`: Update **Commands** -> **Unit Tests** from `None configured yet ...` to `dotnet test IskolarsSaanTayo.slnx`, and add `IskolarsSaanTayo.Tests/` to the **Directory Map**.
  - [ ] `docs/specs/TEMPLATE.md`: Update Section 5 Acceptance Criteria commands to `dotnet build IskolarsSaanTayo.slnx` and `dotnet test IskolarsSaanTayo.slnx`.

## 4. UI & UX Specification
N/A — Backend and test infrastructure spec with no UI/UX changes.

## 5. Acceptance Criteria (Definition of Done)
- [ ] `dotnet restore IskolarsSaanTayo.slnx` succeeds with exit code `0`.
- [ ] `dotnet build IskolarsSaanTayo.slnx` passes with 0 errors and 0 warnings (and `dotnet build IskolarsSaanTayo.slnx -c Release` passes cleanly).
- [ ] `dotnet test IskolarsSaanTayo.slnx` passes with exit code `0` and all starter tests executed and passing (0 skipped, 0 failed).
- [ ] No files under `data/` are created or modified by running `dotnet test IskolarsSaanTayo.slnx` (`git status` shows `data/` untouched).
- [ ] Only files listed in Section 2 (Allowed File Scope) are created or modified.

#### Assumptions & Open Questions
- Adding backward-compatible constructor overloads to `JsonUserStorageService` and `JsonPlaceRatingStorageService` is included in scope so tests remain strictly isolated to temp directories without modifying `AppContext.BaseDirectory/data/`. Other `Storage/Impl/` services (`JsonAdminStorageService`, `JsonPlaceStorageService`, `JsonUserProfileStorageService`) can follow the same constructor pattern in future specs when tests are added for them.
