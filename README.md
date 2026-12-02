<div align="center">
  <img src="docs/assets/logo.svg" alt="PT ViewScale Logo" width="88" height="88" />
  <h1>PT ViewScale</h1>
  <p><strong>v1.5.0 · Obsidian Edition</strong> — <em>Your screen. Your rules. 視野を広げる。</em></p>
  <p>
    Lightweight Windows x64 display &amp; borderless viewport utility for <strong>Play Together</strong>, <strong>Valorant</strong>, and custom games — built strictly on standard Win32 APIs with independent crash-recovery watchdogs.
  </p>
  <p>
    <a href="https://github.com/biuham/PT-ViewScale/releases/latest">
      <img src="https://img.shields.io/github/v/release/biuham/PT-ViewScale?label=Release&amp;color=0284C7&amp;style=flat-square" alt="Latest Release" />
    </a>
    <a href="https://pt-viewscale.vercel.app/">
      <img src="https://img.shields.io/badge/Website-pt--viewscale.vercel.app-0E1B2B?style=flat-square" alt="Official Website" />
    </a>
    <img src="https://img.shields.io/badge/Platform-Windows%20x64-0E1B2B?style=flat-square" alt="Windows x64" />
    <img src="https://img.shields.io/badge/.NET-10%20Portable-0E1B2B?style=flat-square" alt=".NET 10 Portable" />
    <img src="https://img.shields.io/badge/UI-VI%20%7C%20EN-0E1B2B?style=flat-square" alt="Bilingual UI" />
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/License-MIT-0E1B2B?style=flat-square" alt="MIT License" />
    </a>
  </p>
  <p>
    <a href="https://pt-viewscale.vercel.app/"><strong>Website</strong></a>
    · <a href="https://github.com/biuham/PT-ViewScale/releases/latest"><strong>Download Latest</strong></a>
    · <a href="#features">Features</a>
    · <a href="#quick-start">Quick Start</a>
    · <a href="#safety--transparency">Safety</a>
    · <a href="#build-from-source">Build</a>
  </p>
</div>

| Play Together — Viewport, Frame Hold & Mini Mode | Valorant — Monitor Picker & True Stretched | Custom Game — Window Selector |
| :---: | :---: | :---: |
| ![Play Together viewport, Frame Hold and Mini Mode](web/assets/app-playtogether.png) | ![Valorant Monitor Picker](web/assets/app-valorant.png) | ![Custom Game window selector](web/assets/app-custom.png) |

---

## Features

