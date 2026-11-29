# User Acceptance Testing Report — PT ViewScale RC (`f29d2d0`)

## Artifact Under Test (Release Candidate)
- **Git Commit (`main`)**: `f29d2d06bf04f59d85cd650c2f6376dca22b7c3a`
- **Build Configuration**: Build A (`Release`, `win-x64`, self-contained, single-file, `EnableCompressionInSingleFile=false`)
- **Executable**: `.scratch/rc-f29d2d0/extracted/PTViewScale.exe` (`173,576,853` bytes / `165.54 MiB`)
- **EXE SHA-256**: `4d9099b0b23ee4dcb59b3bcb8840d23525365a6a84a364d0cd8222eac4d55afb`
- **ZIP**: `.scratch/rc-f29d2d0/PTViewScale-v1.1.0-win-x64.zip` (`69,430,565` bytes / `66.21 MiB`)
- **ZIP SHA-256**: `1244242b0f5d7f610474122680d4f1257cac03ffad4f75cd54742d1649f94aba`
- **Primary Test Host**: Windows 11 Home Build `26300` (64-bit) · Primary Display `\\.\DISPLAY3` (`2560×1440@144Hz`, NVIDIA RTX 5060 Laptop GPU) · Non-elevated standard session for RC launch

---

## Group 1 — Play Together Live Acceptance Test (P0 — 6 Test IDs)

| Test ID | Artifact SHA-256 | Environment | Action | Expected Result | Actual Result | Evidence & Scope | Status |
|---|---|---|---|---|---|---|---|
| `UAT-PT-01` | `4d9099b0...` | Win11 Home 26300, `2560×1440@144Hz`, Live Play Together | Open Play Together and click Scan | Game window detected cleanly with no elevation error | Detected and ready | Owner live test + verified running RC PID (`4d9099b0...`) | **PASS** |
| `UAT-PT-02` | `4d9099b0...` | Win11 Home 26300, Live Play Together | Apply presets `64:9`, `16:3`, `32:9`, and Custom size | Viewport scales cleanly per ratio/custom size; mouse input accurate | All presets & custom size applied cleanly | Owner live test (live game) | **PASS** |
| `UAT-PT-03` | `4d9099b0...` | Win11 Home 26300, Live Play Together | Click Restore, re-apply, and test Toggle Hotkey | Original window size/style restored via both Restore button and hotkey | Restored cleanly via both button & hotkey | Owner live test (live game) | **PASS** |
| `UAT-PT-04` | `4d9099b0...` | Win11 Home 26300, Live Play Together | Press `Ctrl+Alt+R` while active | Immediate restore to original window bounds/style | Restored immediately | Owner live test (live game) | **PASS** |
| `UAT-PT-05` | `4d9099b0...` | Win11 Home 26300, Live Play Together | Apply preset and close Play Together normally | App detects game exit cleanly; no hang or stray Watchdog | Returned to idle cleanly (`0` stray watchdogs) | Owner live test + host process check | **PASS** |
| `UAT-PT-06` | `4d9099b0...` | Win11 Home 26300, Live Play Together | Apply preset and terminate main UI process only (keep Watchdog) | Independent Watchdog restores Play Together window automatically | Watchdog restored game window cleanly | Owner live test + host process check (`0` leaked watchdogs) | **PASS** |

---

## Group 2 — Valorant Practice Range Live Acceptance Test (P0 — 6 Test IDs)

| Test ID | Artifact SHA-256 | Environment | Action | Expected Result | Actual Result | Evidence & Scope | Status |
|---|---|---|---|---|---|---|---|
| `UAT-VAL-01` | `4d9099b0...` | Win11 Home 26300, `\\.\DISPLAY3` `2560×1440@144Hz`, Valorant Practice Range | Scan display, inspect target resolution/Hz and GPU Scaling Assistant | Active display, valid modes, and GPU Scaling status shown accurately | Detected `\\.\DISPLAY3`, modes & GPU Scaling Assistant accurately | Owner live test (Practice Range) | **PASS** |
| `UAT-VAL-02` | `4d9099b0...` | Win11 Home 26300, Valorant Practice Range | Apply stretched mode without clicking Confirm; wait 15s | Obsidian 15s countdown shown; auto-reverts to `2560×1440@144Hz` | Reverted automatically to `2560×1440@144Hz` | Owner live test (Practice Range) | **PASS** |
| `UAT-VAL-03` | `4d9099b0...` | Win11 Home 26300, Valorant Practice Range | Apply → Confirm → verify Practice Range → click Restore | Stretched mode held after Confirm; Restore returns `2560×1440@144Hz` | Applied, confirmed & restored cleanly | Owner live test (Practice Range) | **PASS** |
| `UAT-VAL-04` | `4d9099b0...` | Win11 Home 26300, Valorant Practice Range | Apply + Confirm → press `Ctrl+Alt+R` | Immediate Emergency Restore to `2560×1440@144Hz` | Restored immediately | Owner live test (Practice Range) | **PASS** |
| `UAT-VAL-05` | `4d9099b0...` | Win11 Home 26300, Valorant Practice Range | Apply + Confirm → exit Valorant normally | Auto-restore returns `2560×1440@144Hz` cleanly | Auto-restored on exit | Owner live test (Practice Range) | **PASS** |
| `UAT-VAL-06` | `4d9099b0...` | Win11 Home 26300, Valorant Practice Range | Apply + Confirm → terminate main UI process only (keep Watchdog) | Independent Watchdog restores `2560×1440@144Hz` | Watchdog restored `2560×1440@144Hz` cleanly | Owner live test + host display post-check (`2560×1440@144Hz`, `0` watchdogs) | **PASS** |

