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
Verified defects in `tools/build-release.ps1` were fixed without changing `EnableCompressionInSingleFile` (explicitly `false`) or removing the portable-folder fallback:
1. **Deadline, stderr handling, strict JSON/exit-code validation & cleanup (`Test-WatchdogExe`)**:
   - *Before*: synchronous `StandardOutput.ReadLine()` ran before `WaitForExit(5000)`, `StandardError` was unread (pipe deadlock risk), exit codes were unchecked, and `finally` only called `Dispose()` without killing a hung test child.
   - *Fix*: switched to `ReadLineAsync()` + `StandardError.ReadToEndAsync()` with remaining time checked strictly (`<= 0` fails immediately) before every wait step against the `5000ms` verification deadline; validates `ExpectedExit` (`0` for viewport, `1` for display), requires stderr completion within the deadline, and checks `$parsed.Active -is [bool] -and $parsed.Active -eq $false`. Cleanup uses a separate `2000ms` grace window in `finally` scoped strictly to the spawned verification `$proc` (never touches production watchdogs) and emits `Write-Warning` if termination fails.
   - *Synchronous boundary note*: `Process.Start()` and the short (`< 64 B`) stdin `WriteLine()`/`Flush()` into a fresh redirected pipe remain synchronous in .NET, so the `5000ms` budget is a verification wait deadline rather than an absolute OS-level wall-clock cap on process creation.
2. **Safe artifact replacement (`Copy-VerifiedDirectory`)**:
   - *Before*: `Publish-Target` ran a second time into `.scratch/PTViewScale-win-x64` (risking hash divergence) and deleted `$desktopDir` before copying.
   - *Fix*: refuses replacement if any active process runs from `$desktopDir` (without killing it), stages the exact verified `$releaseDir` payload into `$desktopDir.staging.$PID`, verifies file count, relative paths, and per-file `SHA-256` across the full tree, atomically swaps via `[System.IO.Directory]::Move` with `.backup.$PID` rollback on failure, and cleans staging/backup afterward.
3. **Verification**: AST parsed with `0` errors; normal verification (`PASS`), timeout/cleanup (`TimeoutMs=1`, 0 leaked PIDs, `PASS`), staging copy (`PASS`), active-process guard without kill (`PASS`), locked-file preservation (`PASS`), hash-mismatch abort (`PASS`), and isolated portable-folder fallback (`PASS`).
