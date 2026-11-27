# PT ViewScale — Obsidian Refined Design System

Reference specification for the Obsidian Release Candidate (`v1.1.0`), aligned across the WPF desktop application and the download website (`web/`).

## 1. Color Tokens (Obsidian Refined)

| Token | Hex | Usage |
|---|---|---|
| Background | `#0D1014` | Root window / page canvas |
| Header | `#11151B` | Top navigation / header bar |
| Surface | `#15191F` | Primary cards and panels |
| Surface Elevated | `#1B2028` | Elevated containers, dialogs, floating bar |
| Surface Hover | `#222A34` | Interactive hover state |
| Input Background | `#101419` | Numeric inputs, dropdowns, code boxes |
| Border | `#29313C` | Hairline dividers and card borders |
| Border Active | `#7594B7` | Focused inputs and active preset borders |
| Accent | `#A8C5E5` | Active indicators, viewport outline, technical highlights |
| Accent Surface | `#233345` | Active tab / preset pill fill |
| Primary Text | `#F4F4F5` | Headings, primary labels, numeric values |
| Secondary Text | `#A0AABA` | Descriptions, secondary metadata |
| Muted Text | `#788596` | Captions, hints, inactive labels |
| Primary Button | `#F4F4F5` | Primary CTA background (Apply / Download) |
| Primary Button Text | `#111419` | Primary CTA foreground |
| Success | `#75C9A3` | Active session / verified hash / confirmation |
| Warning | `#D6B378` | Rollback countdown / SmartScreen / caution |
| Error | `#E58A8A` | Validation error / hash mismatch / conflict |

**Rules:** No neon/RGB accents, no multi-color gradients, no color-only status indicators (always pair with icon or text).

## 2. Typography Scale

- **Primary UI:** `Geist` / `Segoe UI Variable` (with `Be Vietnam Pro` fallback for Vietnamese diacritics)
- **Technical / Tabular:** `Geist Mono` / `JetBrains Mono` (tabular numerals for resolutions, Hz, percentages, SHA-256)
- **Editorial Accent:** `Instrument Serif Italic` (About / Hero tagline only)

| Role | Target Size (DIP) |
|---|---|
| Product / Page Title | `22–26` |
| Section Title | `18–20` |
| Navigation / Body / Primary Button | `14–15` |
| Label | `12–14` |
| Secondary Text | `12–13` |
| Caption / Hotkey | `11–12` |
| Preset Ratio | `16–20` |
| Numeric Input | `28–32` |
| Preview Ratio | `32–44` |

## 3. Spacing, Radius & Component Sizing

- **Spacing scale (DIP):** `4`, `8`, `12`, `16`, `20`, `24`, `32`
- **Border radius (DIP):** Input `6–8`, Button `8`, Preset `8–10`, Panel `10–12`, Dialog `12–16`
- **Component heights (DIP):** Compact button `30–36`, Standard button `36–42`, Primary button `44–48`, Numeric input `48–56`, Navigation `44–48`, Setting row `56–72`

## 4. Iconography & Brand Identity

- Consistent single-weight outline icon set (no emoji as functional UI icons).
- Unified brand mark (`logo.svg` / app icon) across Header, About, Native Title Bar, EXE/Taskbar, System Tray, and Website.
- Semantic mapping: Play Together (`Gamepad`), Custom Game (`AppWindow`/`Grid`), Scan (`RefreshCw`), Apply (`Play`/`Check`), Restore (`RotateCcw`), Settings (`Settings`), Preset (`Bookmark`), Safety (`ShieldCheck`), Shortcut (`Keyboard`), Diagnostics (`Activity`/`FileText`), About (`Info`), Update (`Download`/`RefreshCw`).