| Mode | What it does | Safety & Recovery |
|---|---|---|
| **Play Together** | Applies a centered borderless ultrawide viewport without touching desktop resolution (`64:9`, `16:3`, `32:9`, custom `Width × Height`, live preview). Includes **Frame Hold** (opt-in, default OFF) to hold and resume the windowed game frame with a single hotkey (default `` ` ``). | Snapshots original window style, rect, and placement; `--viewport-watchdog` and independent `--frame-hold-watchdog` automatically restore on exit, focus change, or crash. |
| **Valorant** | Multi-monitor scan, `CDS_TEST`-verified `4:3` / `5:4` / `16:10` modes at highest `Hz`, temporary switch (no registry writes), and built-in **NVIDIA / AMD / Intel** GPU scaling guide. | 15-second confirm countdown with auto-revert, `--display-watchdog` crash rollback, and optional auto-restore on game exit. |
| **Custom Game** | Lists running windows with automatic Admin/UIPI detection. Supports **Borderless Viewport** or **Display Resolution + Hz** with optional auto-restore on exit. | Strict 3-tab mutual exclusion (one active session at a time) and global emergency restore (`Ctrl+Alt+R`). |

### New in v1.5.0 — The Precision Update

*More precision. More control.*

- **Focus Mode (Cursor Confinement):** Optional, default-OFF cursor confinement supporting **Free Cursor**, **Lock to Game** (client area), and **Lock to Monitor** with configurable hotkey (`Ctrl+Alt+F`). Supports Play Together and compatible Custom Game windows; never auto-relocks after release, respects external `ClipCursor` confinement, and pairs with an independent `--cursor-watchdog` crash-recovery process plus Emergency Restore (`Ctrl+Alt+R`).
- **Game Window Inspector:** Read-only Win32 window inspection window from the header showing window identity (HWND/PID/process/class), live schematic geometry preview, Display & DPI, cursor clip state, and per-feature eligibility diagnostics (`Wide View`, `Mini Mode`, `Frame Hold`, `Smart Snap`, `Display Mode`, `Focus Mode`). Supports Snapshot / Live Monitoring (default OFF), Pick Window, and local TXT/JSON diagnostics export with title redaction on by default.
- **Refined Obsidian Workspace:** Adaptive `1440 × 900 DIP` startup layout with enlarged viewport schematic, unified `Frame Hold | Focus Mode | Mini Mode` card row, full Focus Mode controls in Custom Game, dedicated Focus Mode section in **Settings → Shortcuts**, and full VI/EN localization.
- **Known Limitations:** Focus Mode does not support Valorant or Exclusive Fullscreen in this release; physical multi-monitor hardware remains unverified; Inspector does not infer FPS or internal render resolution from window geometry.

### New in v1.4.1 — Smart Snap Enhancement

*Your window. Right where you want it.*

- **Smart Snap (Mini Mode):** Five predefined window positions (`Top Left`, `Top Right`, `Center`, `Bottom Left`, `Bottom Right`), **Last Position** memory, and optional **Magnetic Snap** for automatic edge alignment.
- **Live Repositioning & DPI Awareness:** Reposition the active Mini Mode window without restarting Mini Mode, with DPI-aware positioning and monitor working-area support in Vietnamese and English.
- **Compatibility:** Preserves existing Mini Mode, Frame Hold, Wide View, Valorant, Custom Game, Emergency Restore, and independent watchdog recovery. Physical multi-monitor Smart Snap verification remains unverified.

### New in v1.4.0 — The Workspace Update

**More control. More freedom.**

- **Mini Mode (Play Together):** Resize and pin the original game window, with direct mouse and keyboard interaction when focused. Choose Small, Medium, Large or Custom. Toggle with `Ctrl+Alt+M` (configurable) or restore from the app. Requires a supported windowed mode; restore Wide View before using Mini Mode. An independent watchdog restores the original window if PT ViewScale exits unexpectedly.
- **Monitor Picker (Valorant):** Detect the game display automatically or choose it manually, identify displays, and select resolution and refresh rate for the selected display. Physical multi-monitor behavior has not been fully verified.
- **Refined Obsidian workspace:** The Custom Game selector shows application icons and window details. Settings cards adapt to the window width and include bilingual shortcuts, updates and diagnostics.

### Frame Hold (introduced in v1.3.0)

- **One-Key Frame Hold (Play Together · Steam):** Hold and resume the game window frame with a single configurable hotkey (default `` ` `` — key below `Esc`, customizable in **Settings → Shortcuts**). Disabled by default.
- **Windowed Mode Only:** Available exclusively when Play Together (Steam) is running in windowed mode with a standard title bar (not fullscreen or borderless). Frame Hold is a local window control and does not pause the game server.
- **Automatic Release & Emergency Restore:** Automatically releases when switching applications (`Alt+Tab`), minimizing, or closing the game; also integrated with global **Emergency Restore** (`Ctrl+Alt+R`).
- **Independent Recovery Watchdog:** Dedicated `--frame-hold-watchdog` process ensures clean release even if the UI terminates unexpectedly.
- **Adaptive Startup Layout:** DPI-aware startup sizing fits the full Obsidian interface cleanly without clipping or scrolling, with backward-compatible window bounds persistence.

### Highlights

