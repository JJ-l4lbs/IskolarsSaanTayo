# AGENTS.md — Operational Contract

## Project Overview
- **Project:** Iskolar's Saan Tayo? — Desktop guide for PUP students to discover, map, filter, save, and rate places around PUP Main Campus.
- **Stack:** C# / .NET 10 (`net10.0-windows`) WPF desktop app (`UseWPF=true`, `Nullable=enable`, `ImplicitUsings=enable`) with `Microsoft.Web.WebView2` (`1.0.4402.50`) and local JSON file storage (`data/`). Windows 10/11 only.
- **Package Manager / CLI:** NuGet via `dotnet` CLI (verified with .NET SDK `10.0.401`).

## Commands (Run Before Finishing Any Task)
- **Install / Restore:** `dotnet restore IskolarsSaanTayo.slnx`
- **Run App (Dev):** `dotnet run --project IskolarsSaanTayo.csproj`
- **Build / Typecheck:** `dotnet build IskolarsSaanTayo.slnx` *(must pass with 0 errors and 0 warnings; Release: `dotnet build IskolarsSaanTayo.slnx -c Release`)*
- **Unit Tests:** `dotnet test IskolarsSaanTayo.slnx`

## Directory Map
- `App.xaml(.cs)`, `MainWindow.xaml(.cs)` — WPF entry point, shared resources, and main window shell
- `Views/` — XAML views (`Auth/`, `Dashboard/`, `Styles/`)
- `IskolarsSaanTayo.Tests/` — xUnit unit tests (`Validation/`, `Json/`, `Storage/`)
- `Models/` — Domain models (`Admin`, `User`, `Place`, `PlaceRating`, `UserProfile`)
- `Services/` — Auth, session, ratings, image utilities, and `PlaceDataNotifier`
- `Storage/` — JSON file storage interfaces and `Impl/` implementations
- `Json/` — `System.Text.Json` options and custom date converter
- `Validation/` — Input validators (email, password, username)
- `Exceptions/` — Custom storage and user exceptions
- `UI/` — UI helpers (`Toast`, `IAdminAware`)
- `Assets/html/` — Interactive PUP campus map (`pup_map.html`, Leaflet + OSM)
- `data/` — Local JSON data and place images (copied to output on build)
- `docs/specs/` — Active feature specs (frozen contracts written by Antigravity)
- `docs/comments/` — Per-spec code review logs written by Antigravity (`<TYPE>-<NNN>-<short-description>-review.md`)
- `docs/adr/` — Architecture Decision Records (historical "why")

## Hard Rules for All Agents
1. **Spec First:** Never implement a non-trivial feature without reading its active spec in `docs/specs/`.
2. **Scoped Diffs:** Only modify files listed in the spec's "Allowed File Scope" (or **Approved Scope Expansions** in the latest round of its companion `docs/comments/<TYPE>-<NNN>-<short-description>-review.md` file) unless a blocker is explicitly documented. OpenCode agents must never edit or delete `-review.md` files (owned by Antigravity).
3. **No Silent Failures:** Do not suppress compiler/nullable warnings (`#pragma warning disable`) or delete failing tests to make builds pass.
4. **Reset Over Compact:** Finish one scoped spec per session, then start a fresh session to preserve prompt caching and prevent context rot.
5. **No Secrets or Build Artifacts:** Never commit `bin/`, `obj/`, `z-temp/`, or local secret files.
6. **Spec Naming Convention:** Every spec in `docs/specs/` MUST be named `<TYPE>-<NNN>-<short-description>.md` (excluding `TEMPLATE.md`):
   - `<TYPE>`: `FEAT` (feature/enhancement), `BUG` (bug fix), or `DOCS` (documentation update).
   - `<NNN>`: 3-digit zero-padded global sequence number (`001`, `002`, `003`, ...) computed by scanning all existing specs in `docs/specs/` and incrementing the highest existing number by 1 (start at `001` if none exist).
   - `<short-description>`: lowercase kebab-case (e.g., `FEAT-001-short-description.md`, `BUG-002-login-error-state.md`, `DOCS-003-setup-guide.md`).
   - Companion UI blueprint files (`docs/specs/<TYPE>-<NNN>-<short-description>-ui.md`) and companion review logs (`docs/comments/<TYPE>-<NNN>-<short-description>-review.md`) share the parent spec's exact prefix and number and do not consume a new sequence number.
