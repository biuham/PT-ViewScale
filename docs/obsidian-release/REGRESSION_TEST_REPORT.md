# PT ViewScale — Regression Test Report (§34 Matrix)

**Report Date:** 2026-11-28  
**Branch:** `main`  
**Status Legend:**
- `PASS` — Executed and verified in this session.
- `PASS (Baseline 2026-11-27 — Re-run Pending)` — Passed in `docs/ui-polish/verification-report.md` prior to Track A's uncommitted edits in `src/PTViewScale/MainWindow.*`; must be re-run after Track A integration.
- `STATIC REVIEW` — Verified by code/markup inspection only.
- `UNVERIFIED` — Not executed due to missing hardware, live game, or runtime environment.

## 1. Automated Checks Executed in Track B

| Suite | Command | Result | Coverage |
|---|---|---|---|
| Geometry Acceptance | `powershell -NoProfile -ExecutionPolicy Bypass -File tests/viewport-geometry-check.ps1` | **PASS** | `16:9`, `32:9`, `16:3`, `64:9`, `21:9` (`2520×1080` & `2560×1080`), `4:3` (`1920×1440`), `5:4` (`1800×1440`), `16:5`, `3840×1080`, oversized `3200×360` single-scale unclipped ratio, virtual DPI stages `100%–200%`, thin-band `LabelFitsInside == false`, invalid inputs (`0`, `-1`, `NaN`, `+Infinity`) |
| Web JS Syntax | `node -c web/app.js` | **PASS** | Syntax check after Track B edits |

## 2. Full §34 Regression Matrix

| Module | Test Case | Status | Evidence / Notes |
|---|---|---|---|
| Play Together | Select `64:9`, `16:3`, `32:9` | **PASS** (Geometry) / **PASS (Baseline 2026-11-27 — Re-run Pending)** (UI) | Geometry verified by `tests/viewport-geometry-check.ps1`; UI presets verified in `app-viewport-smoke.ps1` (17/17) pre-Track-A |
| Play Together | Custom dimensions | **PASS** (Geometry) / **PASS (Baseline 2026-11-27 — Re-run Pending)** (UI) | `21:9`, `4:3`, `5:4`, `3200×360` verified in geometry check; inline custom profiles in `app-viewport-smoke.ps1` |
| Play Together | Apply and Restore | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Win32 fixture apply/restore in `app-viewport-smoke.ps1` |
| Play Together | Game exit and crash recovery | **UNVERIFIED** (Live game) / **PASS (Baseline 2026-11-27 — Re-run Pending)** (Watchdog) | Live Play Together client not present; watchdog rollback tested via forced UI kill |
| Valorant | Monitor detection | **PASS (Baseline 2026-11-27 — Re-run Pending)** | `ScanAllDisplays` in `app-valorant-smoke.ps1` (8/8) |
| Valorant | Resolution validation | **PASS (Baseline 2026-11-27 — Re-run Pending)** | `1600×1200` mode validation in `app-valorant-smoke.ps1` |
| Valorant | Refresh rate selection | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Dynamic Res→Hz (`1600×1200@200Hz`) in `app-valorant-smoke.ps1` |
| Valorant | Keep settings | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Apply + Confirm + Restore in `app-valorant-smoke.ps1` |
| Valorant | Rollback timeout | **PASS (Baseline 2026-11-27 — Re-run Pending)** | 15s auto-revert rollback in `app-valorant-smoke.ps1` |
| Valorant | Restore immediately | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Immediate restore in `app-valorant-smoke.ps1` |
| Valorant | Auto restore on exit | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Auto-restore on Valorant exit in `app-valorant-smoke.ps1`; live 3D Practice Range **UNVERIFIED** |
| Custom Game | Empty state | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Verified in `06-custom-game-empty-vi.png` |
| Custom Game | Window scanning | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Verified in `app-viewport-smoke.ps1` |
| Custom Game | Borderless mode | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Custom Game mode toggle + Win32 fixture in `app-viewport-smoke.ps1` |
| Custom Game | Resolution + Hz mode | **STATIC REVIEW** | Shares display mode pipeline; not separately exercised on live game |
| Custom Game | Permission mismatch | **STATIC REVIEW** | Elevation/UIPI handling not triggered in non-elevated smoke fixture |
| Session | Mutual exclusion | **STATIC REVIEW** | Single active session guard; requires post-Track-A runtime check |
| Watchdog | Recovery when main UI fails | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Forced UI kill independent watchdog rollback in both smoke suites |
| Hotkeys | Toggle on/off | **PASS (Baseline 2026-11-27 — Re-run Pending)** | `WM_HOTKEY` in `app-viewport-smoke.ps1` |
| Hotkeys | Emergency restore | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Verified in `app-viewport-smoke.ps1` |
| Hotkeys | Rebinding and conflict | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Hotkey capture & conflict warning in `app-viewport-smoke.ps1` |
| Presets | Save, select, delete, persistence | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Inline custom profiles in `app-viewport-smoke.ps1` |
| Settings | Startup and tray | **PASS (Baseline 2026-11-27 — Re-run Pending)** | `StartWithWindows` persistence, tray hide/reveal, `--tray` cold start |
| Settings | Animation persistence | **STATIC REVIEW** | Requires post-Track-A runtime check |
| Localization | VI / EN | **PASS (Baseline 2026-11-27 — Re-run Pending)** (App) / **STATIC REVIEW** (Web) | App VI↔EN in `app-viewport-smoke.ps1`; Web `I18N` audited & synced in Track B |
| Updates | Success and network error | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Mock update check (`v1.2.0`) in `app-viewport-smoke.ps1`; live network error path **STATIC REVIEW** |
| Diagnostics | Export and privacy | **PASS (Baseline 2026-11-27 — Re-run Pending)** | Isolated `DiagnosticStatusText` export in `app-viewport-smoke.ps1` |
| Layout | Resize and compact | **PASS (Baseline 2026-11-27 — Re-run Pending)** | `13-responsive-narrow-660px.png` (`660px` single-column) |
| Display | Multi-monitor and DPI | **PASS** (Virtual DPI geometry) / **UNVERIFIED** (Physical) | Virtual `100%–200%` DPI stages verified in `viewport-geometry-check.ps1`; physical `1080p` and mixed-DPI multi-monitor **UNVERIFIED** |
| Performance | Idle and repeated navigation | **PASS (Baseline 2026-11-27 — Re-run Pending)** | `174.5 → 174.7 MB` RAM, `0.05%` idle CPU in `docs/ui-polish/verification-report.md` |
