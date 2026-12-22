---
status: active
project: IskolarsSaanTayo
updated: 2026-12-22
---

# ADR-005: Vercel Static Blazor WASM Deployment & Build-Time Config Injection

## Context
`IskolarsSaanTayo.Web` is a .NET 10 Blazor WebAssembly Standalone app styled with Tailwind CSS v4. Vercel's Linux build containers do not pre-install the .NET 10 SDK, and Blazor WebAssembly loads its runtime configuration from static `wwwroot/appsettings.json` in the browser. We need a reproducible Vercel deployment pipeline and CI check that never commits real credentials or exposes `SUPABASE_SERVICE_ROLE_KEY`.

## Decision
1. **Self-Bootstrapping Build Script (`scripts/vercel-build.sh`):** Configure `vercel.json` to run `bash scripts/vercel-build.sh` and publish `dist/wwwroot`. The script installs the `.NET 10` SDK via `dot.net/v1/dotnet-install.sh` when missing, builds Tailwind CSS v4 deterministically (`npm ci` + `npm run css:build`), and runs `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist -p:SkipTailwindBuild=true` to avoid a duplicate CSS pass. Enforce strict LF line endings via `.gitattributes` (`*.sh text eol=lf`).
2. **Build-Time `dist/wwwroot/appsettings.json` Injection Only:** Write `dist/wwwroot/appsettings.json` via Node.js (`JSON.stringify`) from `SUPABASE_URL`, `SUPABASE_ANON_KEY`, `GOOGLE_MAPS_API_KEY`, and `GOOGLE_MAPS_MAP_ID`, leaving tracked `IskolarsSaanTayo.Web/wwwroot/appsettings.json` as an empty placeholder. Delete `dist/wwwroot/appsettings.json.br` and `.gz` after overwriting so servers never serve stale pre-compressed copies of the empty placeholder. Fail fast on Vercel (`VERCEL=1`) if Supabase public vars are missing, and forbid any reference to `SUPABASE_SERVICE_ROLE_KEY`.
3. **SPA Routing, Security Headers & Dual-OS CI:** Configure `vercel.json` with an SPA fallback rewrite excluding `_framework/` (`/((?!_framework/).*)` -> `/index.html`), global security headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy`), and `no-cache` headers for `/appsettings.json` and `/index.html`. Verify both the Windows solution (`build` + `test`) and the Linux `vercel-build.sh` publish flow in `.github/workflows/ci.yml`, backed by static xUnit checks in `IskolarsSaanTayo.Tests/Web/DeploymentConfigTests.cs`.

## Consequences
- **Pros:** Zero-server static hosting on Vercel with clean client-side routing, immediate config updates on redeploy, no secrets in Git, and Linux CI parity with Vercel builds.
- **Trade-offs:** Cold Vercel builds pay the `.NET 10` SDK download time when not cached; updating `appsettings.json` values requires triggering a Vercel redeploy.
- **References:** [FEAT-011 Spec](../specs/FEAT-011-vercel-deployment-and-ci-pipeline.md), [FEAT-011 Review Log](../comments/FEAT-011-vercel-deployment-and-ci-pipeline-review.md), [ADR-002](ADR-002-blazor-wasm-and-tailwind-v4-architecture.md).
