# PT ViewScale — Obsidian Refined Design System

Defined in `src/PTViewScale/Themes/ObsidianTokens.xaml` and `src/PTViewScale/Themes/ObsidianControls.xaml`.

## Color Palette (Obsidian Refined)

| Token / Role | Hex | Usage |
|---|---|---|
| Window Background | `#0C0E11` | Base canvas |
| Card / Elevated Surface | `#12151A` | Primary panels, header, footer |
| Input / Well Surface | `#101318` | Text inputs, preview stage well |
| Active Nav / Highlight | `#1F2D3D` / `#233345` | Active tab, selected preset, toast |
| Subtle Border / Divider | `#222933` / `#242B35` | Card borders, flat setting row dividers |
| Accent Ice Blue | `#A8C5E5` | Brand accent, active ratio, italic edition |
| Accent Border | `#7594B7` | Focus/active outlines |
| Primary Text | `#F4F4F5` | Headings, values, primary labels |
| Secondary Text | `#949CAD` / `#A0AABA` | Descriptions, metadata, subtitles |
| Muted Text | `#788596` | Footer, subtle Japanese tagline |
| Safe / Ready Accent | `#5EEAD4` | Safety badge, Full Panel stretch highlight |
| Warning Accent | `#F5B971` | GPU driver action hint, hotkey conflict |

## Typography

- **Primary UI Font:** `Segoe UI` (full Vietnamese diacritic support).
- **Numeric / Resolution Values:** `Typography.NumeralAlignment="Tabular"` (`Consolas` for resolution/ratio readouts).
- **Brand Edition Accent:** `Georgia` Italic (`20` DIP `#A8C5E5`) on About page only.
- **Scale:**
  - App Title: `22` DIP Bold (Header) / `28` DIP Bold (About)
  - Section Title: `20–22` DIP SemiBold
  - Primary Numeric Inputs: `28` DIP Bold
  - Body / Setting Label: `13–13.5` DIP
  - Caption / Hint: `11–12` DIP

## Layout & Spacing

- **Default Window:** `880 × 680` DIP (`MinWidth="640"`, `MinHeight="560"`).
- **Responsive Breakpoint:** `< 720` DIP stacks 2-column layouts cleanly into 1 column.
- **Settings View:** `196` DIP left sidebar + `16` DIP gap + flat right content column (`12` DIP vertical row padding, `1` DIP `#222933` bottom divider).
- **Motion:** 150ms EaseOut opacity fade on view switch when enabled; zero continuous idle animations (`0.05%` idle CPU).
