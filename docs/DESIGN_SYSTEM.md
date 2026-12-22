# Iskolar's Saan Tayo? — Design System

Canonical visual tokens, typography, semantic pill styles, responsive breakpoints, and accessibility standards shared across the **WPF Desktop** (`Views/Styles/PlaceDetailsStyles.xaml`, `Views/Dashboard/*.xaml`) and **Blazor WebAssembly** (`IskolarsSaanTayo.Web/Styles/app.css`) applications.

---

## 1. Color Palette Tokens

### Brand & Accent Tokens

| Token (CSS `@theme`) | Hex | WPF Reference | Usage |
| :--- | :--- | :--- | :--- |
| `--color-pup-maroon` | `#8B0000` | `DashboardView.xaml`, `AdminPanelView.xaml`, `ProfileView.xaml` | Top navigation bar, primary brand surfaces, primary CTA buttons |
| `--color-pup-maroon-bright` | `#B11212` | `RankingsView.xaml` header gradient | Hero gradients, primary hover states |
| `--color-pup-maroon-dark` | `#660000` | — (web active/pressed state) | Active/pressed primary button state |
| `--color-pup-gold` | `#FFD700` | `DashboardView.xaml` (`UserInfoBox`), `RankingsView.xaml` | User identity pill, 1st-place border, keyboard focus rings |
| `--color-pup-gold-warm` | `#F4B400` | `AdminPanelView.xaml` (`AddPlaceButton`) | Admin primary CTA button |
| `--color-pup-gold-champion` | `#F7B500` | `RankingsView.xaml` (`1ST PLACE` badge) | Rankings champion badge |

### Surface & Ink Tokens

| Token (CSS `@theme`) | Hex | WPF Reference | Usage |
| :--- | :--- | :--- | :--- |
| `--color-cream-card` | `#FFF7ED` | `PlaceDetailsView.xaml` | Place details & showcase card surface |
| `--color-cream-border` | `#FFCCCC` | `PlaceDetailsView.xaml`, `RankingsView.xaml` | Card & section borders |
| `--color-canvas` | `#F4F4F4` | `AccountSelectView.xaml` | Page canvas background |
| `--color-surface-muted` | `#F2F2F2` | `DashboardView.xaml` navigation bar | Secondary navigation bar & subtle wells |
| `--color-surface-card` | `#FFFFFF` | `DashboardView.xaml` (`AdminOverlay`), `AdminPanelView.xaml` | Elevated cards, modals, drawers |
| `--color-ink-primary` | `#1F2937` | — | Default body & heading text |
| `--color-ink-secondary` | `#555555` | `AccountSelectView.xaml` | Subtitles & supporting copy |
| `--color-ink-muted` | `#666666` | `PlaceDetailsView.xaml`, `RankingsView.xaml` | Metadata, review counts, captions |

### Feedback & Status Tokens

| Token (CSS `@theme`) | Hex | WPF Reference | Usage |
| :--- | :--- | :--- | :--- |
| `--color-success` | `#2E7D32` | `ProfileView.xaml` (`ToastBanner`) | Positive toast & validation pass |
| `--color-success-bg` | `#E8F7EC` | `PlaceDetailsView.xaml` (`AlreadyRatedBox`) | Positive confirmation surface |
| `--color-rating-star` | `#FBC02D` | `PlaceDetailsView.xaml` (`RatingBar`) | Star rating display |
| `--color-save-star` | `#F59E0B` | `PlaceDetailsView.xaml` (`SavePlaceButton`) | Bookmark toggle icon |
| `--color-rank-silver` | `#B0B7C3` | `RankingsView.xaml` (`SecondPlaceBox`) | 2nd-place podium border & badge |
| `--color-danger` | `#B91C1C` | — (web form validation & error text) | Inline validation errors & auth failure banners |
| `--color-danger-bg` | `#FEF2F2` | — (web error banner surface) | Error alert background |
| `--color-warning` | `#92400E` | — (web warning text) | Configuration / non-blocking warning text |
| `--color-warning-bg` | `#FFFBEB` | — (web warning banner surface) | Warning alert background |

---

## 2. Semantic Pill Styles

