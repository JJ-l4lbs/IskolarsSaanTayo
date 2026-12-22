# Spec: [FEAT-003] Scaffold Blazor WebAssembly App & Tailwind CSS v4 PUP Theme
- **Status:** Ready for OpenCode
- **Branch:** `feat/scaffold-blazor-wasm-and-tailwind-theme`
- **Depends on:** `docs/specs/FEAT-002-extract-core-domain-library.md`

## 1. Objective
Scaffold `IskolarsSaanTayo.Web` as a `.NET 10` Blazor WebAssembly Standalone App referencing `IskolarsSaanTayo.Core`, wire it into `IskolarsSaanTayo.slnx` while isolating the root WPF project's compile globs, and configure Tailwind CSS v4 (`@tailwindcss/cli`) via MSBuild with the canonical PUP Design System tokens and semantic pill classes from `docs/DESIGN_SYSTEM.md`. Render a PUP Token & Pill Showcase smoke-test page at `/` proving `IskolarsSaanTayo.Core` (`PlaceConstants`, `CoordinateValidator`) and responsive Desktop/Mobile breakpoints work cleanly in the browser.

## 2. Allowed File Scope
- `IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj` (create)
- `IskolarsSaanTayo.Web/Program.cs` (create)
- `IskolarsSaanTayo.Web/App.razor` (create)
- `IskolarsSaanTayo.Web/_Imports.razor` (create)
- `IskolarsSaanTayo.Web/Layout/MainLayout.razor` (create)
- `IskolarsSaanTayo.Web/Pages/Home.razor` (create)
- `IskolarsSaanTayo.Web/Styles/app.css` (create)
- `IskolarsSaanTayo.Web/package.json` (create)
- `IskolarsSaanTayo.Web/package-lock.json` (create)
- `IskolarsSaanTayo.Web/Properties/launchSettings.json` (create)
- `IskolarsSaanTayo.Web/wwwroot/index.html` (create)
- `IskolarsSaanTayo.Web/wwwroot/appsettings.json` (create)
- `IskolarsSaanTayo.slnx` (modify)
- `IskolarsSaanTayo.csproj` (modify)
- `.gitignore` (modify)
- `AGENTS.md` (modify)