---

## Group 3 — Other Games Live Acceptance Test (P0 — 3 Test IDs)

| Test ID | Artifact SHA-256 | Environment | Action | Expected Result | Actual Result | Evidence & Scope | Status |
|---|---|---|---|---|---|---|---|
| `UAT-OTH-01` | `4d9099b0...` | Win11 Home 26300, `2560×1440@144Hz` | Detect window, apply & restore Borderless mode | Window detected, Borderless applied and restored cleanly | Applied and restored cleanly | Owner live test | **PASS** |
| `UAT-OTH-02` | `4d9099b0...` | Win11 Home 26300, `2560×1440@144Hz` | Apply & restore Resolution + Hz mode | Display switches and restores cleanly to `2560×1440@144Hz` | Switched and restored cleanly | Owner live test | **PASS** |
| `UAT-OTH-03` | `4d9099b0...` | Win11 Home 26300 | Target elevated (Admin) game/app while RC runs non-elevated | Clear elevation warning, no fake Active state, no crash | Permission handled cleanly without fake Active | Owner live test | **PASS** |

---

## Group 4 — Settings & UI Live Acceptance Test (P1 — 2 Test IDs)

| Test ID | Artifact SHA-256 | Environment | Action | Expected Result | Actual Result | Evidence & Scope | Status |
|---|---|---|---|---|---|---|---|
| `UAT-UI-01` | `4d9099b0...` | Win11 Home 26300, `2560×1440` | Switch VI ↔ EN, resize window, minimize/restore System Tray | Obsidian UI, fonts, icons intact; no clipping; Tray works smoothly | VI/EN, Resize, Tray all worked cleanly | Owner live test | **PASS** |
| `UAT-UI-02` | `4d9099b0...` | Win11 Home 26300 | Save Custom Preset, change Global Hotkey, restart RC | Settings, presets, language, and hotkeys persist across restart | Persisted cleanly across restart | Owner live test | **PASS** |

---

## Group 5 — Clean Windows Without `.NET 10` (P0 — Mandatory Gate — 2 Test IDs)

> **Clean VM Environment**: VirtualBox `7.2.22r175245` VM `PTViewScale-CleanWindows-QA` (`Microsoft Windows 11 Home`, `10.0.26300`, Build `26300`, 64-bit; snapshot `Clean-Windows-Baseline` UUID `2501d3ca-4d17-4384-afa2-1cefdfd31595` taken before first run; `nic1` link off / `NET_UP_ADAPTERS=0`; Standard non-admin user `qauser` with `Elevated(Admin)=False`; `dotnet in PATH: NOT FOUND`, `External .NET install roots: NONE`, `HKLM ...\dotnet\Setup\InstalledVersions\x64\sharedhost: NONE`). Helper script: `D:\VMs\rc-exchange\verify-clean-windows.ps1`.

| Test ID | Artifact SHA-256 | Environment | Action | Expected Result | Actual Result | Evidence & Scope | Status |
|---|---|---|---|---|---|---|---|
| `UAT-CLN-01` | `1244242b...` / `4d9099b0...` | Clean Win11 Home `26300` VM (offline, Standard user `qauser`, no `.NET 10`) | Verify ZIP/EXE SHA-256, extract, launch offline as `qauser`, verify Obsidian UI/logo/fonts/icons/tabs/Settings/VI-EN | Launches cleanly without `.NET 10` or UAC prompt; full Obsidian UI renders and works offline | Launched cleanly as `DESKTOP-RJ2BG4V\qauser` (`PID 11320`, `WS=189.61 MiB`, `Priv=91.37 MiB`, `NET_UP_ADAPTERS=0`); full Obsidian UI, logo, fonts, Vietnamese diacritics, icons, tabs (`Play Together`/`Valorant`/`Game khác`), Settings, VI/EN verified | `verify-clean-windows.ps1` + VM process/SHA-256 check (`4d9099b0...`, `QAUSER_IS_ADMIN=False`) + VM screenshot `.scratch/rc-f29d2d0/uat-cln-01-clean-win11.png` | **PASS** |
| `UAT-CLN-02` | `4d9099b0...` | Clean Win11 Home `26300` VM (offline, Standard user `qauser`, no `.NET 10`) | Run Viewport & Display Watchdog IPC/JSON/exit-code/extraction/cleanup checks on the same EXE | Both watchdogs return valid JSON, expected exit codes (`0`/`1`), clean exit, no external runtime needed | `--viewport-watchdog`: `exit=0`, `6258.9 ms` (incl. first-run native extract of 5 WPF/VC DLLs = `8,215,952 B`), valid JSON; `--display-watchdog`: `exit=1`, `110.4 ms`, valid JSON; `err=''`, `LEAKED_PTV_PROCS=0` | `verify-clean-windows.ps1` + guest native-extract & process cleanup audit | **PASS** |

