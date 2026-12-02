<div align="right">
  <strong>English</strong> · <a href="README.vi.md">Tiếng Việt</a>
</div>

<div align="center">
  <img src="docs/assets/readme-banner.svg" alt="PT ViewScale — Your screen. Your rules." width="100%" />

  <p><strong>PT ViewScale</strong> · <strong>Your screen. Your rules.</strong> · 視野を広げる。</p>

  <p>
    <a href="https://github.com/biuham/PT-ViewScale/releases/tag/v1.5.0">
      <img src="https://img.shields.io/badge/Release-v1.5.0-7BB7A8?style=flat-square&amp;labelColor=14171D" alt="Release v1.5.0" />
    </a>
    <a href="https://pt-viewscale.vercel.app/">
      <img src="https://img.shields.io/badge/Website-pt--viewscale.vercel.app-202630?style=flat-square&amp;labelColor=14171D" alt="Official Website" />
    </a>
    <img src="https://img.shields.io/badge/Platform-Windows%20x64-202630?style=flat-square&amp;labelColor=14171D" alt="Windows x64" />
    <img src="https://img.shields.io/badge/.NET-10%20Portable-202630?style=flat-square&amp;labelColor=14171D" alt=".NET 10 Portable" />
    <img src="https://img.shields.io/badge/UI-VI%20%7C%20EN-202630?style=flat-square&amp;labelColor=14171D" alt="Bilingual UI VI | EN" />
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/License-MIT-202630?style=flat-square&amp;labelColor=14171D" alt="MIT License" />
    </a>
  </p>

  <p>
    <a href="https://pt-viewscale.vercel.app/"><strong>Official Website</strong></a>
    · <a href="https://github.com/biuham/PT-ViewScale/releases/latest"><strong>Download v1.5.0</strong></a>
    · <a href="#core-features">Features</a>
    · <a href="#feature-compatibility-matrix">Compatibility</a>
    · <a href="#quick-start">Quick Start</a>
    · <a href="#safety-privacy--recovery">Safety</a>
    · <a href="CHANGELOG.md">Changelog</a>
  </p>
</div>

---

## Product Overview

**PT ViewScale** (`v1.5.0 — The Precision Update`, *Obsidian Edition*) is a free, open-source, portable Windows x64 utility for borderless viewport scaling, real-window pinning, temporary display mode control, manual cursor confinement, and read-only Win32 window diagnostics.

Built strictly on standard Win32 APIs and .NET 10, PT ViewScale focuses on predictable behavior and safe recovery: every viewport change, display switch, frame hold, and cursor lock is backed by snapshot restoration, an emergency restore hotkey, and independent crash-recovery watchdogs.

> PT ViewScale is an independent third-party open-source project and is not affiliated with or endorsed by HAEGIN, Play Together, Riot Games, or Valorant.

---

## Application Screenshots

Real captures from **PT ViewScale v1.5.0 (Obsidian Edition)** on Windows x64 *(personal window titles redacted)*:

| Play Together — Wide View, Frame Hold, Focus Mode & Mini Mode | Valorant — Monitor Picker & True Stretched |
| :---: | :---: |
| ![Play Together Workspace v1.5.0](web/assets/app-playtogether.webp) | ![Valorant Workspace v1.5.0](web/assets/app-valorant.webp) |
| **Custom Game — Window Selector & Focus Mode** | **Game Window Inspector — Read-Only Win32 Diagnostics** |
| ![Custom Game Workspace v1.5.0](docs/assets/app-custom.webp) | ![Game Window Inspector v1.5.0](web/assets/app-inspector.webp) |

---

## Core Features