Mapped 1:1 from `Views/Styles/PlaceDetailsStyles.xaml` (`CategoryPillBorder` / `CategoryPillText` with `Padding="10,4"`, `CornerRadius="12"`, `BorderThickness="1"`, `FontSize="11"`, `Foreground="#222222"`).

| WPF Style Key | Web Utility Class | Background | Border | Ink (`--color-pill-ink`) | Meaning |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `PriceLowPill` | `.pill-price-low` | `#E8F5E9` | `#43A047` | `#222222` | Budget: `Petsa de Peligro (₱1–100)` |
| `PriceMidPill` | `.pill-price-mid` | `#FFFDE7` | `#FBC02D` | `#222222` | Budget: `Sakto Lang (₱100–150)` |
| `PriceHighPill` | `.pill-price-high` | `#FCE4EC` | `#EC407A` | `#222222` | Budget: `Treat Yourself (₱150+)` |
| `AmenityPill` | `.pill-amenity` | `#E3F2FD` | `#1E88E5` | `#222222` | Amenities (WiFi, Charging) |
| `PaymentPill` | `.pill-payment` | `#EDE7F6` | `#5E35B1` | `#222222` | Payment methods (Cash, Online) |
| `EnvironmentPill` | `.pill-env` | `#FFF3E0` | `#FB8C00` | `#222222` | Venue type (`Air-Conditioned`, `Open Air`) |

---

## 3. Typography

- **Display / Headings (`--font-display`):** `"Plus Jakarta Sans", ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif` (weights `600`, `700`, `800`).
- **Body / UI (`--font-sans`):** `"Inter", ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif` (weights `400`, `500`, `600`).
- **Web Loading:** Loaded in `IskolarsSaanTayo.Web/wwwroot/index.html` via Google Fonts (`preconnect` to `fonts.googleapis.com` and `fonts.gstatic.com`, `display=swap`).

---

## 4. Radii, Spacing & Elevation

- `--radius-card`: `0.875rem` (`14px`) — matches `CornerRadius="14"` in `PlaceDetailsView.xaml` and `RankingsView.xaml`.
- `--radius-pill`: `0.75rem` (`12px`) — matches `CornerRadius="12"` in `PlaceDetailsStyles.xaml`.
- `--radius-badge`: `9999px` — full pill/circle badges (`UserInfoBox`, avatars).
- `--shadow-card`: `0 2px 10px rgba(0, 0, 0, 0.06)` — subtle card elevation.
- `--shadow-overlay`: `0 10px 25px rgba(0, 0, 0, 0.20)` — modals and drawers (aligned with `AdminOverlay` drop shadow).

---

## 5. Responsive Breakpoints & Touch Targets

- **Mobile (`< 1024px`, default through `md`):** Single-column flows, compact headers, minimum `44px` (`min-h-[44px]`) touch targets for interactive buttons and chips.
- **Desktop (`>= 1024px`, `lg:` and above):** Multi-column grids, wide editorial containers, side-by-side panels and drawers.

---

## 6. Accessibility Baseline (WCAG 2.2 AA)

- **Contrast:**
  - `#FFFFFF` text on `#8B0000` (`--color-pup-maroon`) and `#B11212` (`--color-pup-maroon-bright`) meets AA.
  - `#1F2937` (`--color-ink-primary`) on `#FFD700` (`--color-pup-gold`), `#F4B400` (`--color-pup-gold-warm`), `#FFF7ED` (`--color-cream-card`), and `#FFFFFF` meets AA.
  - `#222222` (`--color-pill-ink`) on all 6 semantic pill backgrounds meets AA.
  - `#B91C1C` (`--color-danger`) on `#FEF2F2` (`--color-danger-bg`) and `#92400E` (`--color-warning`) on `#FFFBEB` (`--color-warning-bg`) meet AA.
- **Focus Visibility:** All interactive controls must include a visible focus ring: `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-pup-gold focus-visible:ring-offset-2`.
- **Landmarks & Semantics:** Use semantic `<header>`, `<main>`, and `<section aria-labelledby="...">` landmarks, plus `cursor-pointer` on clickable buttons.