## 3. Technical Requirements & Edge Cases
- **Blazor WebAssembly Project & Solution Wiring:**
  - [ ] Create `IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj` using `<Project Sdk="Microsoft.NET.Sdk.BlazorWebAssembly">` with `<TargetFramework>net10.0</TargetFramework>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, and `<RootNamespace>IskolarsSaanTayo.Web</RootNamespace>`.
  - [ ] Reference `Microsoft.AspNetCore.Components.WebAssembly` (`10.0.*`) and `Microsoft.AspNetCore.Components.WebAssembly.DevServer` (`10.0.*`, `PrivateAssets="all"`).
  - [ ] Add `<ProjectReference Include="..\IskolarsSaanTayo.Core\IskolarsSaanTayo.Core.csproj" />`.
  - [ ] Add `IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj` to `IskolarsSaanTayo.slnx` (e.g., via `dotnet sln IskolarsSaanTayo.slnx add IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj`).
  - [ ] **WPF Compile Isolation:** In `IskolarsSaanTayo.csproj`, update `<DefaultItemExcludes>` to exclude `IskolarsSaanTayo.Web\**`:
    `<DefaultItemExcludes>$(DefaultItemExcludes);IskolarsSaanTayo.Tests\**;IskolarsSaanTayo.Core\**;IskolarsSaanTayo.Web\**</DefaultItemExcludes>`
    so the root WPF SDK project never compiles files inside `IskolarsSaanTayo.Web/`.
  - [ ] Do NOT include Bootstrap (`wwwroot/lib/bootstrap/`), default `Counter`/`Weather` pages, or `sample-data/` JSON files.
- **Tailwind CSS v4 & MSBuild Integration:**
  - [ ] Create `IskolarsSaanTayo.Web/package.json` with `"private": true`, `devDependencies` containing `"tailwindcss": "^4.0.0"` and `"@tailwindcss/cli": "^4.0.0"`, and scripts:
    - `"css:build": "tailwindcss -i Styles/app.css -o wwwroot/css/app.min.css --minify"`
    - `"css:watch": "tailwindcss -i Styles/app.css -o wwwroot/css/app.min.css --watch"`
  - [ ] Generate `IskolarsSaanTayo.Web/package-lock.json` via `npm install` inside `IskolarsSaanTayo.Web/`.
  - [ ] Add an MSBuild target `BuildTailwindCss` in `IskolarsSaanTayo.Web.csproj` running `BeforeTargets="BeforeBuild;AssignTargetPaths"` with `Condition="'$(SkipTailwindBuild)' != 'true'"`:
    - Runs `npm install --no-audit --no-fund` in `$(MSBuildProjectDirectory)` only when `!Exists('$(MSBuildProjectDirectory)\node_modules')`.
    - Runs `npm run css:build` in `$(MSBuildProjectDirectory)` so `wwwroot/css/app.min.css` is always generated before static web asset discovery.
    - Ensure `wwwroot/css/app.min.css` is included in the published `dist/wwwroot/css/app.min.css` output even when starting from a clean working tree where `app.min.css` did not exist prior to `dotnet publish`.
- **Tailwind CSS v4 Entry (`IskolarsSaanTayo.Web/Styles/app.css`):**
  - [ ] Start with `@import "tailwindcss";`.
  - [ ] Define `@theme` with all PUP colors (`--color-pup-maroon`, `--color-pup-maroon-bright`, `--color-pup-maroon-dark`, `--color-pup-gold`, `--color-pup-gold-warm`, `--color-pup-gold-champion`, `--color-cream-card`, `--color-cream-border`, `--color-canvas`, `--color-surface-muted`, `--color-surface-card`, `--color-ink-primary`, `--color-ink-secondary`, `--color-ink-muted`, `--color-success`, `--color-success-bg`, `--color-rating-star`, `--color-save-star`, `--color-rank-silver`, `--color-pill-ink`), fonts (`--font-display`, `--font-sans`), radii (`--radius-card`, `--radius-pill`, `--radius-badge`), and shadows (`--shadow-card`, `--shadow-overlay`) matching `docs/DESIGN_SYSTEM.md` exact values.
  - [ ] Define `@layer base` setting `body` font-family to `var(--font-sans)`, background to `var(--color-canvas)`, and text color to `var(--color-ink-primary)`, and `h1, h2, h3, h4` font-family to `var(--font-display)`.
  - [ ] Define `@layer components` with `.pill-base` and all 6 semantic pill classes (`.pill-price-low`, `.pill-price-mid`, `.pill-price-high`, `.pill-amenity`, `.pill-payment`, `.pill-env`) matching `docs/DESIGN_SYSTEM.md` and `Views/Styles/PlaceDetailsStyles.xaml`, plus `#blazor-error-ui` styling (hidden by default via `display: none`).