- **Wide View (Borderless Viewport):** Apply a centered borderless ultrawide frame (`64:9`, `16:3`, `32:9`, or custom `Width × Height`) without modifying your native desktop resolution, backed by a live visual and technical schematic preview.
- **Mini Mode:** Resize and pin the actual Play Together game window (`Small 480×270`, `Medium 640×360`, `Large 960×540`, or custom) with Always on Top and direct mouse/keyboard input when focused.
- **Smart Snap:** Snap an active Mini Mode window to five screen positions (`Top Left`, `Top Right`, `Center`, `Bottom Left`, `Bottom Right`), remember the **Last Position**, and optionally align edges with **Magnetic Snap**.
- **Frame Hold:** Opt-in, default-OFF local window frame hold for windowed Play Together (Steam) with a single hotkey (default `` ` ``), automatic release on focus loss or minimize, and independent watchdog cleanup.
- **Focus Mode (Cursor Confinement):** Opt-in, default-OFF Win32 `ClipCursor` confinement with three modes (`Free Cursor`, `Lock to Game`, `Lock to Monitor`), manual activation, no auto-relock, external clip conflict detection, and independent cursor recovery watchdog.
- **Monitor Picker:** Automatically detect or manually choose the target display in Valorant, identify screens on-display, and list `CDS_TEST`-verified modes for that monitor.
- **True Stretched Display Mode:** Temporary `4:3` / `5:4` / `16:10` display mode switching at highest available `Hz` (no registry writes), paired with a 15-second confirm rollback and built-in NVIDIA / AMD / Intel GPU scaling guidance.
- **Custom Game:** Scan running windows with application icons and Admin/UIPI awareness, then apply a Borderless frame or temporary Display Resolution + Hz, plus Focus Mode on compatible windows.
- **Game Window Inspector:** Read-only Win32 inspection window reporting Window Identity (`HWND`, `PID`, process, class), Window Mode, Window Geometry, Display & DPI, Cursor State, and per-feature eligibility diagnostics.
- **Personal Presets:** Save up to 5 personal presets per workspace tab and switch directly from the app or system tray.
- **Customizable Hotkeys:** Rebind all five global shortcuts in **Settings → Shortcuts** with automatic conflict validation.
- **Emergency Restore:** Single global shortcut (`Ctrl+Alt+R`) that immediately restores active viewport, display mode, Frame Hold, Mini Mode, and Focus Mode states.
- **Independent Recovery Watchdogs:** Dedicated child watchdog processes (`--viewport-watchdog`, `--display-watchdog`, `--frame-hold-watchdog`, `--cursor-watchdog`) restore your window, display, or cursor if the main UI terminates unexpectedly.
- **Local Diagnostics:** Export sanitized TXT/JSON diagnostic reports locally (with username and window title redaction) for troubleshooting or issue reports.
- **VI / EN Localization:** Live bilingual Vietnamese and English interface across all workspaces, settings, dialogs, and system tray menus.

---

## What's New in v1.5.0

**v1.5.0 — The Precision Update** (*Obsidian Edition*):

- **Focus Mode:** Manual Win32 cursor confinement (`Free Cursor`, `Lock to Game`, `Lock to Monitor`) with `Ctrl+Alt+F`, default OFF, no auto-relock, external clip detection, and `--cursor-watchdog`.
- **Game Window Inspector:** Read-only Win32 diagnostics window with aspect-accurate schematic preview, Snapshot and optional Live Monitoring (default OFF), Pick Window, and local TXT/JSON export with title redaction on by default.
- **Obsidian Workspace Refinement:** Adaptive `1440 × 900 DIP` startup layout, unified `Frame Hold | Focus Mode | Mini Mode` card row, Custom Game Focus Mode controls, and dedicated Focus Mode shortcuts settings.

See [CHANGELOG.md](CHANGELOG.md) for full release notes.

<details>
<summary>Previous Releases (v1.4.1 → v1.0.0)</summary>

- **v1.4.1 — Smart Snap Enhancement:** Added 5 preset snap positions, Last Position memory, Magnetic Snap, and DPI-aware live repositioning for Mini Mode.
- **v1.4.0 — The Workspace Update:** Introduced Mini Mode (`Ctrl+Alt+M`), Valorant Monitor Picker, Custom Game app icons, and responsive Settings.
- **v1.3.0 — Obsidian Edition:** Added opt-in Frame Hold (`` ` ``) for windowed Play Together (Steam) and adaptive DPI-aware startup sizing.
- **v1.2.0 — Obsidian Edition:** Introduced the Obsidian Edition visual system, Live Viewport Preview, Personal Presets, and VI/EN localization.
- **v1.1.0 & v1.0.0:** Initial public releases with Play Together borderless ultrawide viewport, Valorant True Stretched display switching with 15-second rollback, Custom Game support, and independent watchdogs.

</details>

---

## Feature Compatibility Matrix

Verified against `FeatureEligibilityService.cs` in **v1.5.0**:

| Feature | Play Together | Valorant | Custom Game | Notes |
|---|:---:|:---:|:---:|---|
| **Wide View (Borderless Viewport)** | Supported | — | Supported | Windowed / borderless targets only; keeps native desktop resolution |
| **Mini Mode** | Supported | — | — | Play Together (Steam) windowed mode; restore Wide View before enabling |
| **Smart Snap** | Supported | — | — | Requires active Mini Mode; physical multi-monitor unverified |
| **Frame Hold** | Supported | — | — | Play Together (Steam) windowed with standard title bar; OFF by default |
| **Focus Mode (Cursor Confinement)** | Supported | — | Supported | OFF by default; manual activation; unsupported for Valorant in v1.5.0 |
| **Monitor Picker** | — | Supported | — | Auto-detect or manual display selection + Identify overlay |
| **True Stretched / Display Mode** | — | Supported | Supported | Temporary `CDS_TEST`-verified mode with 15s rollback; GPU scaling required for stretch |
| **Personal Presets** | Supported | Supported | Supported | Up to 5 saved presets per tab |
| **Emergency Restore & Watchdogs** | Supported | Supported | Supported | Global `Ctrl+Alt+R` + independent recovery watchdog processes |

