---
name: add-dotnet-test
description: Scaffolds focused xUnit unit tests for IskolarsSaanTayo (Validation, Services, Storage/Impl, Json), including bootstrapping IskolarsSaanTayo.Tests if missing and isolating file I/O to temp directories. Use when adding unit or regression tests.
---

# Add .NET Unit Test

Write deterministic xUnit tests for `IskolarsSaanTayo`. Read `AGENTS.md` for commands and stay within the active spec's **Allowed File Scope** in `docs/specs/`.

## Bootstrapping `IskolarsSaanTayo.Tests` (First Time Only)

If no test `.csproj` exists yet and the active spec allows creating one:
1. Create `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj` targeting `net10.0-windows` with `xunit`, `xunit.runner.visualstudio`, and `Microsoft.NET.Test.Sdk`, plus a `<ProjectReference Include="..\IskolarsSaanTayo.csproj" />`.
2. Add it to `IskolarsSaanTayo.slnx` (`dotnet sln IskolarsSaanTayo.slnx add IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj`).

## Test Authoring Rules

1. **Mirror Source Structure:** Place tests under `IskolarsSaanTayo.Tests/` matching the source folders (`Validation/`, `Services/`, `Storage/`, `Json/`).
2. **Isolate File I/O:** Never read or mutate the repo's live `data/` directory in tests. For `Storage/Impl/` tests, create a unique temporary directory (`Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))`) and delete it in `Dispose()`.
3. **Cover All Paths:** Test valid cases, boundary inputs (null, empty, whitespace, max length), error/exception paths (`StorageReadException`, `UserNotFoundException`), and a regression test for any bug fix.
4. **No Fake Passes:** Never skip failing tests or relax assertions to make `dotnet test` pass.

## Verification

- Run `dotnet build IskolarsSaanTayo.slnx` and `dotnet test IskolarsSaanTayo.slnx` and confirm exit code `0`.