- **Blazor App Shell & HTML Entry:**
  - [ ] `IskolarsSaanTayo.Web/Program.cs`: `WebAssemblyHostBuilder.CreateDefault(args)`, add `App` (`#app`) and `HeadOutlet` (`head::after`), register scoped `HttpClient` with `builder.HostEnvironment.BaseAddress`.
  - [ ] `IskolarsSaanTayo.Web/App.razor` & `_Imports.razor`: standard Blazor router (`AppAssembly="@typeof(App).Assembly"`) with a clean `NotFound` message styled with PUP tokens, and `@using IskolarsSaanTayo.Constants` / `@using IskolarsSaanTayo.Validation` available in `_Imports.razor`.
  - [ ] `IskolarsSaanTayo.Web/Properties/launchSettings.json`: configure `http` and `https` launch profiles for local development.
  - [ ] `IskolarsSaanTayo.Web/wwwroot/index.html`:
    - Set `<title>Iskolar's Saan Tayo? — PUP Campus Guide</title>` and responsive viewport meta.
    - Preconnect to `https://fonts.googleapis.com` and `https://fonts.gstatic.com`, load `Plus Jakarta Sans` (600, 700, 800) and `Inter` (400, 500, 600).
    - Link `css/app.min.css`.
    - Render a centered PUP Maroon/Cream loading splash inside `#app` while WASM initializes.
    - Include `#blazor-error-ui` with reload/dismiss links and `<script src="_framework/blazor.webassembly.js"></script>`.
  - [ ] `IskolarsSaanTayo.Web/wwwroot/appsettings.json`: placeholder keys only (`Supabase:Url`, `Supabase:AnonKey`, `GoogleMaps:ApiKey` — all empty strings `""`, zero secrets).
- **`.gitignore` & `AGENTS.md` Updates:**
  - [ ] Add `node_modules/`, `dist/`, and `IskolarsSaanTayo.Web/wwwroot/css/app.min.css` to `.gitignore`.
  - [ ] Update `AGENTS.md` Stack, Commands (add `dotnet run --project IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj` and `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist`), and Directory Map (document `IskolarsSaanTayo.Web/` and `docs/DESIGN_SYSTEM.md`).

## 4. UI & UX Specification
Approved via `ui-ux-designer` against `docs/DESIGN_SYSTEM.md` (Modern Web Font Stack: `Plus Jakarta Sans` + `Inter`, PUP Token & Pill Showcase at `/`).

- **Host & Viewport Targets:** Browser SPA (`/` via `MainLayout.razor` + `Pages/Home.razor`), verified at **Desktop (`1440x900`, `>= 1024px`)** and **Mobile (`390x844`, `< 1024px`)**.
- **Layout Wireframe (`MainLayout.razor` + `Pages/Home.razor`):**
  ```text
  <div class="min-h-screen bg-canvas text-ink-primary">
    <header class="bg-gradient-to-r from-pup-maroon to-pup-maroon-bright text-white shadow-card">
      [Container max-w-6xl mx-auto px-4 py-6 lg:px-8 lg:py-8]
        ├── Title: "Iskolar's Saan Tayo?" (font-display, text-2xl lg:text-3xl font-extrabold)
        ├── Subtitle: "PUP Main Campus Guide — Web Theme & Core Verification" (text-white/90)
        └── Status Row (flex-wrap gap-3):
            ├── Core Verification Pill (bg-pup-gold text-ink-primary rounded-full px-3.5 py-1.5 font-semibold):
            │   "PUP Center: 14.5975, 121.0107 • Within 1 km: True" (live from PlaceConstants & CoordinateValidator)
            └── Breakpoint Indicator Pill (bg-white/15 text-white border border-white/30 rounded-full px-3.5 py-1.5):
                "Mobile (< 1024px)" [lg:hidden] / "Desktop (>= 1024px)" [hidden lg:inline-flex]
    </header>

    <main class="max-w-6xl mx-auto px-4 py-6 lg:px-8 lg:py-10 space-y-8">
      ├── Section 1: Brand & Surface Color Swatches
      │   └── grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-4
      │       Each swatch card: bg-surface-card rounded-[var(--radius-card)] border border-black/10 p-3 shadow-card
      │       (Color block h-14 rounded-lg + token name + hex code)
      ├── Section 2: Semantic Pill Showcase (from Views/Styles/PlaceDetailsStyles.xaml)
      │   └── bg-cream-card border-[1.5px] border-cream-border rounded-[var(--radius-card)] p-5 lg:p-6
      │       ├── Budget Pills (.pill-price-low, .pill-price-mid, .pill-price-high) bound to PlaceConstants.Budgets
      │       ├── Venue Pills (.pill-env) bound to PlaceConstants.VenueTypes
      │       ├── Category/Amenity/Payment sample pills (.pill-amenity, .pill-payment)
      └── Section 3: Typography & Interactive Controls Specimen
          └── bg-surface-card border border-black/10 rounded-[var(--radius-card)] p-5 lg:p-6 space-y-5
              ├── Display H1/H2/H3 (Plus Jakarta Sans) & Body/Caption (Inter) samples
              └── Interactive Buttons (all min-h-[44px], cursor-pointer, focus-visible ring):
                  ├── Primary Maroon ("Explore Map", bg-pup-maroon hover:bg-pup-maroon-bright active:bg-pup-maroon-dark text-white)
                  ├── Admin Gold CTA ("+ Add New Place", bg-pup-gold-warm hover:brightness-95 text-ink-primary font-bold)
                  ├── Secondary Outline ("View Details", border border-cream-border bg-cream-card hover:bg-white text-ink-primary)
                  └── Disabled Specimen (disabled, opacity-50 cursor-not-allowed)
    </main>
  </div>
  ```
