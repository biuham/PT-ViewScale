# Regression & Safety Verification Report

Verified on commit `e2ba795` using `<DOTNET_ROOT>\dotnet.exe` (`.NET SDK 10.0.404`). Results are separated by artifact so prior test runs are never conflated with newer artifacts.

## 1. Automated Source / Fixture Regression Suite (`HEAD` `e2ba795`)

| Test Suite | Result | Verified Scope |
|---|---|---|
| `tests/viewport-geometry-check.ps1` | **PASS** | Geometry cases, oversized ratio, DPI stages, invalid inputs |
| `tests/viewport-admin-close-check.ps1` | **PASS** | Admin elevation guard, untouched-baseline restore, Obsidian exit confirmation, clean child exit |
| `tests/app-viewport-smoke.ps1` | **PASS (17/17)** | Presets 64:9/16:3/32:9, custom size, VI/EN toggle, hotkeys, tray, forced-kill independent rollback |
| `tests/app-valorant-smoke.ps1` | **PASS (8/8)** | Display scan, fail-closed missing monitor, 15s auto-revert, Apply+Confirm+Restore, forced-kill watchdog rollback, auto-restore on exit |

## 2. Build A (Uncompressed Baseline — `.scratch/optimization/baseline/`)

| Check | Result | Measured Evidence |
|---|---|---|
| Watchdog P0 (`--viewport-watchdog` / `--display-watchdog`, `N=5`) | **PASS** | Median `120.4 ms` (`10.7 MiB` private) / `99.5 ms` (`10.1 MiB` private), clean exit |
| Startup & Idle Benchmark (`N=3` first, `N=10` warm, 30s idle) | **PASS** | First `1718.1 ms`, Warm `1312.7 ms`, Main Private `92.9 MiB`, Idle CPU `0.0834%` (32 LP) |
| Vietnamese + space path ZIP extract & non-elevated launch | **PASS** | Launched cleanly (`1985.8 ms`) with isolated `LOCALAPPDATA` |

## 3. Build B (Compressed Candidate — `.scratch/optimization/compressed/`)

| Check | Result | Measured Evidence |
|---|---|---|
| Watchdog P0 (`N=5`) | **FAIL (Perf Gate)** | Slowed +81.8% / +104.6%; Private Memory +418.7% / +442.6% (`55.5 / 54.8 MiB`) |
| Startup & Idle Benchmark | **FAIL (Perf/Benefit Gate)** | Warm `1542.0 ms` (+17.5%), Main Private `170.2 MiB` (+83.2%), ZIP `66.62 MiB` (+0.41 MiB) |
| Vietnamese + space path ZIP extract & launch | **PASS** | Launched (`1759.3 ms`), rejected on Performance & Benefit gates |

## 4. Patched `tools/build-release.ps1` Artifact (`.scratch/release/`) & Harness Checks

| Check | Result | Measured Evidence |
|---|---|---|
| PowerShell AST syntax validation | **PASS** | `0` parse errors |
| `Test-WatchdogExe` normal + timeout/cleanup (`TimeoutMs=1`) | **PASS** | Normal `PASS`; forced timeout threw deadline error and left `0` leaked child PIDs |
| `Copy-VerifiedDirectory` staging, active-process guard, lock & hash-mismatch | **PASS** | Active process blocked without kill; locked file & hash mismatch preserved target with `0` leftover staging/backup dirs |
| Isolated portable-folder fallback (`PublishSingleFile=false`) | **PASS** | `478` files published/ZIP-extracted, `476` copied via `Copy-VerifiedDirectory`, Watchdog + UI launch verified in isolated `LOCALAPPDATA` |
| End-to-end `tools/build-release.ps1` (`single-file`, `EnableCompressionInSingleFile=false`) | **PASS** | `PTViewScale-v1.1.0-win-x64.zip` (`66.21 MB`, SHA-256 `cf8ce1fd6e4f9fd98587cdbc43518028a03b247f9042d46cf1cb02d117584ab3`) |
| Final ZIP extract & `SHA256SUMS.txt` match | **PASS** | Extracted `PTViewScale.exe` SHA-256 `9c67650847903352dfff296759d576b11dd8896e08c2fa03bee5bdaede75a00e`, `README.md`, `LICENSE` verified; `<Desktop>\PTViewScale.exe` untouched (`1d21dde974dcfd6e4ac6754ddd4f3a057fb9f7f696a02a2bd50d599b58d7b787`) |

## 5. Remaining `UNVERIFIED` / `BLOCKED` Items

- Live in-game verification (Play Together Plaza/Maze, Valorant Practice Range, elevated Custom Games): `UNVERIFIED`
- Physical `1920×1080` monitor & mixed-DPI multi-monitor hardware (100%–200% DPI): `UNVERIFIED`
- Clean Windows 10/11 machine without `.NET 10` Desktop Runtime installed: `UNVERIFIED`
- Post-reboot OS Cold Start & Tray-idle long sampling: `BLOCKED` / `UNVERIFIED`
- Live Antivirus / Windows SmartScreen reputation scan: `UNVERIFIED`
