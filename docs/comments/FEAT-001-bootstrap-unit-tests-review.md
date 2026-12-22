# Review Log: [FEAT-001] Bootstrap xUnit Unit Test Project
- **Spec:** [FEAT-001-bootstrap-unit-tests.md](../specs/FEAT-001-bootstrap-unit-tests.md)
- **Branch:** `feat/bootstrap-unit-tests`

---

## Round 1 (2026-12-22)
- **Verdict:** `CHANGES REQUESTED`

### Verification Gates (Observed)
- `dotnet restore IskolarsSaanTayo.slnx` — **PASS** (exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, exit code `0`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — **PASS** (`Passed: 74, Failed: 0, Skipped: 0, Total: 74`, exit code `0`)
- **Scope & Hygiene:** All created/modified files match Section 2 of `FEAT-001-bootstrap-unit-tests.md`; `data/` is untouched; no `bin/`, `obj/`, or secret artifacts are staged.

### Findings

#### Critical
None.

#### Major
1. **`[Confirmed]` Non-standard `#if ISKOLARS_SAAN_TAYO_TESTS` guard and output-path workaround instead of excluding `IskolarsSaanTayo.Tests/**` in `IskolarsSaanTayo.csproj`**
   - **Locations:**
     - `IskolarsSaanTayo.csproj:3-9`
     - `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj:11-15`
     - `IskolarsSaanTayo.Tests/Validation/EmailValidatorTests.cs:1`
     - `IskolarsSaanTayo.Tests/Validation/PasswordValidatorTests.cs:1`
     - `IskolarsSaanTayo.Tests/Validation/UsernameValidatorTests.cs:1`
     - `IskolarsSaanTayo.Tests/Json/JavaLocalDateTimeConverterTests.cs:1`
     - `IskolarsSaanTayo.Tests/Storage/JsonUserStorageServiceTests.cs:1`
     - `IskolarsSaanTayo.Tests/Storage/JsonPlaceRatingStorageServiceTests.cs:1`
   - **Problem:** Because `IskolarsSaanTayo.csproj` lives at the repo root, its default SDK globs sweep in `IskolarsSaanTayo.Tests/**`. To stay inside the spec's Allowed File Scope without editing `IskolarsSaanTayo.csproj`, the implementation wraps every test file in `#if ISKOLARS_SAAN_TAYO_TESTS ... #endif` and redirects `IntermediateOutputPath`/`OutputPath` to `..\obj\` and `..\bin\`.
     - Every future test file added by developers or `.agents/skills/add-dotnet-test/SKILL.md` that omits `#if ISKOLARS_SAAN_TAYO_TESTS` will immediately break `dotnet build IskolarsSaanTayo.slnx`.
     - `IskolarsSaanTayo.csproj` still includes non-`.cs` items under `IskolarsSaanTayo.Tests/` in its default `None`/`Page` globs, and `dotnet restore` still writes `project.assets.json` into `IskolarsSaanTayo.Tests/obj/` while compilation writes into `../obj/IskolarsSaanTayo.Tests/`.
   - **Fix:** Add `<DefaultItemExcludes>$(DefaultItemExcludes);IskolarsSaanTayo.Tests\**</DefaultItemExcludes>` inside `<PropertyGroup>` in `IskolarsSaanTayo.csproj`, remove `DefineConstants`, `IntermediateOutputPath`, and `OutputPath` overrides from `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj`, and remove `#if ISKOLARS_SAAN_TAYO_TESTS` / `#endif` from all 6 test files.

#### Minor
2. **`[Confirmed]` Directory Map path mismatch in `AGENTS.md`**
   - **Location:** `AGENTS.md:17`
   - **Problem:** `AGENTS.md` documents `IskolarsSaanTayo.Tests/` as containing `Storage/Impl/`, whereas the test files are placed directly under `IskolarsSaanTayo.Tests/Storage/` (`JsonUserStorageServiceTests.cs` and `JsonPlaceRatingStorageServiceTests.cs`).
   - **Fix:** Update `AGENTS.md:17` from ``(`Validation/`, `Json/`, `Storage/Impl/`)`` to ``(`Validation/`, `Json/`, `Storage/`)``.

#### Informational
- **Storage refactor & callers verified:** `Storage/Impl/JsonUserStorageService.cs` and `Storage/Impl/JsonPlaceRatingStorageService.cs` cleanly replace static directory paths with injected instance fields while preserving parameterless constructors for all existing callers (`Services/PlaceRatingService.cs:15`, `Services/UserAuthService.cs:12`, `Views/Dashboard/ProfileView.xaml.cs:18`).
- **Test quality:** All 74 tests are deterministic, cover every edge case specified in Section 3, and isolate filesystem state to unique `Path.GetTempPath()` directories cleaned up in `Dispose()`.

### Approved Scope Expansions
- `IskolarsSaanTayo.csproj` (modify — authorized for `<DefaultItemExcludes>` fix in Finding #1)

### OpenCode Remediation Checklist
```markdown
Remediate FEAT-001 Round 1 findings in `docs/comments/FEAT-001-bootstrap-unit-tests-review.md` on branch `feat/bootstrap-unit-tests`:

1. In `IskolarsSaanTayo.csproj`, add `<DefaultItemExcludes>$(DefaultItemExcludes);IskolarsSaanTayo.Tests\**</DefaultItemExcludes>` inside the main `<PropertyGroup>`.
2. In `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj`, remove the workaround comment and the `<DefineConstants>`, `<IntermediateOutputPath>`, and `<OutputPath>` elements.
3. Remove `#if ISKOLARS_SAAN_TAYO_TESTS` and `#endif` from all 6 test files under `IskolarsSaanTayo.Tests/`.
4. In `AGENTS.md` (Directory Map), update `IskolarsSaanTayo.Tests/` subfolders from `Storage/Impl/` to `Storage/`.
5. Run `dotnet restore IskolarsSaanTayo.slnx`, `dotnet build IskolarsSaanTayo.slnx`, `dotnet build IskolarsSaanTayo.slnx -c Release`, and `dotnet test IskolarsSaanTayo.slnx`, confirming 0 warnings, 0 errors, all 74 tests passing, and `data/` untouched in `git status`.
```

---

## Round 2 (2026-12-22)
- **Verdict:** `PASS`

### Verification Gates (Observed)
- `dotnet restore IskolarsSaanTayo.slnx` — **PASS** (exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, exit code `0`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — **PASS** (`Passed: 74, Failed: 0, Skipped: 0, Total: 74`, exit code `0`)
- `git status --short -- data/` — **PASS** (`data/` untouched)
- **Targeted UI & Functional Verification Gate:** `N/A — non-UI spec`

### Prior Findings Reconciliation
1. **Round 1 Finding #1 (Major) — `RESOLVED`:** `IskolarsSaanTayo.csproj:9` now excludes `IskolarsSaanTayo.Tests\**` via `<DefaultItemExcludes>$(DefaultItemExcludes);IskolarsSaanTayo.Tests\**</DefaultItemExcludes>`. `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj` no longer overrides `DefineConstants`, `IntermediateOutputPath`, or `OutputPath`, and `#if ISKOLARS_SAAN_TAYO_TESTS` / `#endif` guards have been removed from all 6 test files.
2. **Round 1 Finding #2 (Minor) — `RESOLVED`:** `AGENTS.md:17` now accurately lists `IskolarsSaanTayo.Tests/` subfolders as `(`Validation/`, `Json/`, `Storage/`)`.

### New Findings

#### Critical
None.

#### Major
None.

#### Minor
None.

#### Informational
- **Unrelated workflow-tooling edits in working tree:** `git status` also shows uncommitted edits to `.agents/skills/code-reviewer/SKILL.md`, `.agents/skills/spec-writer/SKILL.md`, `.opencode/agents/implementer.md`, `.opencode/agents/qa-auditor.md`, `.opencode/agents/ui-ux.md`, and the `docs/comments/` convention lines in `AGENTS.md`. These are workflow-infrastructure changes outside `FEAT-001`; consider committing them separately from the `FEAT-001` implementation commit before merging `feat/bootstrap-unit-tests`.

### Approved Scope Expansions
None (Round 1 expansion for `IskolarsSaanTayo.csproj` satisfied).
