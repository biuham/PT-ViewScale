<div align="right">
  <strong>English</strong> · <a href="README.vi.md">Tiếng Việt</a>
</div>

<div align="center">
  <img src="docs/assets/readme-banner.svg" alt="PT ViewScale v1.6.0 — Your screen. Your rules. Obsidian Edition" width="100%" />

  <p><a href="https://github.com/biuham/PT-ViewScale/releases/tag/v1.6.0"><img src="https://img.shields.io/badge/Release-v1.6.0-2D5E52?style=flat-square&amp;labelColor=14171D" alt="Release v1.6.0" /></a> <img src="https://img.shields.io/badge/Platform-Windows%20x64-2B3440?style=flat-square&amp;labelColor=14171D" alt="Windows x64" /> <img src="https://img.shields.io/badge/.NET-10-2B3440?style=flat-square&amp;labelColor=14171D" alt=".NET 10" /> <img src="https://img.shields.io/badge/UI-VI%20%2F%20EN-2B3440?style=flat-square&amp;labelColor=14171D" alt="UI VI / EN" /> <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-2B3440?style=flat-square&amp;labelColor=14171D" alt="MIT License" /></a></p>

  <p><a href="https://github.com/biuham/PT-ViewScale/releases/tag/v1.6.0"><strong>Download v1.6.0</strong></a> · <a href="https://pt-viewscale.vercel.app/">Official Website</a> · <a href="#quick-start">Quick Start</a> · <a href="CHANGELOG.md">Changelog</a></p>
</div>

---

<p align="center">
  <strong>PT ViewScale</strong> — Open-source Windows x64 utility for borderless viewport scaling, real-window pinning, temporary display control, manual cursor confinement, and read-only Win32 window diagnostics.
</p>

<details>
<summary>Table of Contents</summary>

