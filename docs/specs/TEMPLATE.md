<!-- Filename: docs/specs/<TYPE>-<NNN>-<short-description>.md (TYPE = FEAT | BUG | DOCS; NNN = next 3-digit sequence; lowercase kebab-case) -->
# Spec: [TYPE-NNN] [Feature / Bugfix / Docs Title]
- **Status:** Draft | Ready for OpenCode | In Review | Done
- **Branch:** `feat/[short-description]` | `fix/[short-description]` | `docs/[short-description]`

## 1. Objective
[1–3 sentences describing the exact user-facing or system outcome.]

## 2. Allowed File Scope
- `path/to/file1.cs` (modify)
- `path/to/file2.xaml` (modify)

## 3. Technical Requirements & Edge Cases
- [ ] Requirement 1
- [ ] Requirement 2
- [ ] Edge case handling

## 4. UI & UX Specification *(Optional — Required for UI-Facing Specs via `ui-ux-designer`)*
- **Host & Dimensions:** [e.g., `DashboardView` `ContentPane`, `AdminOverlay` (`MaxWidth="1000"`), Auth `420x720`, or `pup_map.html`]
- **Layout Wireframe:** [ASCII layout tree or link to `docs/specs/<TYPE>-<NNN>-<short-description>-ui.md` with container hierarchy, margins, and spacing]
- **Shared Styles & Tokens (`Views/Styles/`):** [Existing or new `ResourceDictionary` keys, colors, typography, radii]
- **Interactive, Empty & Error States:** [Default, hover, selected, disabled, loading, empty state, validation/`Toast` feedback]
- **Accessibility & Keyboard Flow:** [`AutomationProperties.Name`, `TabIndex`, `Cursor="Hand"`, contrast]

## 5. Acceptance Criteria (Definition of Done)
- [ ] Build passes with 0 errors and 0 warnings (`dotnet build IskolarsSaanTayo.csproj`)
- [ ] All unit tests pass (`dotnet test` — when test project is present)
- [ ] Verified in app UI (for Antigravity verification step)