> **About Game Window Inspector:** Game Window Inspector is a **read-only diagnostic tool** launched from the header — it is **not** an independent game workspace and does not modify any game window. It can inspect any eligible running Win32 window across Play Together, Valorant, and Custom Game.

---

## Download & Installation

Official v1.5.0 packages from [GitHub Releases](https://github.com/biuham/PT-ViewScale/releases/tag/v1.5.0):

| Package | Size | Requirement |
|---|---:|---|
| [`PTViewScale-v1.5.0-win-x64.zip`](https://github.com/biuham/PT-ViewScale/releases/download/v1.5.0/PTViewScale-v1.5.0-win-x64.zip) | 66.5 MiB | **Recommended**, portable self-contained (no runtime install needed) |
| [`PTViewScale-v1.5.0-win-x64-net10.zip`](https://github.com/biuham/PT-ViewScale/releases/download/v1.5.0/PTViewScale-v1.5.0-win-x64-net10.zip) | 0.54 MiB | Requires [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0) |

*(A standalone [`PTViewScale.exe`](https://github.com/biuham/PT-ViewScale/releases/download/v1.5.0/PTViewScale.exe) and [`SHA256SUMS.txt`](https://github.com/biuham/PT-ViewScale/releases/download/v1.5.0/SHA256SUMS.txt) are also published on the v1.5.0 release page.)*

**Official links:**
- Website: https://pt-viewscale.vercel.app/
- Latest Release: https://github.com/biuham/PT-ViewScale/releases/latest
- Release v1.5.0: https://github.com/biuham/PT-ViewScale/releases/tag/v1.5.0

### Verify SHA-256 Checksum

Before running the executable, verify that your downloaded archive matches the official hash in `SHA256SUMS.txt`:

```powershell
Get-FileHash .\PTViewScale-v1.5.0-win-x64.zip -Algorithm SHA256
```

Expected SHA-256 for `PTViewScale-v1.5.0-win-x64.zip`:

```text
30cd6b4e5fa9d9e149c7addb9b493c636541fcb56008318fed55578a19b9cc5f
```

You can also verify your downloaded file directly in the browser using the **SHA-256 Verifier** on [pt-viewscale.vercel.app](https://pt-viewscale.vercel.app/#verify). It computes the hash completely client-side via Web Crypto API — your file is never uploaded.

> **Integrity vs. Safety:** A matching SHA-256 checksum confirms that the file is identical to the official GitHub Release artifact and was not altered in transit. It does **not** by itself prove that a program is universally safe.
>
> **Windows SmartScreen:** Because PT ViewScale is an unsigned open-source build, Windows SmartScreen may display a warning on first run. Always confirm you downloaded from `github.com/biuham/PT-ViewScale/releases` and verify the SHA-256 checksum before deciding to run the application.

---

## Quick Start

1. Download and extract **`PTViewScale-v1.5.0-win-x64.zip`** into any folder, then launch **`PTViewScale.exe`**.
2. Choose your workflow:
   - **Play Together (Wide View):** Launch Play Together in **Windowed** mode → choose a preset (`64:9`, `16:3`, `32:9`) or custom size → click **Enable wide view** or press `Ctrl+Alt+Z`.
   - **Play Together (Mini Mode & Smart Snap):** Restore Wide View if active → choose a Mini Mode size → click **Enable Mini Mode** (or `Ctrl+Alt+M`) → open **Position** to snap the window.
   - **Play Together (Frame Hold):** Keep the game in Windowed mode with a title bar → enable **Frame Hold** → press `` ` `` to hold or resume.
   - **Focus Mode (Play Together / Custom Game):** Enable **Focus Mode**, pick `Lock to Game` or `Lock to Monitor`, focus the target window, and press `Ctrl+Alt+F`.
   - **Valorant (True Stretched):** Select your monitor, pick a `4:3` / `5:4` resolution and highest `Hz`, click **Apply**, and confirm within 15 seconds. Configure Full-screen scaling in your GPU driver using the built-in guide.
   - **Game Window Inspector:** Click **Window Inspector** in the header to inspect window geometry, DPI, cursor state, and feature eligibility without changing any window.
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
| **Emergency Restore** | `Ctrl + Alt + R` |

All five shortcuts can be customized in **Settings → Shortcuts** with automatic conflict detection. Each feature shortcut only activates when its target window satisfies that feature's eligibility rules (for example, Frame Hold requires windowed Play Together with a title bar; Focus Mode requires a supported foreground window).

---

## Safety, Privacy & Recovery

- **Standard Win32 APIs only:** Uses `EnumDisplaySettingsW`, `ChangeDisplaySettingsExW` (`flags = 0`, never `CDS_UPDATEREGISTRY`), `SetWindowPos`, `SetWindowLongPtr`, `RegisterHotKey`, `ClipCursor`, `GetClipCursor`, `GetWindowInfo`, and `DwmGetWindowAttribute`.
- **Zero game tampering:** No DLL injection, no game memory reading/writing, no game file modification, and no anti-cheat bypass.
- **Independent crash-recovery watchdogs:** Separate watchdog child processes monitor the main application and restore window geometry, display mode, Frame Hold state, or cursor clip if the main process exits unexpectedly.
- **15-second display rollback:** Temporary display mode switches revert automatically if you do not confirm within 15 seconds.
- **Safe defaults:** **Focus Mode** and **Frame Hold** are **OFF by default**. Focus Mode requires explicit activation, never auto-relocks after release, and yields to external `ClipCursor` confinement instead of fighting the game.
- **Read-only diagnostics & local export:** Game Window Inspector is strictly read-only. Logs (`%LOCALAPPDATA%\PTViewScale\logs\ptviewscale.log`) and exported diagnostics (TXT/JSON, with window title redaction enabled by default) stay strictly local and are never uploaded.
- **Telemetry vs. Website Analytics:** The **PT ViewScale desktop app** collects **no telemetry** and makes no background network requests (only an optional, user-triggered GitHub Releases update check). The **official website** (`pt-viewscale.vercel.app`) uses privacy-focused **Vercel Web Analytics** for aggregate page-view statistics only.
- **Responsibility notice:** PT ViewScale does not claim to be "100% anti-cheat safe" or compatible with every game. Users are responsible for complying with each game publisher's Terms of Service.

---

## Known Limitations

- **Windows 10:** Primary verification was conducted on Windows 11 x64 (`2560 × 1600`, `150% DPI`). Windows 10 x64 compatibility is expected via standard Win32/.NET 10 APIs but has not been fully verified on a Windows 10 machine.
- **Physical multi-monitor hardware:** Multi-monitor Monitor Picker, Smart Snap, and Focus Mode confinement have not been fully verified on physical multi-monitor hardware in this release cycle.
- **Valorant Focus Mode:** Focus Mode is **not supported** for Valorant in v1.5.0.
- **Exclusive Fullscreen vs. Windowed mode:** Borderless viewport, Mini Mode, Frame Hold, and Focus Mode require compatible windowed or borderless modes; Exclusive Fullscreen windows are outside support.
- **Frame Hold scope:** Frame Hold only pauses the local game window frame — it does **not** pause the game server or network state.
- **Viewport geometry vs. FOV:** Adjusting window aspect ratio or display resolution does not guarantee a specific field of view (FOV); camera projection depends entirely on each game's engine.

---

## Official Website & Interactive Demos

Visit **[pt-viewscale.vercel.app](https://pt-viewscale.vercel.app/)** (*Obsidian Titanium × Obsidian Horizon*):

![PT ViewScale Official Website — Obsidian Horizon](docs/assets/website-obsidian-horizon.webp)

- **Obsidian Horizon Hero** with interactive **Live Viewport** geometry preview.
- **Before / After Comparison** slider illustrating framing differences.
- **Game Workspace Demos** for Play Together, Valorant, and Custom Game.
- **Interface Showcase** with real v1.5.0 EN/VI desktop captures and lightbox.
- **Window Inspector Preview** demonstrating read-only diagnostics.
- **Smart Sticky Navigation** and **Compact Download Panel**.
- **Client-Side SHA-256 Verifier** and full **VI / EN** language toggle.

> **Important notes:** All interactive demos on the website are **browser simulations** of the interface and framing geometry — they do not modify your real display or windows. The Obsidian Horizon website refresh is a web presentation update and is **not** a new desktop application release beyond `v1.5.0`.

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

Requires **Windows 11 x64** *(verified; Windows 10 x64 compatible, untested)* and **.NET 10 SDK (x64)**.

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
- **Attaching diagnostics:** Use **Export diagnostics** (in Settings or the system tray) or **Window Inspector → Export Report** (with **Redact window title** enabled) to attach a sanitized local report.
- **Pull requests:** Fork the repository, create a focused branch, keep changes scoped and verified, and open a PR against `main`.

---

## License

Released under the [MIT License](LICENSE).
