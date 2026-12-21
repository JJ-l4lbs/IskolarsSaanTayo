---
name: add-domain-entity
description: Scaffolds a new persistent domain entity end-to-end in IskolarsSaanTayo (Model, Validator, JSON Storage interface + Impl, Service, and data/ seed). Use when adding a new persisted entity or data store.
---

# Add Domain Entity

Scaffold a persistent domain entity in `IskolarsSaanTayo` following the existing layered structure. Read `AGENTS.md` for build/run commands and hard rules, and stay within the active spec's **Allowed File Scope** in `docs/specs/`.

## Layer Order

1. **Model (`Models/<Entity>.cs`)**
   - Use file-scoped namespace `IskolarsSaanTayo.Models;`.
   - Keep nullable reference types explicit (`Nullable=enable`) with sensible defaults or `required` properties.
   - Match existing `System.Text.Json` conventions (`JsonOptions.Default` / `JsonOptions.Indented` use `CamelCase` + `JavaLocalDateTimeConverter`).
2. **Validation (`Validation/<Entity>Validator.cs`, when user input is accepted)**
   - Follow `EmailValidator` / `PasswordValidator` / `UsernameValidator` patterns: static methods returning `bool` or explicit validation results, trimming and bounding string inputs.
3. **Storage Interface (`Storage/I<Entity>StorageService.cs`)**
   - Namespace `IskolarsSaanTayo.Storage;`.
   - Define CRUD operations (`LoadAll()`, `LoadById(string id)`, `Save(...)`, `Update(...)`, `Delete(string id)`), matching `IPlaceStorageService`.
4. **JSON Storage Implementation (`Storage/Impl/Json<Entity>StorageService.cs`)**
   - Namespace `IskolarsSaanTayo.Storage.Impl;`.
   - Serialize/deserialize with `JsonOptions.Default` or `JsonOptions.Indented` from `IskolarsSaanTayo.Json`.
   - Throw `StorageReadException` / `StorageWriteException` from `IskolarsSaanTayo.Exceptions` on I/O or deserialization failures—never swallow exceptions silently.
   - Ensure target directories exist before writing, and handle missing/empty files cleanly.
5. **Service (`Services/<Entity>Service.cs`)**
   - Namespace `IskolarsSaanTayo.Services;`.
   - Encapsulate business rules, validation, and storage calls; wire into `PlaceDataNotifier` if dashboard views need reactive refresh notifications.
6. **Seed Data (`data/<folder>/`)**
   - Add initial JSON seed data if needed (`IskolarsSaanTayo.csproj` copies `data\**\*` to the output directory automatically).

## Verification

- Run the build command from `AGENTS.md` (`dotnet build IskolarsSaanTayo.slnx`) and confirm 0 errors and 0 warnings.