- [Product Overview](#product-overview)
- [Application Screenshots](#application-screenshots)
- [Core Features](#core-features)
- [What's New in v1.6.0](#whats-new-in-v160)
- [Feature Compatibility Matrix](#feature-compatibility-matrix)
- [Download & Installation](#download--installation)
- [Quick Start](#quick-start)
- [Keyboard Shortcuts](#keyboard-shortcuts)
- [Safety, Privacy & Recovery](#safety-privacy--recovery)
- [Known Limitations](#known-limitations)
- [Official Website & Interactive Demos](#official-website--interactive-demos)
- [Build from Source](#build-from-source)
- [Contributing & Issue Reporting](#contributing--issue-reporting)
- [License](#license)

</details>

---

## Product Overview

**PT ViewScale** (`v1.6.0 — Ambient Dimmer & Quick Command Switcher`, *Obsidian Edition*) is a free, open-source, portable Windows x64 utility built strictly on standard Win32 APIs and .NET 10. Every viewport change, display switch, frame hold, cursor lock, and ambient backdrop is backed by snapshot restoration, an emergency restore hotkey (`Ctrl+Alt+R`), and independent crash-recovery watchdogs.

> PT ViewScale is an independent third-party open-source project and is not affiliated with or endorsed by HAEGIN, Play Together, Riot Games, or Valorant.

---

## Application Screenshots

Real captures from **PT ViewScale v1.6.0 (Obsidian Edition)** on Windows x64 *(personal window titles redacted)*:

| Play Together — Wide View, Ambient Dimmer, Frame Hold, Focus & Mini Mode | Valorant — Monitor Picker & True Stretched |
| :---: | :---: |
| ![Play Together Workspace v1.6.0](web/assets/app-playtogether.webp) | ![Valorant Workspace v1.6.0](web/assets/app-valorant.webp) |
| **Custom Game — Window Selector & Focus Mode** | **Game Window Inspector — Read-Only Win32 Diagnostics** |
| ![Custom Game Workspace v1.6.0](docs/assets/app-custom.webp) | ![Game Window Inspector v1.6.0](web/assets/app-inspector.webp) |

---

## Core Features

- **Wide View (Borderless Viewport):** Centered borderless ultrawide frame (`64:9`, `16:3`, `32:9`, or custom `Width × Height`) without modifying native desktop resolution, with a live visual and technical preview.
- **Mini Mode:** Resize and pin the real Play Together window (`Small 480×270`, `Medium 640×360`, `Large 960×540`, or custom) with Always on Top and direct mouse/keyboard input when focused.
- **Smart Snap:** Snap an active Mini Mode window to five screen positions (`Top Left`, `Top Right`, `Center`, `Bottom Left`, `Bottom Right`), remember **Last Position**, and align edges with **Magnetic Snap**.
- **Frame Hold:** Opt-in, default-OFF local window frame hold for windowed Play Together (Steam) via a single hotkey (default `` ` ``), with automatic release on focus loss or minimize.
- **Focus Mode (Cursor Confinement):** Opt-in, default-OFF Win32 `ClipCursor` confinement (`Free Cursor`, `Lock to Game`, `Lock to Monitor`) with manual activation, no auto-relock, and external clip conflict detection.
- **Monitor Picker:** Automatically detect or manually choose the target display in Valorant, identify monitors on-screen, and list `CDS_TEST`-verified modes per display.
- **True Stretched Display Mode:** Temporary `4:3` / `5:4` / `16:10` mode switching at highest `Hz` (no registry writes), 15-second confirm rollback, and NVIDIA / AMD / Intel GPU scaling guidance.
- **Custom Game:** Scan running windows with app icons and Admin/UIPI detection; apply a Borderless frame or temporary Display Resolution + Hz, plus Focus Mode on compatible windows.
- **Game Window Inspector:** Read-only Win32 diagnostics window showing Window Identity (`HWND`, `PID`, process, class), Mode, Geometry, Display & DPI, Cursor State, and per-feature eligibility.
- **Ambient Dimmer (Focus Backdrop):** Optional, default-OFF dark Obsidian backdrop (`#090C10`, `10%–95%` opacity, click-through) placed immediately behind the game window during Wide View or Custom Borderless via Win32 `SetWindowPos`, automatically hidden on minimize, Mini Mode, Restore, or exit.
- **Quick Command Switcher (`Ctrl+Alt+Space`):** Spotlight-style floating Obsidian command palette with diacritic-insensitive search and `1–9` instant run for Wide View/saved presets, Mini Mode/Smart Snap, Focus Mode, Ambient Dimmer, Inspector, and Emergency Restore.
- **Personal Presets & Customizable Hotkeys:** Save up to 5 presets per workspace tab (synced with the system tray) and rebind all 6 global shortcuts with conflict validation.
- **Emergency Restore & Independent Watchdogs:** Global `Ctrl+Alt+R` plus dedicated child watchdogs (`--viewport-watchdog`, `--display-watchdog`, `--frame-hold-watchdog`, `--cursor-watchdog`) for crash-safe recovery.
- **Local Diagnostics & VI / EN Localization:** Export sanitized local TXT/JSON reports (username and title redaction) and switch Vietnamese / English live across all screens and tray menus.

---

## What's New in v1.6.0

**v1.6.0 — Ambient Dimmer & Quick Command Switcher** (*Obsidian Edition*) builds on `v1.5.2` with:

- **Ambient Dimmer (Focus Backdrop):** Optional dark Obsidian backdrop (`#090C10`, `10%–95%` opacity, default OFF, click-through) placed behind your game window during Wide View or Custom Borderless via Win32 `SetWindowPos`, automatically hidden on minimize, Mini Mode, Restore, or exit.
- **Quick Command Switcher (`Ctrl+Alt+Space`):** Spotlight-style floating command palette with Vietnamese diacritic-insensitive search, `1–9` instant run, saved presets, Mini Mode/Smart Snap, Focus Mode, Ambient Dimmer presets, Inspector, and Emergency Restore. Auto-releases Focus Mode cursor confinement before opening.
- **Upgraded 3-Tab Icons & Single Confirmation Dialog:** Embedded Play Together official logo (tab + card header) matching Valorant's symmetry, crisp filled Gamepad icon for Custom Game, custom dark Obsidian controls, and removed the duplicate background banner behind the Display Mode confirmation modal.

See [CHANGELOG.md](CHANGELOG.md) for the complete release history (`v1.6.0` → `v1.0.0`).

---

## Feature Compatibility Matrix

Verified against `FeatureEligibilityService.cs` in **v1.6.0**:

| Feature | Play Together | Valorant | Custom Game | Notes |
|---|:---:|:---:|:---:|---|
| **Wide View (Borderless)** | Supported | — | Supported | Windowed / borderless targets only; keeps native resolution |
| **Ambient Dimmer** | Supported | — | Supported | OFF by default; active during Wide View or Custom Borderless; auto-hides on minimize/Mini Mode/restore |
| **Quick Command Switcher** | Supported | Supported | Supported | Global `Ctrl+Alt+Space` palette; auto-releases Focus Mode `ClipCursor` before opening |
| **Mini Mode** | Supported | — | — | Play Together (Steam) windowed; restore Wide View first |
| **Smart Snap** | Supported | — | — | Requires active Mini Mode; physical multi-monitor unverified |
| **Frame Hold** | Supported | — | — | Play Together (Steam) windowed with title bar; OFF by default |
| **Focus Mode** | Supported | — | Supported | OFF by default; manual lock; unsupported for Valorant in v1.6.0 |
| **Monitor Picker** | — | Supported | — | Auto-detect or manual selection + Identify overlay |
| **True Stretched / Display Mode** | — | Supported | Supported | Temporary `CDS_TEST` mode with 15s rollback; GPU scaling required |
| **Personal Presets** | Supported | Supported | Supported | Up to 5 saved presets per tab |
| **Emergency Restore & Watchdogs** | Supported | Supported | Supported | Global `Ctrl+Alt+R` + independent recovery watchdogs |

> **About Game Window Inspector:** Game Window Inspector is a **read-only diagnostic tool** launched from the header — it is **not** an independent game workspace and does not modify any game window. It inspects any eligible running Win32 window across Play Together, Valorant, and Custom Game.

---

## Download & Installation

Official v1.6.0 packages from [GitHub Releases](https://github.com/biuham/PT-ViewScale/releases/tag/v1.6.0):

| Package | Size | Requirement |
|---|---:|---|
| [`PTViewScale-v1.6.0-win-x64.zip`](https://github.com/biuham/PT-ViewScale/releases/download/v1.6.0/PTViewScale-v1.6.0-win-x64.zip) | 72.75 MiB | **Recommended**, portable self-contained ReadyToRun (no runtime install needed) |
| [`PTViewScale-v1.6.0-win-x64-net10.zip`](https://github.com/biuham/PT-ViewScale/releases/download/v1.6.0/PTViewScale-v1.6.0-win-x64-net10.zip) | 0.57 MiB | Requires [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0) |

*(A standalone [`PTViewScale.exe`](https://github.com/biuham/PT-ViewScale/releases/download/v1.6.0/PTViewScale.exe) and [`SHA256SUMS.txt`](https://github.com/biuham/PT-ViewScale/releases/download/v1.6.0/SHA256SUMS.txt) are also published on the v1.6.0 release page.)*

**Official links:**
- Official Website: https://pt-viewscale.vercel.app/
- Release v1.6.0: https://github.com/biuham/PT-ViewScale/releases/tag/v1.6.0
- Latest Release: https://github.com/biuham/PT-ViewScale/releases/latest

### Verify SHA-256 Checksum

Before running the executable, verify that your downloaded archive matches `SHA256SUMS.txt`:

```powershell
Get-FileHash .\PTViewScale-v1.6.0-win-x64.zip -Algorithm SHA256
```

Expected SHA-256 for `PTViewScale-v1.6.0-win-x64.zip`:

```text
da3e0e47337f9972660a0ee9c2e05bdb26992355eafe0114a5ed13781be78570
```

You can also verify locally in your browser using the **SHA-256 Verifier** on [pt-viewscale.vercel.app](https://pt-viewscale.vercel.app/#verify). It computes hashes client-side via Web Crypto API — files are never uploaded.

> **Integrity vs. Safety:** A matching SHA-256 checksum confirms the file matches the official GitHub Release artifact and was not altered in transit. It does **not** by itself prove a program is universally safe.
>
> **Windows SmartScreen:** Because PT ViewScale is an unsigned open-source build, Windows SmartScreen may show a warning on first launch. Always verify the download source (`github.com/biuham/PT-ViewScale/releases`) and SHA-256 checksum before deciding to run the application.

---

## Quick Start

1. Download and extract **`PTViewScale-v1.6.0-win-x64.zip`** into any folder, then launch **`PTViewScale.exe`**.
2. Choose your workflow:
   - **Play Together (Wide View):** Launch Play Together in **Windowed** mode → pick a preset (`64:9`, `16:3`, `32:9`) or custom dimensions → click **Enable wide view** (`Ctrl+Alt+Z`).
   - **Play Together (Mini Mode & Smart Snap):** Restore Wide View if active → choose a Mini Mode size → click **Enable Mini Mode** (`Ctrl+Alt+M`) → open **Position** to snap the window.
   - **Play Together (Frame Hold):** Keep the game in Windowed mode with a title bar → enable **Frame Hold** → press `` ` `` to hold or resume.
   - **Valorant (True Stretched):** Select your monitor, pick a `4:3` / `5:4` resolution and highest `Hz`, click **Apply**, and confirm within 15 seconds. Enable Full-screen scaling in your GPU driver using the built-in guide.
   - **Custom Game:** Click **Rescan**, select a running game window, choose **Borderless frame** or **Display resolution + Hz**, optionally configure **Focus Mode**, and click **Apply**.
   - **Focus Mode (Play Together / Custom Game):** Enable **Focus Mode**, choose `Lock to Game` or `Lock to Monitor`, focus the target window, and press `Ctrl+Alt+F`.
   - **Game Window Inspector:** Click **Window Inspector** in the header to inspect window geometry, DPI, cursor state, and feature eligibility without modifying any window.
3. Press **`Ctrl+Alt+R`** at any time for **Emergency Restore**.

---

## Keyboard Shortcuts

Default global shortcuts verified against `ViewportSession.cs`:

| Feature | Default Shortcut |
|---|---|
| **Wide View** | `Ctrl + Alt + Z` |
| **Mini Mode** | `Ctrl + Alt + M` |
| **Frame Hold** | `` ` `` *(Backtick)* |
| **Focus Mode** | `Ctrl + Alt + F` |
| **Quick Command Switcher** | `Ctrl + Alt + Space` |
| **Emergency Restore** | `Ctrl + Alt + R` |

All six shortcuts can be customized in **Settings → Shortcuts** with conflict validation. Each feature shortcut activates only when the target window satisfies that feature's eligibility conditions (for example, Frame Hold requires windowed Play Together with a title bar; Focus Mode requires a supported foreground window).

---

## Safety, Privacy & Recovery

- **Standard Win32 APIs only:** Uses `EnumDisplaySettingsW`, `ChangeDisplaySettingsExW` (`flags = 0`, never `CDS_UPDATEREGISTRY`), `SetWindowPos`, `SetWindowLongPtr`, `RegisterHotKey`, `ClipCursor`, `GetClipCursor`, `GetWindowInfo`, and `DwmGetWindowAttribute`.
- **Zero game tampering:** No DLL injection, no game memory reading/writing, no game file modification, and no anti-cheat bypass.
- **Independent crash-recovery watchdogs:** Dedicated watchdog child processes monitor the main app and restore window geometry, display mode, Frame Hold, or cursor clip if the main process exits unexpectedly.
- **15-second display rollback:** Temporary display mode switches automatically revert if unconfirmed within 15 seconds.
- **Safe defaults:** **Focus Mode** and **Frame Hold** are **OFF by default**. Focus Mode requires explicit activation, never auto-relocks after release, and yields to external `ClipCursor` confinement.
- **Read-only diagnostics & local export:** Game Window Inspector is strictly read-only. Logs (`%LOCALAPPDATA%\PTViewScale\logs\ptviewscale.log`) and exported diagnostics (TXT/JSON, with window title redaction enabled by default) stay strictly local and are never uploaded.
- **Desktop app telemetry vs. Website analytics:** The **PT ViewScale desktop app** collects **no telemetry** and makes no background network calls (only an optional, user-triggered GitHub Releases update check). The **official website** (`pt-viewscale.vercel.app`) uses privacy-focused **Vercel Web Analytics** for aggregate page-view metrics only.
- **Responsibility notice:** PT ViewScale does not claim to be "100% anti-cheat safe" or compatible with every game. Users are responsible for complying with each game publisher's Terms of Service.

---

## Known Limitations

- **Windows 10:** Primary verification was performed on Windows 11 x64 (`2560 × 1600`, `150% DPI`). Windows 10 x64 compatibility is expected via standard Win32/.NET 10 APIs but has not been fully verified on Windows 10 hardware.
- **Physical multi-monitor hardware:** Monitor Picker, Smart Snap, Focus Mode confinement, and Ambient Dimmer have not been fully verified on physical multi-monitor hardware in this release cycle.
- **Valorant Focus Mode:** Focus Mode is **not supported** for Valorant in v1.6.0.
- **Exclusive Fullscreen vs. Windowed mode:** Borderless viewport, Mini Mode, Frame Hold, and Focus Mode require compatible windowed or borderless modes; Exclusive Fullscreen windows are outside support.
- **Frame Hold scope:** Frame Hold only holds the local game window frame — it does **not** pause the game server or network state.
- **Viewport geometry vs. FOV:** Changing window aspect ratio or display resolution does not guarantee a specific field of view (FOV); camera projection depends on each game's engine.

---

## Official Website & Interactive Demos

Visit **[pt-viewscale.vercel.app](https://pt-viewscale.vercel.app/)** (*Obsidian Titanium × Obsidian Horizon*):

![PT ViewScale Official Website — Obsidian Horizon](docs/assets/website-obsidian-horizon.webp)

- **Obsidian Horizon Hero** with interactive **Live Viewport** geometry preview.
- **Before / After Comparison** slider and **Game Workspace Demos** (Play Together, Valorant, Custom Game).
- **Interface Showcase** with real v1.6.0 EN/VI desktop captures and **Window Inspector Preview**.
- **Smart Sticky Navigation**, **Compact Download Panel**, **Client-Side SHA-256 Verifier**, and live **VI / EN** toggle.

> **Important notes:** All browser demos simulate the interface and framing geometry only — they never modify your real display or windows.

<details>
<summary>Production Website Lighthouse Snapshot (Measured 2026-12-02)</summary>

Measured on `https://pt-viewscale.vercel.app/` across 3 Desktop and 3 Mobile runs at deployment time on **2026-12-02** *(point-in-time snapshot, not live telemetry)*:

| Category | Desktop | Mobile |
|---|---:|---:|
| Performance | 99 | 97 |
| Accessibility | 100 | 100 |
| Best Practices | 100 | 100 |
| SEO | 100 | 100 |

</details>

---

## Build from Source

Requires **Windows 11 x64** *(verified; Windows 10 x64 expected via standard Win32/.NET 10 APIs, not fully verified)* and **.NET 10 SDK (x64)**.

```powershell
# Build Release
dotnet build src/PTViewScale/PTViewScale.csproj -c Release

# Package portable single-file release (.zip + SHA256SUMS.txt)
powershell -ExecutionPolicy Bypass -File tools/build-release.ps1
```

<details>
<summary>Automated Verification Scripts</summary>

```powershell
powershell -ExecutionPolicy Bypass -File tests/poc-readonly-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/app-viewport-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/app-valorant-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/viewport-geometry-check.ps1
powershell -ExecutionPolicy Bypass -File tests/viewport-admin-close-check.ps1
```

</details>

---

## Contributing & Issue Reporting

- **Bug reports & feature requests:** Open a [GitHub Issue](https://github.com/biuham/PT-ViewScale/issues) with your Windows version, display resolution/DPI, and reproduction steps.
- **Attaching diagnostics:** Use **Export diagnostics** (Settings or system tray) or **Window Inspector → Export Report** (with **Redact window title** enabled) to attach a sanitized local report.
- **Pull requests:** Fork the repository, create a focused branch, verify your changes, and open a PR against `main`.

---

## License

Released under the [MIT License](LICENSE).
