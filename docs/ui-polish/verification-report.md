# PT ViewScale — Obsidian Final Polish Verification Report

**Date:** 2026-11-27  
**Branch:** `feat/obsidian-final-polish`  
**Host Monitor:** `\\.\DISPLAY3` — `2560×1440 @ 144 Hz` (max stretched mode `1600×1200 @ 200 Hz`)

## 1. Build Verification

| Configuration | Command | Result |
|---|---|---|
| Debug | `dotnet build src/PTViewScale/PTViewScale.csproj -c Debug --nologo` | **PASS** (`0 Warning(s), 0 Error(s)`) |
| Release | `dotnet build src/PTViewScale/PTViewScale.csproj -c Release --nologo` | **PASS** (`0 Warning(s), 0 Error(s)`) |

## 2. Automated Test Suites

| Test Suite | Result | Key Assertions Verified |
|---|---|---|
| `tests/viewport-geometry-check.ps1` | **PASS** | `64:9` = 25%, `16:3` = 33.3%, `32:9` = 50%, `16:9` = 100%, invalid/zero input clamping |
| `tests/app-viewport-smoke.ps1` | **PASS (17/17)** | First-run `2560×360`, dynamic presets, `StartWithWindows` persistence, VI↔EN localization, hotkey capture & conflict warning, inline custom profiles, mock update check (`v1.2.0`), isolated `DiagnosticStatusText` export, Custom Game mode toggle, apply/restore on Win32 fixture, WM_HOTKEY, tray hide/reveal, forced UI kill independent watchdog rollback, `--tray` cold start |
| `tests/app-valorant-smoke.ps1` | **PASS (8/8)** | `ScanAllDisplays`, `--display-watchdog` fail-closed, dynamic Res→Hz (`1600×1200@200Hz`), 15s auto-revert rollback, Apply+Confirm+Restore, forced UI kill independent watchdog rollback, PrintWindow previews, auto-restore on Valorant exit |

## 3. Performance Metrics (Release Build)

- **Cold Startup to Interactive UI:** `1612 ms`
- **Working Set RAM (after 13 screen transitions + resize):** `174.5 MB` → `174.7 MB` after 10s idle (flat, no leak)
- **Idle CPU (10s window):** `0.05%` (zero background animation loops)

## 4. Visual Verification Screenshots (`docs/ui-polish/screenshots/`)

1. `01-play-together-64x9-vi.png` — True 25% height 64:9 preview, 28 DIP tabular inputs, 3 honest bottom metrics
2. `02-play-together-32x9-vi.png` — True 50% height 32:9 preview
3. `03-play-together-tech-vi.png` — Technical mode preview
4. `04-valorant-vi.png` — Zero clipping, `Gốc → Mục tiêu` summary, circle→ellipse 3-stage comparison
5. `05-valorant-gpu-expanded-vi.png` — Expanded honest GPU Scaling guide
6. `06-custom-game-empty-vi.png` — Custom Game tab
7. `07-settings-general-vi.png` — Independent Settings (game Action Bar hidden, flat rows, clean footer)
8. `08-settings-updates-vi.png` — Settings → Updates
9. `09-settings-diagnostics-vi.png` — Settings → Diagnostics (isolated from Updates)
10. `10-settings-about-vi.png` — Apple × Linear About brand page (VI)
11. `11-settings-about-en.png` — About brand page (EN)
12. `12-play-together-en.png` — Play Together (EN)
13. `13-responsive-narrow-660px.png` — Narrow `660px` single-column responsive layout

## 5. Honestly Marked `UNVERIFIED` Items

The following physical/live environments were not available on this test host and remain `UNVERIFIED`:
- Live in-game **Play Together** (Plaza / Maze / Fishing) visual check
- Live in-game **Valorant** Practice Range 3D stretch verification
- Physical **1920×1080 (1080p)** monitor
- Physical **mixed-DPI multi-monitor** setup (e.g., 100% + 150% simultaneous displays)
