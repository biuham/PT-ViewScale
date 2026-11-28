# Release Checklist & Final Acceptance Plan — PT ViewScale v1.1.0 (Obsidian Edition)

> **Status Legend**: `PASS` (verified runtime/artifact) · `FAIL` (failed gate) · `STATIC REVIEW` (source/metadata inspection only) · `UNVERIFIED` (not yet executed in live/hardware environment) · `BLOCKED` (environment constraint).

## 1. Optimization Acceptance Criteria (Section 31)

| # | Criterion | Status | Evidence |
|---:|---|---|---|
| 1 | Repository audit completed | `PASS` | `BINARY_AUDIT.md`, `DEPENDENCY_AUDIT.md` |
| 2 | Existing user work & Desktop EXE untouched | `PASS` | `<Desktop>\PTViewScale.exe`, `src/`, `web/` untouched |
| 3 | Build A (`EnableCompressionInSingleFile=false`) succeeded | `PASS` | `165.54 MiB` EXE / `66.21 MiB` ZIP |
| 4 | Build B (`EnableCompressionInSingleFile=true`) succeeded & evaluated | `PASS` | `72.13 MiB` EXE / `66.62 MiB` ZIP (rejected on Perf/Benefit gates) |
| 5 | Fair A/B comparison (same commit, SDK, runtime pack) | `PASS` | `BUILD_COMPARISON.md`, `BENCHMARK_REPORT.md` |
| 6 | EXE size measured | `PASS` | Build A `165.54 MiB` vs Build B `72.13 MiB` |
| 7 | ZIP size measured | `PASS` | Build A `66.21 MiB` vs Build B `66.62 MiB` |
| 8 | Startup measured (First Launch / Warm / Reboot Cold) | `PASS` (First/Warm) / `BLOCKED` (Reboot Cold) | Build A First `1718.1 ms`, Warm `1312.7 ms` |
| 9 | CPU & RAM measured | `PASS` (Main) / `UNVERIFIED` (Tray) | Build A Main Private `92.9 MiB`, Idle CPU `0.0834%` (32 LP) |
| 10 | Watchdog resources measured | `PASS` | Build A Viewport `10.7 MiB` / Display `10.1 MiB` private |
| 11 | Watchdog JSON handshake verified | `PASS` | `WATCHDOG_TEST_REPORT.md` + patched `tools/build-release.ps1` |
| 12 | Crash recovery verified safely | `PASS` (fixture/smoke) / `UNVERIFIED` (live game) | Forced-kill rollback passed in viewport & Valorant smoke tests |
| 13 | 15-second display rollback verified | `PASS` (smoke) / `UNVERIFIED` (live game) | `app-valorant-smoke.ps1` `[3/7]` restored `2560x1440@144Hz` |
| 14 | Emergency Restore (`Ctrl+Alt+R`) verified | `PASS` (smoke) / `UNVERIFIED` (live game) | `app-viewport-smoke.ps1` WM_HOTKEY checks |
| 15 | Custom presets preserved | `PASS` | Schema unchanged; `app-viewport-smoke.ps1` verified |
| 16 | Global hotkeys preserved | `PASS` | `app-viewport-smoke.ps1` verified |
| 17 | Obsidian UI unchanged | `STATIC REVIEW` | Zero edits to `src/` `.xaml` / `.cs` |
| 18 | Core business logic unchanged | `STATIC REVIEW` | Zero edits to `src/` |
| 19 | `PublishTrimmed` not enabled | `STATIC REVIEW` | Verified off in csproj & `tools/build-release.ps1` |
| 20 | `PublishAot` not enabled | `STATIC REVIEW` | Verified off |
| 21 | No manual DLL deletion / UPX / packers | `STATIC REVIEW` | Verified clean |
| 22 | Portable-folder fallback preserved | `PASS` | Verified in isolation (`478` files publish/ZIP/extract, `Copy-VerifiedDirectory`, watchdog + UI launch) |
| 23 | SHA-256 matches final verified artifact | `PASS` | Verified on `.scratch/release/` ZIP (`cf8ce1fd...`) & extracted EXE (`9c676508...`) against `SHA256SUMS.txt` |
| 24 | Before/After benchmark report delivered | `PASS` | `BENCHMARK_REPORT.md` |
| 25 | `BLOCKED` and `UNVERIFIED` list documented | `PASS` | `REGRESSION_REPORT.md` & Section 3 below |
| 26 | Data-backed build decision delivered | `PASS` | `RELEASE_DECISION.md` (**KEEP BUILD A**) |

## 2. Release Boundaries Compliance (Section 34)

- [x] Branch riêng `perf/release-binary-optimization`, không merge trực tiếp vào `main` — `PASS`
- [x] Không tăng version, không tạo tag, không publish GitHub Release — `PASS`
- [x] Không sửa `web/`, không deploy Vercel — `PASS`
- [x] Không ghi đè `<Desktop>\PTViewScale.exe` — `PASS`
- [x] Không đưa binary, ZIP hay `.scratch/` vào Git — `PASS`

## 3. Release Candidate — Final Acceptance Plan (Pre-Release Verification)

### P0 — Mandatory Before Official Release
- [ ] Play Together live in-game test (Plaza / Maze) — `UNVERIFIED`
- [ ] Valorant live in-game test (Practice Range / Match) — `UNVERIFIED`
- [ ] Live Apply & Restore — `UNVERIFIED`
- [ ] Live Emergency Restore (`Ctrl+Alt+R`) — `UNVERIFIED`
- [ ] Live Watchdog crash recovery — `UNVERIFIED`
- [ ] Live 15-second display rollback — `UNVERIFIED`
- [ ] Live Auto-Restore on game exit — `UNVERIFIED`
- [ ] Portable single-file test on clean Windows 10/11 without `.NET 10` installed — `UNVERIFIED`
- [ ] Final release artifact & `SHA256SUMS.txt` check before tag/publish — `UNVERIFIED`

### P1 — Compatibility
- [ ] Physical `1920×1080` monitor — `UNVERIFIED`
- [ ] Physical `2560×1440` monitor — `PASS` (automated smoke on test host) / `UNVERIFIED` (live game)
- [ ] Physical multi-monitor & mixed DPI (100%–200%) — `UNVERIFIED`
- [ ] Supported Windows 10 / Windows 11 builds — `UNVERIFIED` (Win10) / `PASS` (Win11 26300)
- [ ] VI/EN parity, window resize, System Tray, Custom Presets, Global Hotkeys — `PASS` (automated smoke) / `UNVERIFIED` (extended manual QA)

### P2 — Performance & Distribution
- [ ] Post-reboot Cold Startup — `BLOCKED`
- [ ] First Launch / Warm Startup / CPU-RAM / Watchdog latency — `PASS` (single host, see `BENCHMARK_REPORT.md`)
- [ ] ZIP integrity & Vietnamese/space path extract — `PASS`
- [ ] Live SmartScreen notice & website download metadata sync (after official release approval) — `UNVERIFIED`

## 4. Feature Freeze
Effective immediately until official release: no UI redesign, no new features, no framework changes, no speculative size optimization, no non-bug core refactors, and no weakening of Watchdog isolation. Only bug fixes, regression fixes, compatibility, security, and release integrity changes are permitted.
