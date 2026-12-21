---
name: add-wpf-control
description: Scaffolds a reusable WPF UserControl (e.g., card or list item) or ResourceDictionary style in Views/Styles/ for IskolarsSaanTayo. Use when creating shared UI controls or reusable XAML styles.
---

# Add WPF Control

Create reusable WPF UI controls and style dictionaries in `IskolarsSaanTayo`. Read `AGENTS.md` for build/run commands and stay within the active spec's **Allowed File Scope** in `docs/specs/`.

## Patterns in This Repo

- **Reusable item/card controls:** Place under `Views/Dashboard/` (or `Views/Controls/` if specified by the spec), following `AdminPlaceCardView` and `RankItemView`.
- **Shared styles & brushes:** Place `ResourceDictionary` files under `Views/Styles/` (following `Views/Styles/PlaceDetailsStyles.xaml`) and merge them in `App.xaml` under `<Application.Resources><ResourceDictionary.MergedDictionaries>`.

## Authoring Rules

1. **Bindable API:** Expose clean `DependencyProperty` definitions or explicit `SetData(...)` / event callbacks (e.g., `Action` / `EventHandler`) so parent views stay decoupled from internal XAML element names.
2. **Theme & Resource Hygiene:** Reference shared `StaticResource` / `DynamicResource` styles and brushes from `App.xaml` / `Views/Styles/` instead of duplicating inline colors, fonts, or corner radii.
3. **Accessibility:**
   - Set `AutomationProperties.Name` on icon-only buttons and non-text interactive elements.
   - Keep focus visuals intact (`FocusVisualStyle`) and ensure interactive elements are keyboard-reachable.
4. **No Memory Leaks:** Detach any external event handlers (`PlaceDataNotifier`, timers) in `Unloaded`.

## Verification

- Run the build command from `AGENTS.md` (`dotnet build IskolarsSaanTayo.slnx`) and confirm 0 errors and 0 warnings.
