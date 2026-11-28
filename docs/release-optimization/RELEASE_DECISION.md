# Release Optimization Decision — PT ViewScale v1.1.0 (Obsidian Edition)

## 1. Executive Summary & Release Decision
**DECISION: KEEP BUILD A (Baseline — Self-Contained Single-File, `EnableCompressionInSingleFile=false`).**

Enabling single-file compression (Build B) **failed both the Benefit Gate and Performance Gates**:
- **Download ZIP got LARGER**: `66.21 MiB` (Build A) → `66.62 MiB` (Build B, **+0.41 MiB**).
- **Warm startup slowed by +17.5%**: `1312.7 ms` → `1542.0 ms` (exceeds `+10%` gate).
- **Main Private Memory jumped +83.2%**: `92.9 MiB` → `170.2 MiB` (exceeds `+10%` gate).
- **Watchdog Private Memory jumped +419%–443%** (`10.7 → 55.5 MiB` viewport; `10.1 → 54.8 MiB` display) and **Watchdog launch slowed +82%–105%** (`120.4 → 218.9 ms` / `99.5 → 203.6 ms`).

Keeping Build A preserves the **smallest ZIP download (`66.21 MiB`)**, **lowest RAM (`92.9 MiB` main, `~10 MiB` watchdog)**, and **fastest startup & watchdog response**, with **no additional WPF/WinForms regressions observed within the tested scope**.

## 2. Baseline vs Candidate Artifacts (`.scratch/optimization/`, commit `e2ba795`)
- **Build A (Selected)**:
  - EXE: `173,576,853` bytes (`165.54 MiB`) · SHA-256: `81e23b47208003bcda754d864bb4a318126481a566fbf3dc8f7c5dfa2b7565e8`
  - ZIP: `69,430,625` bytes (`66.21 MiB`) · SHA-256: `b2f393d04b4b872ed019accccaede5057a3a35fa2f68cf69c1a892fb51b5697a`
- **Build B (Rejected)**:
  - EXE: `75,635,227` bytes (`72.13 MiB`) · SHA-256: `49f5fb1b4d9ce86ddea49d6e07e636a2886768481c53e543268c227eb2119b7`
  - ZIP: `69,855,928` bytes (`66.62 MiB`) · SHA-256: `21b16e8cc43bb5fcd6332cf8c611da5fa60c2d8951931e0018f6e2340cf1d793`

## 3. Root Causes
- **Why EXE is ~165.5 MiB**: Self-contained `.NET 10.0.15` + `Microsoft.WindowsDesktop.App.Runtime.win-x64` (`WPF` + `WinForms` required for `NotifyIcon`/`ContextMenuStrip`/`Screen`), plus 221 satellite resource DLLs (`17.02 MiB`). App code itself (`PTViewScale.dll` + `PTViewScale.POC.dll`) is only `~560 KB`.
- **Why compression (Build B) hurt RAM, startup, and ZIP**:
  - *Documented `.NET` mechanism*: In `.NET` single-file bundles, uncompressed assemblies can be loaded via OS memory mapping, whereas `EnableCompressionInSingleFile=true` compresses bundled assemblies and requires runtime decompression into memory; additionally, pre-compressed data typically compresses poorly when wrapped in an outer Deflate ZIP.
  - *Working hypothesis for measured deltas (not ETW/heap-profiled)*: Per-process decompression into private committed memory is the most plausible explanation for the observed `+77.3 MiB` Main Private Memory, `+44.8 MiB` per Watchdog, `+17.5%` Warm Start, and `+0.41 MiB` ZIP increase; no memory or CPU profiler trace was captured to isolate exact allocations.
- **Disqualified high-risk options**: `PublishTrimmed` and `PublishAot` are unsupported for WPF/WinForms; UPX increases AV false positives; `InvariantGlobalization` breaks VI/EN/JP globalization.

## 4. Files Changed in This Audit
- `tools/build-release.ps1`: hardened `Test-WatchdogExe` (pre-wait remaining-time checks on a `5000ms` verification deadline, separate `2000ms` cleanup grace window with warning on failure, strict boolean `Active` check, explicit exit codes `0`/`1`) and replaced double-publish with `Copy-VerifiedDirectory` (active-process guard without killing running apps, independent staging, full-tree SHA-256 verification, atomic directory swap with backup/rollback, and portable-folder fallback verified in isolation).
- `docs/release-optimization/*.md`: 9 audit & decision reports (`BINARY_AUDIT.md`, `DEPENDENCY_AUDIT.md`, `BUILD_COMPARISON.md`, `BENCHMARK_REPORT.md`, `WATCHDOG_TEST_REPORT.md`, `REGRESSION_REPORT.md`, `SECURITY_REVIEW.md`, `RELEASE_CHECKLIST.md`, `RELEASE_DECISION.md`).
- **Untouched**: `src/`, `tests/`, `web/`, user Desktop EXE (`<Desktop>\PTViewScale.exe`), Git tags/releases, Vercel deployment.

## 5. Summary of Gates, Security & Remaining Risks
- **Hard Gates & Automated Regression**: **PASS** (geometry, admin-close, 17/17 viewport smoke incl. forced-kill watchdog rollback, 8/8 Valorant smoke incl. 15s auto-revert & forced-kill rollback, Vietnamese path extract/launch).
- **Security (`STATIC REVIEW`)**: Standard Win32 APIs only (`user32`, `kernel32`, `advapi32`, `dwmapi`, `shcore`, `gdi32`); zero DLL injection, zero game memory access, zero hidden telemetry; `UpdateService` is read-only HTTPS GET to GitHub Releases.
- **Remaining Risks / `UNVERIFIED`**: Unsigned binary (`NotSigned` → SmartScreen prompt expected); live in-game verification (Play Together / Valorant), physical multi-monitor / 1080p DPI, clean machine without .NET 10, and post-reboot cold start remain `UNVERIFIED` / `BLOCKED`.

## 6. Release Boundary Compliance (Section 34)
No merge, version bump, tag, GitHub Release publish, website edit, Vercel deploy, or Desktop EXE replacement was performed. Artifacts remain isolated in `.scratch/optimization/` awaiting owner approval.