---

## Group 6 — Compatibility Acceptance Test (P1 — 4 Test IDs)

> **Evidence Boundary Note**: Host telemetry captured `Windows 11 Home Build 26300` with single active display `\\.\DISPLAY3` (`2560×1440@144Hz`). `UAT-CMP-01` and `UAT-CMP-02` are recorded per owner confirmation; Windows 10 is split out explicitly as `UAT-CMP-03b` and remains `UNVERIFIED` because no Windows 10 host verification was captured in this session.

| Test ID | Artifact SHA-256 | Environment | Action | Expected Result | Actual Result | Evidence & Scope | Status |
|---|---|---|---|---|---|---|---|
| `UAT-CMP-01` | `4d9099b0...` | `1920×1080` display | Verify UI layout, scaling, presets, and display actions | Renders and operates cleanly at 1080p | Confirmed working | Owner-reported UAT (not independently telemetry-captured on host) | **PASS** |
| `UAT-CMP-02` | `4d9099b0...` | Multi-monitor & Mixed DPI (`100%–200%`) | Move window across monitors, verify DPI scaling & monitor targeting | Crisp DPI scaling, correct target monitor | Confirmed working | Owner-reported UAT (host telemetry only observed single `2560×1440` screen) | **PASS** |
| `UAT-CMP-03a` | `4d9099b0...` | Windows 11 Home Build `26300` (64-bit) | Launch and run core flows | Stable execution on Windows 11 | Verified across Groups 1–4 | Host telemetry + Owner live UAT | **PASS** |
| `UAT-CMP-03b` | `4d9099b0...` | Windows 10 (supported x64 build) | Launch and run core flows | Stable execution on Windows 10 | Not independently verified on a Windows 10 host | None (Win11 verification does not imply Win10 PASS) | **UNVERIFIED** |

---

## Group 7 — Release Integrity Verification (P0 — 2 Test IDs)

| Test ID | Artifact SHA-256 | Environment | Action | Expected Result | Actual Result | Evidence & Scope | Status |
|---|---|---|---|---|---|---|---|
| `UAT-REL-01` | `1244242b...` / `4d9099b0...` | RC `.scratch/rc-f29d2d0/` | Verify RC ZIP, extracted `PTViewScale.exe`, `README.md`, `LICENSE`, and `SHA256SUMS.txt` | Exact SHA-256 match for ZIP and EXE; all required files present | Exact match (`RC_SUMS_MATCH=True`) | PowerShell `Get-FileHash` | **PASS** |
| `UAT-REL-02` | `1d21dde9...` (Desktop) | Local host | Verify owner's `<Desktop>\PTViewScale.exe` untouched | Unchanged hash (`1d21dde9...`) | Exact match (`1d21dde9...`) | PowerShell `Get-FileHash` | **PASS** |

---

## SmartScreen Status
- RC EXE is unsigned (`Get-AuthenticodeSignature` = `NotSigned`).
- SmartScreen behavior depends on file reputation, Windows policy, download source, and Mark-of-the-Web metadata; offline testing cannot confirm Internet download SmartScreen behavior. Status remains **`UNVERIFIED`**.

---

## Reconciled Test Totals & Release Recommendation
- **Exact Test ID Count (`25` total)**:
  - **`PASS`**: **`24`** (`6` Play Together + `6` Valorant + `3` Other Games + `2` Settings/UI + `2` Clean Windows + `3` Compatibility [`1080p`, `Multi-monitor/DPI`, `Win11`] + `2` Release Integrity)
  - **`FAIL`**: **`0`**
  - **`UNVERIFIED`**: **`1`** (`UAT-CMP-03b` P1 Windows 10), plus P2 post-reboot Cold Startup (`BLOCKED`) and Internet SmartScreen reputation (`UNVERIFIED`).
- **Recommendation**: **`GO` (for `v1.2.0` release preparation)** — All **`19/19` P0** gates (including Clean Windows `UAT-CLN-01` & `UAT-CLN-02` offline under Standard user without `.NET 10`) passed with `0 FAIL`.
- **Target Release Version (pending owner approval)**: **`v1.2.0`** (Obsidian Edition) — compared to public `v1.1.0` (`2026-11-27`, ZIP `775ae9e0...`), `main` (`f29d2d0`) introduces the full Obsidian Edition UI redesign, independent Settings/About panel, `ObsidianConfirmDialog` with watchdog-synced 15s countdown and restore-failure exit confirmation, accurate `ViewportGeometry` preview, elevated-game guard fixes, and hardened release packaging. *(Note: bumping to `v1.2.0` will generate a new binary and SHA-256 that must be re-verified on snapshot `Clean-Windows-Baseline` before publishing.)*
