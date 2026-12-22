# Spec: [FEAT-011] Vercel Deployment Configuration, Build Script, CI Pipeline & Web Docs
- **Status:** Ready for OpenCode
- **Branch:** `feat/vercel-deployment-and-ci-pipeline`
- **Depends on:** `docs/specs/FEAT-006-responsive-app-shell-desktop-and-mobile.md`, `docs/specs/FEAT-007-google-maps-interactive-map-view.md`, `docs/specs/FEAT-008-browse-place-details-ratings-and-bookmarks.md`, `docs/specs/FEAT-009-rankings-and-profile-views.md`, `docs/specs/FEAT-010-admin-panel-crud-image-upload-and-map-picker.md`

## 1. Objective
Configure production deployment of the `IskolarsSaanTayo.Web` Blazor WebAssembly Standalone App to Vercel (`vercel.json`, `scripts/vercel-build.sh` with `.NET 10` bootstrap, Tailwind CSS v4 build, and build-time `appsettings.json` environment injection), add a GitHub Actions CI workflow verifying both the full Windows solution (`build` + `test`) and the Linux Vercel publish pipeline, add xUnit static deployment config tests, and update `README.md` and `AGENTS.md` with web app and Vercel deployment documentation.

## 2. Allowed File Scope
- `vercel.json` (create)
- `scripts/vercel-build.sh` (create)
- `.gitattributes` (create — enforce LF line endings for `*.sh`)
- `.github/workflows/ci.yml` (create)
- `IskolarsSaanTayo.Tests/Web/DeploymentConfigTests.cs` (create)
- `README.md` (modify)
- `AGENTS.md` (modify)

## 3. Technical Requirements & Edge Cases

### Vercel Configuration (`vercel.json`)
- [ ] Include `"$schema": "https://openapi.vercel.sh/vercel.json"`.
- [ ] Set `"buildCommand": "bash scripts/vercel-build.sh"`.
- [ ] Set `"outputDirectory": "dist/wwwroot"`.
- [ ] Configure `"rewrites"` with an SPA fallback rewrite excluding `_framework/`:
  - `{ "source": "/((?!_framework/).*)", "destination": "/index.html" }`
  - Ensures client-side Blazor routes (`/map`, `/browse`, `/rankings`, `/profile`, `/admin`, `/auth/*`) resolve to `/index.html`, while missing `_framework/*` assets still return HTTP 404 rather than HTML.
- [ ] Configure `"headers"`:
  - Global (`"source": "/(.*)"`):
    - `X-Content-Type-Options`: `nosniff`
    - `X-Frame-Options`: `DENY`
    - `Referrer-Policy`: `strict-origin-when-cross-origin` *(preserves origin referrer for Google Maps HTTP Referrer API key restriction)*
    - `Permissions-Policy`: `camera=(), microphone=(), geolocation=()`
  - `"/appsettings.json"`:
    - `Cache-Control`: `no-cache, no-store, must-revalidate` *(ensures updated runtime env config takes effect immediately after redeploy)*
  - `"/index.html"`:
    - `Cache-Control`: `no-cache`

### Vercel Build Script (`scripts/vercel-build.sh`) & Line Endings (`.gitattributes`)
- [ ] Create `.gitattributes` containing `*.sh text eol=lf` so Windows checkouts never introduce CRLF into bash scripts.
- [ ] `scripts/vercel-build.sh` MUST use LF (`\n`) line endings, start with `#!/usr/bin/env bash`, and set `set -euo pipefail`.
- [ ] Export `DOTNET_CLI_TELEMETRY_OPTOUT=1`, `DOTNET_NOLOGO=1`, `DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1`.
- [ ] **`.NET 10` SDK Bootstrap:**
  - Check if `dotnet` is available and `dotnet --list-sdks` contains a `10.` SDK; if not, download `https://dot.net/v1/dotnet-install.sh` via `curl -sSL`, install `--channel 10.0` into `${DOTNET_ROOT:-$HOME/.dotnet}`, and prepend `${DOTNET_ROOT:-$HOME/.dotnet}` to `PATH`.
  - Print `dotnet --version`.
- [ ] **Environment Variable Validation:**
  - Read `SUPABASE_URL`, `SUPABASE_ANON_KEY`, `GOOGLE_MAPS_API_KEY`, and `GOOGLE_MAPS_MAP_ID` (all defaulting to `""`).
  - When running on Vercel (`"${VERCEL:-}" == "1"`) and `"${ALLOW_EMPTY_ENV:-0}" != "1"`, fail fast with a clear stderr message if `SUPABASE_URL` or `SUPABASE_ANON_KEY` is empty.
  - If `GOOGLE_MAPS_API_KEY` is empty, print a non-fatal warning to stderr (the app renders a graceful fallback when Google Maps is unconfigured).
  - **Hard Security Rule:** Never read, reference, or emit `SUPABASE_SERVICE_ROLE_KEY` anywhere in `scripts/vercel-build.sh` or `appsettings.json`.
