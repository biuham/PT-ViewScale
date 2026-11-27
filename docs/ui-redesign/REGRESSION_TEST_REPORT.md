# PT ViewScale 2.0 — Obsidian Edition Regression Test Report

**Date**: 2026-11-27  
**Branch**: `feat/obsidian-ui-redesign`  
**Environment**: Windows x64, .NET 10 SDK (`10.0.404`), 2560×1440 @ 144 Hz display

## Automated & Local Runtime Checks

| Check | Status | Evidence |
|---|---|---|
| Debug build (`dotnet build -c Debug`) | **PASS** | `0 Warning(s), 0 Error(s)` (1.87s) |
| Release build (`dotnet build -c Release`) | **PASS** | `0 Warning(s), 0 Error(s)` (1.47s) |
| Read-only CLI smoke (`tests/poc-readonly-smoke.ps1`) | **PASS** | `PASS: Read-only CLI smoke checks succeeded ... (monitors=1, modes=1)` |
| App launch & window placement (`880×680 DIP`) | **PASS** | Launched `PTViewScale.exe` Release; `MainWindowHandle` appeared in `1366 ms`, exact `880×680` capture |
| Tab navigation via UI Automation (`Play Together` → `Valorant` → `Game khác` → `Settings`) | **PASS** | All 4 views rendered cleanly without crash or unhandled exception; verified visually via screenshots |
| Confirmation dialog 15s countdown (`--preview-confirm`) | **PASS** | Rendered `ObsidianConfirmDialog` (`440×496`), live arc countdown ticked cleanly, dark titlebar applied |
| Dark ScrollBar & text clipping review | **PASS** | Inspected all 5 screenshots; fixed default white scrollbar in Settings and pill radius/text wrap in Confirm dialog |
| No changes to `main` or `web/` | **PASS** | All work isolated on `feat/obsidian-ui-redesign`; `web/` untouched |

## Unverified Environments & Live Game Tests

| Scenario | Status | Notes |
|---|---|---|
| Live Play Together gameplay (Plaza & Maze) | **UNVERIFIED** | Borderless engine code untouched; not re-tested inside live Play Together client on this branch |
| Live Valorant Practice Range (`4:3` / `5:4` True Stretched) | **UNVERIFIED** | Display watchdog & `ChangeDisplaySettingsEx` logic untouched; requires live Valorant + GPU driver Full Panel check |
| Physical 1080p monitor | **UNVERIFIED** | Only tested on 2560×1440 primary display |
| Physical dual-monitor mixed-DPI setup (100%–200%) | **UNVERIFIED** | `WindowPlacementHelper` uses `GetDpiForMonitor` + work-area clamping; requires physical 2-monitor hardware validation |
| Live physical resolution switch + 15s auto-revert | **UNVERIFIED** | Previewed `ObsidianConfirmDialog` safely without mutating active desktop resolution; underlying watchdog unchanged from v1.1.0 |
