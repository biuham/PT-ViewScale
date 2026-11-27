# PT ViewScale 2.0 — Obsidian Edition Implementation Report

- **Branch**: `feat/obsidian-ui-redesign` (branched off `main` `4675654`; `main` untouched, official version kept at `1.1.0`, `web/` untouched)
- **Date**: 2026-11-27
- **Framework**: .NET 10 LTS WPF (`net10.0-windows`, x64, zero new third-party dependencies)

## Summary of Changes

### 1. Obsidian Design System & Reusable Components (`Themes/`, `UI/`)
- `src/PTViewScale/Themes/ObsidianTokens.xaml` — Synchronized Obsidian color palette (`#0D1014` / `#0C0E11` canvas, `#15191F` / `#171B22` surface, `#1B2028` elevated, `#253649` active tint, `#7594B7` active border, `#A8C5E5` ice blue accent, `#F4F4F5` white primary CTA), typography scale, spacing, and corner radii.
- `src/PTViewScale/Themes/ObsidianControls.xaml` — Reusable WPF styles (`ObsidianPrimaryButton`, `ObsidianSecondaryButton`, `ObsidianIconButton`, `ObsidianSegmentedTab`, `ObsidianTextBox`, dark-popup `ObsidianComboBox`, pill `ObsidianToggleSwitch`, `ObsidianCard`, `ObsidianKeycap`).
- `src/PTViewScale/UI/WindowPlacementHelper.cs` — Per-monitor DPI (`GetDpiForMonitor`) work-area clamping, persisted window size/position (`%LOCALAPPDATA%\PTViewScale\window-placement.json`), and Windows 11 dark titlebar + rounded corners (`DwmSetWindowAttribute`).
- `src/PTViewScale/UI/ObsidianConfirmDialog.xaml` + `.xaml.cs` — Redesigned 15-second safety rollback confirmation dialog with circular SVG/Arc countdown, monospace display transition summary, VI/EN localization, and automatic revert on timeout.
- `src/PTViewScale/UI/SettingsPanel.xaml` + `.xaml.cs` — Standalone reusable Obsidian Settings UserControl with VI/EN localization.

### 2. MainWindow 2-Column Responsive Redesign (`MainWindow.xaml`, `MainWindow.xaml.cs`, `MainWindow.V11.cs`, `Localization.cs`)
- **Shell**: Resizable `880×680 DIP` default (`Min 640×580`), dark title bar, header with `PT ViewScale`, `Obsidian Edition` pill, `v1.1.0` badge, `Your screen. Your rules. 視野を広げる。`, `VI | EN` switch, and in-window Settings toggle.
- **Navigation**: Unified segmented tab bar (`Play Together` · `Valorant` · `Game khác`) with soft `#253649` active fill and `#7594B7` border (zero neon/glow).
- **Tab 1 — Play Together**: 2-column responsive layout (auto-collapses to 1 column `< 760 DIP`), large numeric Width × Height inputs, dynamic quick presets (`64:9`, `16:3`, `32:9`), saved custom presets, live viewport preview with **Visual / Technical** toggle, and 3 bottom metric cards.
- **Tab 2 — Valorant**: Monitor selector + rescan, Native → Target resolution + real Refresh Rate dropdown, GPU Scaling Assistant, auto-restore toggle, and 3-stage comparison preview (`Native display` → `Target resolution` → `True Stretched`) honestly distinguishing Windows Display Mode from GPU driver scaling.
- **Tab 3 — Game khác (Custom Game)**: Running game windows selector + rescan, Admin/UIPI warning banner, mode switch (`Khung không viền` vs `Đổi độ phân giải + Hz`), live preview + 4 metric tiles, and clean Empty State when no game window is detected.
- **Fixed Bottom Action Bar**: Live status indicator, monospaced hotkey hint (`Ctrl+Alt+Z / Ctrl+Alt+R`), graphite Restore button, and high-contrast white Apply button.
- **Settings View**: Full in-window Settings view (Minimize to tray, Start with Windows, Smooth transitions toggle, Global Hotkeys, Check for Updates, Export Diagnostics, About & Safety).

### 3. Captured Screenshots (`docs/ui-redesign/screenshots/`)
- `play-together.png` (880×680)
- `valorant.png` (880×680)
- `custom-game.png` (880×680)
- `settings.png` (880×680)
- `confirmation-dialog.png` (440×496)
- Baseline v1.1.0 captures preserved in `docs/ui-redesign/screenshots/baseline/`.

## Scope & Safety Boundaries Preserved
- Strictly Windows Display/Window APIs (`SetWindowPos`, `ChangeDisplaySettingsEx`, `DwmSetWindowAttribute`, `GetDpiForMonitor`).
- Zero DLL injection, memory/file edits, `CDS_UPDATEREGISTRY`, or anti-cheat bypass.
- All v1.1.0 business logic preserved (watchdog, 15s rollback, mutual exclusion, crash/emergency restore, custom presets, hotkeys, tray, startup, update check, diagnostic export, VI/EN localization).