- [ ] **Tailwind CSS v4 Build:**
  - Run `npm ci --no-audit --no-fund` (falling back to `npm install --no-audit --no-fund` if `package-lock.json` is absent) and `npm run css:build` inside `IskolarsSaanTayo.Web/`.
  - Verify `IskolarsSaanTayo.Web/wwwroot/css/app.min.css` exists and is non-empty.
- [ ] **Blazor WASM Release Publish:**
  - Run `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist -p:SkipTailwindBuild=true` (avoiding redundant Tailwind rebuild since it was just built deterministically).
  - Verify `dist/wwwroot/index.html`, `dist/wwwroot/css/app.min.css`, and `dist/wwwroot/_framework/blazor.webassembly.js` exist.
- [ ] **Runtime Config Injection (`dist/wwwroot/appsettings.json`):**
  - Write `dist/wwwroot/appsettings.json` using Node.js (`node -e` with `JSON.stringify(..., null, 2)`) so special characters are safely escaped and the tracked `IskolarsSaanTayo.Web/wwwroot/appsettings.json` in the repo is NEVER modified.
  - Exact JSON structure matching `IskolarsSaanTayo.Web/Program.cs` and `IskolarsSaanTayo.Web/Services/Map/GoogleMapsOptions.cs`:
    ```json
    {
      "Supabase": {
        "Url": "<SUPABASE_URL>",
        "AnonKey": "<SUPABASE_ANON_KEY>"
      },
      "GoogleMaps": {
        "ApiKey": "<GOOGLE_MAPS_API_KEY>",
        "MapId": "<GOOGLE_MAPS_MAP_ID>"
      }
    }
    ```
  - Remove any pre-compressed `dist/wwwroot/appsettings.json.br` and `dist/wwwroot/appsettings.json.gz` files after overwriting `dist/wwwroot/appsettings.json` so servers never serve stale compressed copies of the empty placeholder file.
  - Do NOT inject a Google Maps `<script>` tag into `index.html`; `IskolarsSaanTayo.Web/wwwroot/js/googleMapsInterop.js` already loads the Maps JS API dynamically using `GoogleMapsOptions.ApiKey`.

### GitHub Actions CI Pipeline (`.github/workflows/ci.yml`)
- [ ] Trigger on `push` (to `main`) and `pull_request`.
- [ ] **Job 1 (`build-and-test-windows`, `runs-on: windows-latest`):**
  - Checkout (`actions/checkout@v4`), setup `.NET 10` (`actions/setup-dotnet@v4` with `dotnet-version: '10.0.x'`), setup Node.js `22` (`actions/setup-node@v4` with `node-version: '22'`).
  - Run `dotnet restore IskolarsSaanTayo.slnx`.
  - Run `dotnet build IskolarsSaanTayo.slnx --no-restore` and `dotnet build IskolarsSaanTayo.slnx -c Release`.
  - Run `dotnet test IskolarsSaanTayo.slnx --no-build`.
- [ ] **Job 2 (`verify-web-publish-linux`, `runs-on: ubuntu-latest`):**
  - Checkout (`actions/checkout@v4`), setup `.NET 10` (`actions/setup-dotnet@v4` with `dotnet-version: '10.0.x'`), setup Node.js `22` (`actions/setup-node@v4` with `node-version: '22'`).
  - Run `ALLOW_EMPTY_ENV=1 bash scripts/vercel-build.sh`.
  - Verify `dist/wwwroot/index.html`, `dist/wwwroot/css/app.min.css` (non-empty), `dist/wwwroot/appsettings.json` (valid JSON with `Supabase` and `GoogleMaps` keys), `dist/wwwroot/_framework/blazor.webassembly.js`, and absence of `dist/wwwroot/appsettings.json.br` / `.gz`.
  - Verify `git diff --exit-code IskolarsSaanTayo.Web/wwwroot/appsettings.json` so the build script never dirties tracked source files.

