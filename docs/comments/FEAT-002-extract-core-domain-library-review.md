# Review Log: [FEAT-002] Extract Shared Core Domain Library (`IskolarsSaanTayo.Core`)
- **Spec:** [FEAT-002-extract-core-domain-library.md](../specs/FEAT-002-extract-core-domain-library.md)
- **Branch:** `feat/extract-core-domain-library`

---

## Round 1 (2026-12-22)
- **Verdict:** `PASS`

### Verification Gates (Observed)
- `dotnet restore IskolarsSaanTayo.slnx` — **PASS** (exit code `0`)
- `dotnet build IskolarsSaanTayo.Core/IskolarsSaanTayo.Core.csproj --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, pure `net10.0` target, exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, exit code `0`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — **PASS** (`Passed: 108, Failed: 0, Skipped: 0, Total: 108`, exit code `0`)
- **Scope & Hygiene:** All 19 changed files in `30a8f38` match Section 2 (Allowed File Scope) of `FEAT-002-extract-core-domain-library.md`; root `Models/` and `Validation/` directories are removed; `data/` is untouched; no `bin/`, `obj/`, `z-temp/`, or secret files are staged or untracked. (`docs/specs/FEAT-002-extract-core-domain-library.md` is currently untracked in the working tree.)
- **Targeted UI & Functional Verification Gate:** `N/A — non-UI spec`

### Findings

#### Critical
None.

#### Major
None.

#### Minor
None.

#### Informational
- **Namespace-preserving extraction verified:** All 7 model files and 3 validator files moved cleanly to `IskolarsSaanTayo.Core/` with `<RootNamespace>IskolarsSaanTayo</RootNamespace>` and zero namespace churn across WPF views, services, storage, or existing tests. `IskolarsSaanTayo.csproj:9` excludes both `IskolarsSaanTayo.Tests\**` and `IskolarsSaanTayo.Core\**`.
- **Canonical constants verified against sources:** `IskolarsSaanTayo.Core/Constants/PlaceConstants.cs:7-14` matches `Assets/html/pup_map.html:30-33` (`14.5975`, `121.0107`, zoom `16`) and `Views/Dashboard/AdminPlaceFormView.xaml.cs:29-38` (categories, budgets with `₱` and en-dash `–`, venue types) character-for-character.
- **Geospatial model & Haversine validator verified:** `Place` (`IskolarsSaanTayo.Core/Models/Place.cs:21-23,104-109`) preserves all legacy constructors/methods and deserializes existing `data/places/places.json` entries cleanly; `CoordinateValidator` (`IskolarsSaanTayo.Core/Validation/CoordinateValidator.cs`) validates `NaN`/infinity/ranges, clamps `a` to `[0.0, 1.0]` before `Math.Sqrt`, and is thoroughly covered by `CoordinateValidatorTests` and `PlaceSerializationTests` (34 new tests added, 108 total passing).

### Approved Scope Expansions
None.
