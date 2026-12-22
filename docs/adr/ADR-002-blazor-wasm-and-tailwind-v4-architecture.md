---
status: active
project: IskolarsSaanTayo
updated: 2026-12-22
---

# ADR-002: Blazor WebAssembly Standalone App & Tailwind CSS v4 MSBuild Integration

## Context
Following [ADR-001](ADR-001-extract-core-domain-library.md), `IskolarsSaanTayo.Core` (`net10.0`) holds the shared domain models, validators, and PUP campus constants. To deliver a responsive web companion (`IskolarsSaanTayo.Web`) alongside the existing Windows-only WPF desktop app without running a custom backend server or duplicating domain logic, we needed a client-side web host, a single-source visual token system aligned with the WPF palette, and a reliable build pipeline that works both locally and on static hosting (Vercel).

## Decision
- **Host:** Scaffold `IskolarsSaanTayo.Web` as a `.NET 10` Blazor WebAssembly Standalone App (`Microsoft.NET.Sdk.BlazorWebAssembly`, `net10.0`) referencing `IskolarsSaanTayo.Core` directly, wired into `IskolarsSaanTayo.slnx`, and excluded from the root WPF project's compile globs (`<DefaultItemExcludes>` in `IskolarsSaanTayo.csproj`).
- **Design System & Styling:** Canonicalize the shared PUP palette, typography (`Plus Jakarta Sans` + `Inter`), radii, elevation, and 6 semantic pill classes in [`docs/DESIGN_SYSTEM.md`](../DESIGN_SYSTEM.md), and implement them via Tailwind CSS v4 (`@tailwindcss/cli`) in `IskolarsSaanTayo.Web/Styles/app.css` using CSS-first `@theme`, `@layer base`, and `@layer components` (omitting Bootstrap and default Blazor template pages).
- **MSBuild Integration & Clean-Tree Publish:** Run a `BuildTailwindCss` MSBuild target (`BeforeTargets="BeforeBuild;AssignTargetPaths"`, skippable with `-p:SkipTailwindBuild=true`) that conditionally installs `node_modules` when absent and compiles minified `wwwroot/css/app.min.css`. Keep `wwwroot/css/app.min.css` gitignored and register it via a conditional `<Content Include="wwwroot\css\app.min.css" Condition="!Exists(...)" />` item so clean-tree `dotnet publish` includes the generated CSS without duplicating static web assets on incremental builds.

## Consequences
- **Benefits:** Shared C# validation/constants run natively in the browser via WASM; static `dist/wwwroot/` publish output deploys cleanly to Vercel without a .NET server runtime; zero Bootstrap bloat; visual parity between WPF and Web is governed by one canonical design spec.
- **Constraints / Trade-offs:** Local builds and CI/Vercel pipelines require Node.js/npm alongside the .NET 10 SDK (unless `SkipTailwindBuild=true` is explicitly passed). First-load WASM payload is larger than a minimal JS SPA; AOT/trimming tuning is deferred to the deployment spec (`FEAT-011`).
