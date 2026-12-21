---
name: add-wpf-view
description: Scaffolds a new WPF UserControl screen in Views/Auth/ or Views/Dashboard/ for IskolarsSaanTayo, wired into MainWindow or DashboardView navigation with shared styles and accessibility metadata. Use when adding a new screen or page.
---

# Add WPF View

Create a new WPF `UserControl` screen in `IskolarsSaanTayo`. Read `AGENTS.md` for build/run commands and stay within the active spec's **Allowed File Scope** in `docs/specs/`.

## Placement & Wiring

- **Auth screens:** `Views/Auth/<Name>View.xaml(.cs)` (namespace `IskolarsSaanTayo.Views.Auth`), navigated via `MainWindow.Instance?.NavigateTo(new <Name>View())`. Call `MainWindow.Instance?.SetAuthWindowSize()` when returning to auth dimensions (`420x720`).
- **Dashboard screens:** `Views/Dashboard/<Name>View.xaml(.cs)` (namespace `IskolarsSaanTayo.Views.Dashboard`), hosted inside `DashboardView` (`MainWindow.Instance?.SetDashboardWindowSize()`).
- **Admin-scoped views:** Implement `IAdminAware` (`IskolarsSaanTayo.UI.IAdminAware`) and `SetAdmin(Admin admin)` when the view requires the signed-in `Admin` context.

## XAML & Code-Behind Rules

1. **Shared Styles First:** Reuse `ResourceDictionary` styles and brushes registered in `App.xaml` (`Views/Styles/`). Avoid scattering raw inline hex colors when a shared resource exists or belongs in `Views/Styles/`.
2. **Accessibility & Keyboard Support:**
   - Set `AutomationProperties.Name` on icon-only buttons and custom interactive controls.
   - Ensure logical `TabIndex` / keyboard focus order and `IsTabStop` hygiene.
   - Use `Cursor="Hand"` on clickable interactive elements where appropriate.
3. **Explicit UI States:** Handle loading, empty, and error states cleanly (use `Toast` from `IskolarsSaanTayo.UI` for transient user feedback rather than silent catches).
4. **Lifecycle Hygiene:** Unsubscribe from `PlaceDataNotifier` or other static/shared events on `Unloaded` so closed views do not leak memory.

## Verification

- Run the build command from `AGENTS.md` (`dotnet build IskolarsSaanTayo.slnx`) and confirm 0 errors and 0 warnings.
