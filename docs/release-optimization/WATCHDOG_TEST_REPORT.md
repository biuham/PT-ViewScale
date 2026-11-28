# Watchdog Test & `tools/build-release.ps1` Audit Report

## 1. Independent Watchdog P0 Latency & Memory (`N=5` each, isolated bundle cache)
Both `--viewport-watchdog` and `--display-watchdog` were invoked directly with redirected stdin/stdout/stderr and an 8-second deadline:

| Watchdog Entry Point | Metric | Build A (Baseline) | Build B (Compressed) | Delta (B vs A) | Status |
|---|---|---:|---:|---:|---|
| `--viewport-watchdog` | Startup to first JSON (median) | **120.4 ms** | 218.9 ms | +98.5 ms (+81.8%) | **PASS (A)** |
| `--viewport-watchdog` | Private Memory / Working Set | **10.7 / 39.1 MiB** | 55.5 / 120.4 MiB | +44.8 MiB (+418.7%) | **PASS (A)** |
| `--display-watchdog` | Startup to first JSON (median) | **99.5 ms** | 203.6 ms | +104.1 ms (+104.6%) | **PASS (A)** |
| `--display-watchdog` | Private Memory / Working Set | **10.1 / 35.8 MiB** | 54.8 / 118.5 MiB | +44.7 MiB (+442.6%) | **PASS (A)** |

All child test processes exited cleanly with zero leaked processes.

## 2. Crash Recovery & Safety Verification
Executed via `tests/app-viewport-smoke.ps1` and `tests/app-valorant-smoke.ps1` on `HEAD` (`e2ba795`):
- **Viewport Watchdog crash recovery**: **PASS** (`independent rollback after forced UI termination` restored fixture window cleanly).
- **Display Watchdog 15s auto-revert timeout**: **PASS** (`15s auto-revert timeout restored 2560x1440@144Hz with registry untouched`).
- **Display Watchdog crash recovery after forced UI kill**: **PASS** (`Forced UI kill triggered independent watchdog rollback to 2560x1440@144Hz`).
- **Display Watchdog auto-restore on target process exit**: **PASS** (`Auto-restore on target process exit restored 2560x1440@144Hz`).
- **Display Watchdog fail-closed on missing monitor**: **PASS** (`--display-watchdog fail-closed on missing targetDeviceName`).
- **Live game / physical multi-monitor recovery**: `UNVERIFIED`.

## 3. `tools/build-release.ps1` Audit & Surgical Fixes (Sections 15–16)
Two verified defects in `tools/build-release.ps1` were fixed without changing `EnableCompressionInSingleFile` (remains off) or removing the portable-folder fallback:
1. **Timeout, stderr deadlock & cleanup (`Test-WatchdogExe`)**:
   - *Before*: synchronous `StandardOutput.ReadLine()` ran before `WaitForExit(5000)`, `StandardError` was unread (pipe deadlock risk), and `finally` only called `Dispose()` without killing a hung test child.
   - *Fix*: switched to `ReadLineAsync()` + `StandardError.ReadToEndAsync()` bounded by a single shared `Stopwatch` deadline (`5000ms`), with guaranteed `Kill()` + `WaitForExit(2000)` in `finally` scoped strictly to the spawned verification `$proc` (never touches user production watchdogs).
2. **Single verified artifact integrity**:
   - *Before*: `Publish-Target` ran a second time into `.scratch/PTViewScale-win-x64`, risking hash divergence from the ZIP's verified binary.
   - *Fix*: copies the exact verified `$releaseDir` payload into `$desktopDir` and asserts `SHA-256` equality.
3. **Verification**: `tools/build-release.ps1` parsed with `0` errors and `Test-WatchdogExe` returned **PASS** against Build A (`PTViewScale.exe`).
