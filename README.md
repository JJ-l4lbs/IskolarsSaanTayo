# Iskolar's Saan Tayo?

A cross-platform guide (Windows desktop and web) for **Polytechnic University of the Philippines (PUP)** students to discover, map, filter, save, and rate nearby study nooks, food spots, and hangout places around PUP Main Campus.

This repository is organized into four projects under `IskolarsSaanTayo.slnx`:

- **WPF Desktop App (`IskolarsSaanTayo.csproj` — C# / .NET 10 WPF):** Windows 10/11 desktop app using local JSON storage (`data/`) and Microsoft Edge WebView2 (`Assets/html/pup_map.html`).
- **Web App (`IskolarsSaanTayo.Web/` — .NET 10 Blazor WebAssembly + Tailwind CSS v4):** Cross-platform desktop and mobile web app backed by Supabase (Auth, Postgres, Storage) and Google Maps JS, deployable to Vercel.
- **Shared Domain Library (`IskolarsSaanTayo.Core/` — .NET 10):** Shared models, validation rules, and constants used by both the WPF and Web apps.
- **Unit Test Suite (`IskolarsSaanTayo.Tests/` — xUnit):** Automated tests covering validation, JSON serialization, local storage, models, Supabase schema/RLS alignment, and web services.

### Key Things to Know Upfront

- **WPF Desktop App:** No database server or `.env` file required. All data (users, admins, profiles, places, ratings, and place images) is stored locally as JSON files and image assets under `data/`.
- **Web App:** Connects to Supabase (Auth, Postgres, Storage) and optionally Google Maps JS via runtime `appsettings` configuration.
- **Internet access is required** for:
  - Restoring NuGet packages (e.g., `Microsoft.Web.WebView2`) and npm packages (for Tailwind CSS in `IskolarsSaanTayo.Web/`).
  - Loading the interactive campus map at runtime (`pup_map.html` via Leaflet/OpenStreetMap in WPF; Google Maps JS in the web app).

---

## Features

- **Interactive PUP Main Campus Map:** Leaflet + OpenStreetMap (`Assets/html/pup_map.html`) in WPF; Google Maps JS with custom markers and a place preview drawer in the Web app.
- **Browse, Search & Filter:** Discover spots by category, budget, and venue type, and inspect full place details.
- **Ratings & Bookmarks:** Submit, update, and delete 1–5 star ratings/reviews and save favorite places.
- **Rankings & Profile:** View top-ranked campus spots and manage student profile details.
- **Admin Panel:** Create, edit, and delete places, upload place images (`data/place-images/` in WPF; Supabase `place-images` Storage bucket in Web), and pick coordinates within 1 km of PUP Main Campus.
- **Shared Design System:** Consistent PUP Maroon & Gold visual tokens (`docs/DESIGN_SYSTEM.md`), with a responsive desktop top nav and mobile bottom nav on the Web app.

---

## Repository Layout

```text
.
├── IskolarsSaanTayo.slnx           # .NET XML solution file
├── IskolarsSaanTayo.csproj         # WPF desktop app (net10.0-windows, UseWPF=true, WebView2)
├── App.xaml(.cs)                   # WPF application entry & shared styles
├── MainWindow.xaml(.cs)            # WPF window shell & navigation host
├── Assets/html/pup_map.html        # Leaflet + OpenStreetMap PUP campus map
├── data/                           # Seeded JSON data & place images (copied on build)
├── Exceptions/                     # Custom storage & user exceptions
├── Json/                           # System.Text.Json options & date converter
├── Services/                       # Auth, session, ratings, image helper, event bus
├── Storage/                        # JSON file storage interfaces & implementations
├── UI/                             # Toast notifications & IAdminAware contract
├── Views/                          # XAML Auth, Dashboard, and style dictionaries
├── IskolarsSaanTayo.Core/           # Shared net10.0 domain library (Models, Validation, Constants)
├── IskolarsSaanTayo.Web/            # Blazor WebAssembly Standalone app (net10.0 + Tailwind CSS v4)
├── IskolarsSaanTayo.Tests/          # xUnit unit tests (Validation, Json, Storage, Models, Supabase, Web)
├── supabase/                       # Supabase schema migrations, RLS/RPCs, storage, seed.sql & README
├── docs/                           # Design system, frozen feature specs, ADRs, and review logs
├── scripts/                        # Utility & CI/Vercel build scripts (vercel-build.sh, seed helper)
├── vercel.json                     # Vercel SPA rewrites, security headers & build config
├── .github/workflows/ci.yml        # GitHub Actions CI (Windows build/test + Linux web publish)
└── README.md                       # This guide
```

---

## Quick Start: WPF Desktop App (`IskolarsSaanTayo`)

> **Operating System Requirement:** **Windows 10 (1809+) or Windows 11 only.** The WPF project targets `net10.0-windows` and uses WPF and Microsoft Edge WebView2. For macOS, Linux, or mobile browsers, use the [Web App (`IskolarsSaanTayo.Web`)](#web-app-iskolarssaantayoweb--blazor-webassembly) instead.

### Step 1 — Install Prerequisites (Starting from Zero)

1. **Git** *(only needed if you have not cloned the repository yet)*
   - Download from https://git-scm.com/download/win or run in PowerShell:
     ```powershell
     winget install Git.Git
     ```

2. **.NET 10 SDK** *(required — verified with SDK `10.0.401`)*
   - **Option A — Windows Package Manager (`winget`) in PowerShell:**
     ```powershell
     winget install Microsoft.DotNet.SDK.10
     ```
   - **Option B — Official installer:**
     Download the **.NET 10.0 SDK (x64)** (or **ARM64** on ARM-based Windows devices) from https://dotnet.microsoft.com/download/dotnet/10.0 and run the installer.
   - Close and reopen your terminal, then verify:
     ```powershell
     dotnet --version
     ```
     It should print a version starting with `10.` (for example, `10.0.401`).

3. **Microsoft Edge WebView2 Runtime** *(required for the interactive PUP map)*
   - Pre-installed on Windows 11 and most up-to-date Windows 10 machines.
   - If the Map tab renders blank or WebView2 is missing, download the **Evergreen Bootstrapper** from https://developer.microsoft.com/en-us/microsoft-edge/webview2/ or install via PowerShell:
     ```powershell
     winget install Microsoft.EdgeWebView2Runtime
     ```
   - *Note:* If WebView2 Runtime is absent, the app still launches and works, except the Map tab stays blank.

4. **IDE *(Optional — not required if using the CLI)***
   - **Visual Studio 2022 (17.13+) or Visual Studio 2026** with the **.NET desktop development** workload. *(Older Visual Studio releases cannot open `.slnx` solution files; open `IskolarsSaanTayo.csproj` directly or use the `dotnet` CLI.)*
   - **VS Code** with the **C# Dev Kit** extension.
   - **JetBrains Rider**.

### Step 2 — Restore, Build, and Run via CLI (Recommended)

Open PowerShell in the **repository root** (the folder containing `IskolarsSaanTayo.slnx`) and run:

```powershell
dotnet restore IskolarsSaanTayo.slnx
dotnet build IskolarsSaanTayo.slnx
dotnet run --project IskolarsSaanTayo.csproj
```

What happens automatically:
- `dotnet restore` downloads `Microsoft.Web.WebView2` (`1.0.4402.50`) from NuGet.
- `dotnet build` compiles the WPF app and copies `data/` and `Assets/html/` into the build output directory.
- `dotnet run` launches the **Iskolar's Saan Tayo?** login window (`420x720`, maximizes upon login).

To produce a Release build executable without immediately launching it:

```powershell
dotnet build IskolarsSaanTayo.slnx -c Release
```

The compiled executable is written to:
`bin\Release\net10.0-windows\IskolarsSaanTayo.exe`

### Alternative — Running in Visual Studio or VS Code

- **Visual Studio (2022 17.13+ / 2026):**
  1. Open `IskolarsSaanTayo.slnx`.
  2. Wait for NuGet package restore to finish.
  3. Press `F5` (Debug) or `Ctrl+F5` (Run without debugging).
- **VS Code:**
  1. Open the repository root folder.
  2. Install the **C# Dev Kit** extension.
  3. Run `dotnet run --project IskolarsSaanTayo.csproj` from the integrated terminal, or launch the project using the C# Dev Kit **Run** button.

### How Runtime Data Persistence Works

`IskolarsSaanTayo` resolves its JSON storage and images relative to `AppContext.BaseDirectory`:

```text
bin/<Configuration>/net10.0-windows/data/
```

During build, `<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>` copies the seeded files from `data/` into the `bin/` output folder:

- Any changes you make while running the app (new user signups, added/edited/deleted places, ratings, saved places, uploaded images) are saved inside `bin/<Configuration>/net10.0-windows/data/`.
- Your source seed files in `data/` remain untouched.
- To reset runtime data back to the initial seeded state, run:
  ```powershell
  dotnet clean IskolarsSaanTayo.slnx
  ```
  (or delete `bin/`), then build and run again.

---

## Web App (`IskolarsSaanTayo.Web` — Blazor WebAssembly)

The web companion is a .NET 10 Blazor WebAssembly Standalone app styled with Tailwind CSS v4, backed by Supabase and Google Maps JS.

### Prerequisites

- **.NET 10 SDK** (`10.0.401` or later)
- **Node.js 22+** and **npm** (used to build `IskolarsSaanTayo.Web/wwwroot/css/app.min.css` via `@tailwindcss/cli`)

### Local Configuration

1. Set up your Supabase project and database schema by following [`supabase/README.md`](supabase/README.md).
2. Create `IskolarsSaanTayo.Web/wwwroot/appsettings.Development.json` (gitignored) with your public client configuration:

   ```json
   {
     "Supabase": {
       "Url": "https://your-project-ref.supabase.co",
       "AnonKey": "your-supabase-anon-key"
     },
     "GoogleMaps": {
       "ApiKey": "your-google-maps-browser-api-key",
       "MapId": "your-optional-map-id"
     }
   }
   ```

   > Never commit secrets or `SUPABASE_SERVICE_ROLE_KEY` into `IskolarsSaanTayo.Web/wwwroot/appsettings.json`. The tracked `appsettings.json` must remain an empty placeholder.

### Run Locally & Publish

Run the Blazor WebAssembly dev server from the repository root:

```powershell
dotnet run --project IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj
```

During build, MSBuild automatically runs `npm install` (if `node_modules` is absent) and `npm run css:build` inside `IskolarsSaanTayo.Web/` to generate `wwwroot/css/app.min.css`. For live Tailwind CSS rebuilding while editing styles, run `npm run css:watch` inside `IskolarsSaanTayo.Web/`.

Publish a Release static bundle into `dist/`:

```powershell
dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist
```

---

## Deploying to Vercel

The repository is pre-configured for Vercel via `vercel.json` and `scripts/vercel-build.sh`.

1. **Connect the repository in Vercel:**
   - Import the repository in the Vercel Dashboard.
   - Vercel reads `vercel.json` automatically, runs `bash scripts/vercel-build.sh`, and serves `dist/wwwroot` with SPA fallback rewrites (`_framework/*` excluded) and security/cache headers.
   - `scripts/vercel-build.sh` installs the .NET 10 SDK on the Linux build container if needed, builds the Tailwind CSS v4 bundle, publishes `IskolarsSaanTayo.Web`, writes `dist/wwwroot/appsettings.json` from environment variables (without modifying tracked `IskolarsSaanTayo.Web/wwwroot/appsettings.json`), and removes stale `.br`/`.gz` copies of `appsettings.json`.

2. **Configure Vercel Environment Variables:**

   | Variable | Required | Description |
   | --- | --- | --- |
   | `SUPABASE_URL` | Yes | Your Supabase project URL (`https://<ref>.supabase.co`). |
   | `SUPABASE_ANON_KEY` | Yes | Your Supabase public `anon` key. |
   | `GOOGLE_MAPS_API_KEY` | Optional | Browser-restricted Google Maps JavaScript API key (renders a fallback state if omitted). |
   | `GOOGLE_MAPS_MAP_ID` | Optional | Google Maps Vector Map ID for Advanced Markers. |

   > **Security Warning:** **NEVER** add `SUPABASE_SERVICE_ROLE_KEY` to Vercel environment variables for this app or anywhere in Blazor WebAssembly. All client-side configuration in `appsettings.json` is publicly downloadable by browsers.

3. **Restrict Your Google Maps API Key (Google Cloud Console):**
   - Under **API restrictions**, restrict the key to **Maps JavaScript API** only.
   - Under **Application restrictions → Websites (HTTP referrers)**, allowlist only your origins:
     - `https://<your-custom-domain>/*`
     - `https://*.vercel.app/*`
     - `http://localhost:*/*` *(for local development)*

---

## Testing & Continuous Integration

Run the full xUnit test suite from the repository root:

```powershell
dotnet test IskolarsSaanTayo.slnx
```

GitHub Actions (`.github/workflows/ci.yml`) runs on pushes to `main` and pull requests with two jobs:
- **`build-and-test-windows`:** Restores `IskolarsSaanTayo.slnx`, builds Debug and Release configurations, and runs `dotnet test IskolarsSaanTayo.slnx`.
- **`verify-web-publish-linux`:** Runs `scripts/vercel-build.sh`, verifies the published `dist/wwwroot` bundle and generated `appsettings.json`, and checks that the tracked `IskolarsSaanTayo.Web/wwwroot/appsettings.json` remains untouched.

---

## Logging In & Seeded Test Accounts

- **WPF Desktop App:** Uses the pre-seeded local JSON accounts in `data/users/` and `data/admins/admins.json` listed below.
- **Web App:** Authenticates against Supabase Auth (`public.profiles`) and verifies admin access codes server-side via `private.app_secrets` (see [`supabase/README.md`](supabase/README.md)).

### User Accounts (`User` → `Log In`) — WPF Desktop App

| Username | Password | Email | Source File |
| --- | --- | --- | --- |
| `user1` | `1234` | `user1@gmail.com` | `data/users/u.json` |
| `sdgdgs` | `12345` | `mathew@gimali.com` | `data/users/s.json` |

### Admin Accounts (`Admin`) — WPF Desktop App

All WPF desktop admin logins require the exact uppercase Admin Code: **`ISKOLAR`**

| Username | Password | Admin Code | Email |
| --- | --- | --- | --- |
| `admin1` | `1234` | `ISKOLAR` | `admin1@example.com` |
| `admin2` | `adminpass2` | `ISKOLAR` | `admin2@example.com` |
| `admin3` | `adminpass3` | `ISKOLAR` | `admin3@example.com` |
| `admin4` | `adminpass4` | `ISKOLAR` | `admin4@example.com` |
| `admin5` | `adminpass5` | `ISKOLAR` | `admin5@example.com` |

### New User Sign-Up Validation Rules (Shared via `IskolarsSaanTayo.Core`)

When registering a new student account (`User` → `Sign Up`):
- **Username:** 3–8 characters, lowercase letters and digits only (`a-z`, `0-9`), must start with a letter, and cannot start with `admin`. (Input is trimmed and lowercased automatically.)
- **Password:** at least 4 characters after trimming whitespace.
- **Email:** no spaces, exactly one `@` (not the first character), a `.` at least two characters after `@`, and cannot end with `.`.

---

## Troubleshooting

| Symptom / Error | Cause | Fix |
| --- | --- | --- |
| `'dotnet' is not recognized` or `NETSDK1045: The current .NET SDK does not support targeting .NET 10.0` | .NET 10 SDK is missing or your terminal has an older `PATH` | Install the **.NET 10 SDK**, close and reopen your terminal, and verify `dotnet --version` prints `10.x.x`. |
| Visual Studio cannot open `IskolarsSaanTayo.slnx` | Visual Studio is older than 2022 `17.13` | Upgrade to VS 2022 `17.13+` / VS 2026, open `IskolarsSaanTayo.csproj` directly, or run via `dotnet` CLI. |
| `NU1301` or NuGet restore failure | No internet/proxy access to NuGet feed | Verify connectivity to `https://api.nuget.org/v3/index.json` so packages can restore. |
| **Map** tab is blank in `IskolarsSaanTayo` (WPF) | Missing WebView2 Runtime or no internet access | Install **Microsoft Edge WebView2 Runtime** (`winget install Microsoft.EdgeWebView2Runtime`) and verify internet access to `unpkg.com` and `tile.openstreetmap.org`. |
| Tailwind CSS build fails (`npm` not found) | Node.js / npm is missing from `PATH` | Install **Node.js 22+** and npm, reopen your terminal, and rebuild. |
| Web app shows Supabase not configured warning | Missing local `appsettings.Development.json` | Create `IskolarsSaanTayo.Web/wwwroot/appsettings.Development.json` with `Supabase:Url` and `Supabase:AnonKey`. |
| Web Map page shows fallback state | Missing or restricted Google Maps API key | Configure `GoogleMaps:ApiKey` in `appsettings.Development.json` (or Vercel env vars) and verify HTTP referrer restrictions. |
| WPF Admin login shows `"Invalid admin code"` | Wrong or lowercase admin code | Enter **`ISKOLAR`** in exact uppercase. |
| Changes made in `IskolarsSaanTayo` (WPF) disappeared after cleaning | `dotnet clean` removes `bin/`, where runtime JSON copies live | This is expected — runtime data is stored in `bin/<Configuration>/net10.0-windows/data/`, while `data/` holds the seed files. |

---

## Additional Documentation

- [`docs/DESIGN_SYSTEM.md`](docs/DESIGN_SYSTEM.md) — Shared visual tokens, typography, pill styles, and accessibility baseline.
- [`supabase/README.md`](supabase/README.md) — Supabase migrations, RLS/RPC setup, admin code rotation, and JSON seed import.
- [`docs/adr/`](docs/adr/) — Architecture Decision Records (`ADR-001` through `ADR-005`).
- [`docs/specs/`](docs/specs/) — Frozen feature specifications (`FEAT-001` through `FEAT-011`).
