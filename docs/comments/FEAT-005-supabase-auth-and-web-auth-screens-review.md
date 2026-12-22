# Review Log: [FEAT-005] Supabase Auth Service & Responsive Web Auth Screens

## Round 1 (2026-12-22)

- **Verdict:** `CHANGES REQUESTED`
- **Branch / Commit Audited:** `feat/supabase-auth-and-web-auth-screens` (`6c3392f`, 22 files changed — all within Section 2 Allowed File Scope).

### Verification Gates
- `dotnet restore IskolarsSaanTayo.slnx` — Passed (exit code `0`)
- `dotnet build IskolarsSaanTayo.slnx --no-restore` (Debug) — Passed (`0 Warning(s)`, `0 Error(s)`)
- `dotnet build IskolarsSaanTayo.slnx -c Release --no-restore` (Release) — Passed (`0 Warning(s)`, `0 Error(s)`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — Passed (`146 passed, 0 failed, 0 skipped`)
- `dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o <scratch>/dist` — Passed (`0 Warning(s)`, `0 Error(s)`)
- Secret scan (`Select-String` for `ISKOLAR` in `IskolarsSaanTayo.Web/`) — Passed (`0` matches)
- Targeted Browser UI Gate (Playwright at Desktop `1440x900` and Mobile `390x844` across `/`, `/auth`, `/auth/user`, `/auth/admin`) — Passed (`0` console errors, `0` warnings, `0` horizontal overflow; unconfigured banners, inline validation errors, responsive split/compact headers, and absence of "Forgot Password?" verified)

### Findings

#### Major
1. `[Confirmed]` `IskolarsSaanTayo.Web/Pages/Auth/UserAuthPage.razor:19-38` — Inactive `role="tab"` button sets `tabindex="-1"` without `@onkeydown` (`ArrowLeft`/`ArrowRight`/`Home`/`End`) handling on the `role="tablist"` or tab buttons. Keyboard-only users pressing `Tab` skip the inactive tab completely and cannot reach the Sign Up (or Log In) tab.
   - **Fix:** Either implement WAI-ARIA roving tabindex with `@onkeydown` (`ArrowLeft`/`ArrowRight`/`Home`/`End`) + `ElementReference.FocusAsync()`, or remove `tabindex="@(...)"` so both tab buttons remain naturally focusable via `Tab`.

#### Minor
1. `[Confirmed]` `IskolarsSaanTayo.Web/Layout/AuthLayout.razor:41-45` — Auth content container uses `<div>` instead of `<main>`, leaving `/auth`, `/auth/user`, and `/auth/admin` without a `<main>` landmark (`docs/DESIGN_SYSTEM.md` requires semantic `<header>`, `<main>`, and `<section aria-labelledby="...">` landmarks).
   - **Fix:** Replace the outer `<div>` at line 41 with `<main>`.

#### Informational
1. `[Confirmed]` `IskolarsSaanTayo.Web/Layout/MainLayout.razor:19,66-76` — Signed-in identity pill renders `username` without a leading `@` (spec Section 3 mentions `@username`). Optional cosmetic polish.

### Approved Scope Expansions
None (both fixes are already within Section 2 Allowed File Scope).

### OpenCode Remediation Checklist
1. In `IskolarsSaanTayo.Web/Pages/Auth/UserAuthPage.razor`, make the Log In / Sign Up tabs fully keyboard-accessible (either add `ArrowLeft`/`ArrowRight`/`Home`/`End` `@onkeydown` handling with focus transfer, or remove `tabindex="-1"` so both tabs are reachable via `Tab`).
2. In `IskolarsSaanTayo.Web/Layout/AuthLayout.razor`, change the auth card container wrapper `<div>` (line 41) to `<main>`.
3. Re-run `dotnet build IskolarsSaanTayo.slnx`, `dotnet build IskolarsSaanTayo.slnx -c Release`, and `dotnet test IskolarsSaanTayo.slnx` and verify 0 warnings, 0 errors, and all tests passing.


## Round 2 (2026-12-22)

- **Verdict:** `PASS`
- **Branch / Scope Audited:** `feat/supabase-auth-and-web-auth-screens` (`6c3392f` + uncommitted fixes in `IskolarsSaanTayo.Web/Layout/AuthLayout.razor` and `IskolarsSaanTayo.Web/Pages/Auth/UserAuthPage.razor` — all code changes within Section 2 Allowed File Scope).

### Verification Gates
- `dotnet build IskolarsSaanTayo.slnx` (Debug) — Passed (`0 Warning(s)`, `0 Error(s)`)
- `dotnet build IskolarsSaanTayo.slnx -c Release` (Release) — Passed (`0 Warning(s)`, `0 Error(s)`)
- `dotnet test IskolarsSaanTayo.slnx --no-build` — Passed (`146 passed, 0 failed, 0 skipped`)
- Case-sensitive secret scan (`ISKOLAR` across `IskolarsSaanTayo.Web/` excluding `bin/`, `obj/`, `node_modules/`) — Passed (`0` matches)
- Targeted Browser UI Gate — Inherited from Round 1 (`PASS`); Round 2 diffs are strictly semantic `<main>` landmark wrapping and WAI-ARIA `ArrowLeft`/`ArrowRight`/`Home`/`End` keyboard focus transfer on the tablist.

### Reconciliation of Prior Findings
1. **Major #1 — `RESOLVED`** (`IskolarsSaanTayo.Web/Pages/Auth/UserAuthPage.razor:17-42,66-67,91-120`): Added `@ref` references and `HandleTabKeyDown` implementing WAI-ARIA roving tabindex (`ArrowLeft`, `ArrowRight`, `Home`, `End`) with `ElementReference.FocusAsync()`.
2. **Minor #1 — `RESOLVED`** (`IskolarsSaanTayo.Web/Layout/AuthLayout.razor:41-45`): Replaced outer `<div>` with `<main>`, providing the required `<main>` landmark across `/auth`, `/auth/user`, and `/auth/admin`.
3. **Informational #1 — `STILL OPEN (Optional)`** (`IskolarsSaanTayo.Web/Layout/MainLayout.razor:19,66-76`): Identity pill omits leading `@` before `username`. Non-blocking cosmetic item.

### New Findings
None.

### Hygiene Note
- Untracked local file `IskolarsSaanTayo.Web/wwwroot/appsettings.Development.json` is present in the working tree; keep it excluded from git staging/commits so local environment config is not committed.

### Approved Scope Expansions
None.