- **Interactive, Loading & Error States:**
  - **WASM Loading (`#app`):** Centered card on `#F4F4F4` canvas with PUP Maroon accent ring/spinner and `"Loading Iskolar's Saan Tayo?..."`.
  - **Unhandled Error (`#blazor-error-ui`):** Fixed bottom banner with high-contrast maroon/dark surface, hidden by default (`display: none`), shown only by Blazor runtime on unhandled exception.
  - **Buttons:** Distinct hover, active/pressed, disabled (`opacity-50 cursor-not-allowed`), and `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-pup-gold focus-visible:ring-offset-2` states.
- **Accessibility & Keyboard Flow:**
  - Semantic landmarks: `<header>`, `<main>`, and `<section aria-labelledby="...">` for each showcase block.
  - All color pairings meet WCAG 2.2 AA contrast (`#FFFFFF` on `#8B0000`, `#1F2937` on `#FFD700`/`#F4B400`/`#FFF7ED`/`#FFFFFF`, `#222222` on all 6 semantic pills).
  - Keyboard tab order flows top-to-bottom through interactive buttons in Section 3 with visible gold focus rings.

## 5. Acceptance Criteria (Definition of Done)
- [ ] `dotnet restore IskolarsSaanTayo.slnx` succeeds with exit code `0`.
- [ ] `dotnet build IskolarsSaanTayo.slnx` and `dotnet build IskolarsSaanTayo.slnx -c Release` pass with 0 errors and 0 warnings (WPF + Core + Web + Tests).
- [ ] `dotnet test IskolarsSaanTayo.slnx` passes with exit code `0` (all existing tests pass, 0 failed, 0 skipped).
- [ ] `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist` succeeds with 0 errors and 0 warnings, and produces `dist/wwwroot/css/app.min.css` (non-empty, containing `--color-pup-maroon` and `.pill-price-low`) and `dist/wwwroot/_framework/`.
- [ ] Remove any temporary `dist/` folder after verifying publish; `git status` confirms `node_modules/`, `dist/`, and `IskolarsSaanTayo.Web/wwwroot/css/app.min.css` are ignored.
- [ ] Verified in browser at Desktop (`1440x900`) and Mobile (`390x844`): PUP Maroon gradient hero, Core verification badge, responsive breakpoint badge, color swatches, all 6 semantic pill styles, `Plus Jakarta Sans` + `Inter` typography, and interactive button states render cleanly with 0 browser console errors.
- [ ] Only files listed in Section 2 (Allowed File Scope) are created or modified.

#### Assumptions & Open Questions
- Node.js (`v22.23.3`) and npm (`10.9.9`) are available in the local dev environment and will also be available in Vercel build environments (`FEAT-011`).
- No Supabase or Google Maps runtime calls are made in `FEAT-003`; `wwwroot/appsettings.json` holds empty placeholder keys only until `FEAT-005` and `FEAT-007`.