### Static Deployment Config Unit Tests (`IskolarsSaanTayo.Tests/Web/DeploymentConfigTests.cs`)
- [ ] Follow the repo-root locator pattern used in `IskolarsSaanTayo.Tests/Supabase/SchemaValidationTests.cs`.
- [ ] Test `vercel.json`: valid JSON, `buildCommand == "bash scripts/vercel-build.sh"`, `outputDirectory == "dist/wwwroot"`, contains SPA fallback rewrite to `/index.html`, contains security headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`) and `no-cache` header for `/appsettings.json`.
- [ ] Test `scripts/vercel-build.sh`: exists, contains no `\r` (strict LF line endings), starts with `#!/usr/bin/env bash`, contains `set -euo pipefail`, references `IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj`, injects `SUPABASE_URL`, `SUPABASE_ANON_KEY`, `GOOGLE_MAPS_API_KEY`, `GOOGLE_MAPS_MAP_ID`, removes stale `appsettings.json.br` / `.gz`, and does NOT contain `SUPABASE_SERVICE_ROLE_KEY`.
- [ ] Test `.gitattributes`: enforces `*.sh text eol=lf`.
- [ ] Test `IskolarsSaanTayo.Web/wwwroot/appsettings.json`: valid JSON where `Supabase:Url`, `Supabase:AnonKey`, `GoogleMaps:ApiKey`, and `GoogleMaps:MapId` are all empty strings (no committed secrets).
- [ ] Test `.github/workflows/ci.yml`: exists and references `IskolarsSaanTayo.slnx`, `dotnet test`, and `scripts/vercel-build.sh`.

### Documentation Updates (`README.md`, `AGENTS.md`)
- [ ] **`README.md`:**
  - Fix outdated root paths (e.g., `IskolarsSaanTayo.csproj` is at repo root, not `IskolarsSaanTayo/IskolarsSaanTayo.csproj`; update Repository Layout to reflect current projects: `IskolarsSaanTayo.csproj`, `IskolarsSaanTayo.Core/`, `IskolarsSaanTayo.Web/`, `IskolarsSaanTayo.Tests/`, `supabase/`, `scripts/`, `vercel.json`, `.github/workflows/ci.yml`).
  - Add a **Web App (`IskolarsSaanTayo.Web` — Blazor WebAssembly)** section covering:
    - Prerequisites (.NET 10 SDK + Node.js 22+).
    - Local configuration (`IskolarsSaanTayo.Web/wwwroot/appsettings.Development.json` — gitignored — with `Supabase:Url`, `Supabase:AnonKey`, `GoogleMaps:ApiKey`, `GoogleMaps:MapId`) and link to `supabase/README.md` for database setup.
    - Local dev command (`dotnet run --project IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj`) and Release publish command (`dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist`).
  - Add a **Deploying to Vercel** section documenting:
    - Connecting the repo in Vercel (uses `vercel.json` automatically; `scripts/vercel-build.sh` installs .NET 10, builds Tailwind v4, injects `appsettings.json`, and publishes to `dist/wwwroot`).
    - Required/optional Vercel Environment Variables table (`SUPABASE_URL`, `SUPABASE_ANON_KEY`, `GOOGLE_MAPS_API_KEY`, `GOOGLE_MAPS_MAP_ID`) with explicit warning never to put `SUPABASE_SERVICE_ROLE_KEY` in Vercel/Blazor WASM.
    - Google Cloud Console API key restriction instructions (Maps JavaScript API only + HTTP referrer allowlist `https://<domain>/*`, `https://*.vercel.app/*`, `http://localhost:*/*`).
  - Keep existing WPF desktop instructions and troubleshooting intact (with corrected root paths).
- [ ] **`AGENTS.md`:**
  - Add `vercel.json`, `scripts/vercel-build.sh`, and `.github/workflows/ci.yml` to the Directory Map.

## 4. UI & UX Specification
Not applicable — `FEAT-011` is a deployment, CI, testing, and documentation spec with no UI/UX changes.

## 5. Acceptance Criteria (Definition of Done)
- [ ] `dotnet restore IskolarsSaanTayo.slnx` succeeds with exit code `0`.
- [ ] `dotnet build IskolarsSaanTayo.slnx` and `dotnet build IskolarsSaanTayo.slnx -c Release` pass with 0 errors and 0 warnings.
- [ ] `dotnet test IskolarsSaanTayo.slnx` passes with exit code `0` (all existing tests + new `DeploymentConfigTests` pass, 0 failed, 0 skipped).
- [ ] `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` succeeds with 0 errors and 0 warnings, and produces `dist/wwwroot/index.html`, `dist/wwwroot/css/app.min.css`, and `dist/wwwroot/_framework/blazor.webassembly.js`.
- [ ] Remove any temporary `dist/` folder after verifying publish; confirm `IskolarsSaanTayo.Web/wwwroot/appsettings.json` remains clean with empty placeholder values.