- **Personal Presets & Tray Sync:** Save up to 5 custom presets per tab (`+ Save`) and switch directly from the system tray.
- **Rebindable Global Hotkeys:** Click the footer shortcuts (`Ctrl+Alt+Z` toggle, `Ctrl+Alt+R` emergency restore) to rebind with conflict detection.
- **Instant Bilingual UI (`VI | EN`):** Switch Vietnamese / English live from Settings → General across all tabs, dialogs, and tray menus.
- **Zero-Idle Footprint:** Adaptive timer pauses (`~0% CPU`) while idle in the tray; optional **Start with Windows (`--tray`)**.
- **Built-in Update Check & Diagnostics:** On-demand GitHub Releases check and 1-click sanitized diagnostic report export.

---

## Quick Start

1. From [**Releases**](https://github.com/biuham/PT-ViewScale/releases/latest), download **`PTViewScale-v1.4.0-win-x64.zip`** *(recommended, portable single-file ZIP with `PTViewScale.exe`, `README.md`, and `LICENSE`)* or **`PTViewScale-v1.4.0-win-x64-net10.zip`** *(requires [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0))*.
2. *(Optional)* Verify the download against `SHA256SUMS.txt`:
   ```powershell
   Get-FileHash .\PTViewScale-v1.4.0-win-x64.zip -Algorithm SHA256
   ```
3. Extract and run **`PTViewScale.exe`**. The recommended ZIP includes the runtime.
   > **SmartScreen notice:** Because this open-source release is unsigned, Windows may show *"Windows protected your PC"* on first launch. Click **More info → Run anyway**.

### Usage

- **Play Together (Viewport):** Open the game in Windowed mode → pick a preset or enter custom dimensions → click **Enable wide view** (or `Ctrl+Alt+Z`).
- **Play Together (Frame Hold):** Keep Play Together (Steam) in Windowed mode with a title bar → turn on **Frame Hold** → press `` ` `` (or your custom hotkey) to hold or resume. Press `Ctrl+Alt+R` anytime for Emergency Restore.
- **Valorant:** Pick monitor, resolution (`4:3` / `5:4`), and highest `Hz` → click **Apply** → confirm within 15 seconds.
- **Custom Game:** Click **Rescan**, pick a running game window, choose **Borderless** or **Resolution + Hz**, and apply.

---

## Safety & Transparency

- **Standard Win32 APIs only:** `EnumDisplaySettingsW`, `ChangeDisplaySettingsExW` (`flags = 0`, never `CDS_UPDATEREGISTRY`), `SetWindowPos`, `SetWindowLongPtr`, and `RegisterHotKey`.
- **Zero game tampering:** No DLL injection, no memory read/write, no game file modification, and no anti-cheat bypass.
- **Crash-safe recovery:** Separate watchdog child processes automatically restore your window or display if the UI exits unexpectedly.
- **Diagnostics:** Logs live at `%LOCALAPPDATA%\PTViewScale\logs\ptviewscale.log`. Click **Export diagnostics** (app or tray) for a username-redacted report to attach to a [GitHub Issue](https://github.com/biuham/PT-ViewScale/issues).
- **Disclaimer:** Users are responsible for complying with each game publisher's Terms of Service.

---

## Build from Source

Requires **Windows 11 x64** *(verified; Windows 10 x64 compatible, untested)* and **.NET 10 SDK (x64)**.

```powershell
# Build Release
dotnet build src/PTViewScale/PTViewScale.csproj -c Release

# Package portable single-file release (.zip + SHA256SUMS.txt)
powershell -ExecutionPolicy Bypass -File tools/build-release.ps1
```

<details>
<summary>Automated Verification</summary>

```powershell
powershell -ExecutionPolicy Bypass -File tests/poc-readonly-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/app-viewport-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/app-valorant-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/viewport-geometry-check.ps1
powershell -ExecutionPolicy Bypass -File tests/viewport-admin-close-check.ps1
```

</details>

---

## License

Released under the [MIT License](LICENSE).
