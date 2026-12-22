---
status: active
project: IskolarsSaanTayo
updated: 2026-12-22
---

# ADR-001: Extract Platform-Agnostic Core Domain Library (`IskolarsSaanTayo.Core`)

## Context
All domain models (`Admin`, `AdminData`, `Place`, `PlaceRating`, `User`, `UserData`, `UserProfile`) and input validators (`EmailValidator`, `PasswordValidator`, `UsernameValidator`) originally lived inside the root `net10.0-windows` WPF project (`IskolarsSaanTayo.csproj`). As the project prepares to add a cross-platform web front end/back end (`IskolarsSaanTayo.Web`), keeping domain entities and validation rules coupled to a Windows-only WPF assembly prevents sharing them cleanly without duplicating models, constants, and geospatial validation logic.

## Decision
Extract the platform-agnostic domain models, canonical place/campus constants, and input/geospatial validators into a dedicated `net10.0` class library project at [IskolarsSaanTayo.Core.csproj](../../IskolarsSaanTayo.Core/IskolarsSaanTayo.Core.csproj) (see [FEAT-002-extract-core-domain-library.md](../specs/FEAT-002-extract-core-domain-library.md)):

- Target pure `net10.0` with `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, and zero Windows/WPF/WebView2 dependencies.
- Set `<RootNamespace>IskolarsSaanTayo</RootNamespace>` and preserve existing namespaces (`IskolarsSaanTayo.Models`, `IskolarsSaanTayo.Models.UserDataModels`, `IskolarsSaanTayo.Validation`) plus `IskolarsSaanTayo.Constants` so existing WPF views, services, storage classes, and unit tests require zero namespace churn.
- Exclude `IskolarsSaanTayo.Core\**` in the root `IskolarsSaanTayo.csproj` `<DefaultItemExcludes>` to prevent double-compilation, and reference `IskolarsSaanTayo.Core` from both `IskolarsSaanTayo.csproj` and `IskolarsSaanTayo.Tests/IskolarsSaanTayo.Tests.csproj`.
- Keep local JSON file storage serialization (`Json/`) and storage-specific exceptions (`Exceptions/`) in the WPF project for now until a non-WPF consumer needs them.

## Consequences
- **Benefits:** `IskolarsSaanTayo.Core` compiles cleanly on any OS/platform supporting `.NET 10`, can be directly referenced by future projects (e.g., `IskolarsSaanTayo.Web`), and centralizes `PlaceConstants` and `CoordinateValidator` as a single source of truth.
- **Trade-offs / Constraints:** Because `IskolarsSaanTayo.Core` uses `<RootNamespace>IskolarsSaanTayo</RootNamespace>` rather than `IskolarsSaanTayo.Core`, namespace names do not mirror the assembly name—new files added under `IskolarsSaanTayo.Core/` must follow the `IskolarsSaanTayo.*` convention. Keeping `IskolarsSaanTayo.csproj` at the repo root also means any future sibling project folder must be added to `<DefaultItemExcludes>` in `IskolarsSaanTayo.csproj`.
