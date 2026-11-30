<div align="center">
  <img src="docs/assets/logo.svg" alt="PT ViewScale Logo" width="88" height="88" />
  <h1>PT ViewScale</h1>
  <p><strong>Obsidian Edition</strong> — <em>Your screen. Your rules.</em></p>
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

| Play Together — Borderless Ultrawide | Valorant — True Stretched | Custom Game — Any Window |
| :---: | :---: | :---: |
| ![Play Together Tab](web/assets/app-playtogether.png) | ![Valorant Tab](web/assets/app-valorant.png) | ![Custom Game Tab](web/assets/app-custom.png) |

---

## Features

| Mode | What it does | Safety & Recovery |
|---|---|---|
| **Play Together** | Applies a centered borderless ultrawide viewport without touching desktop resolution. Auto-scales 3 presets (`64:9`, `16:3`, `32:9`) to your monitor width, plus custom `Width × Height` and live preview. | Snapshots original window style, rect, and placement; `--viewport-watchdog` restores the window on exit or crash. |
| **Valorant** | Multi-monitor scan, `CDS_TEST`-verified `4:3` / `5:4` / `16:10` modes at highest `Hz`, temporary switch (no registry writes), and built-in **NVIDIA / AMD / Intel** GPU scaling guide. | 15-second confirm countdown with auto-revert, `--display-watchdog` crash rollback, and optional auto-restore on game exit. |
| **Custom Game** | Lists running windows with automatic Admin/UIPI detection. Supports **Borderless Viewport** or **Display Resolution + Hz** with optional auto-restore on exit. | Strict 3-tab mutual exclusion (one active session at a time) and global emergency restore (`Ctrl+Alt+R`). |

### Highlights

- **Personal Presets & Tray Sync:** Save up to 5 custom presets per tab (`+ Save`) and switch directly from the system tray.
- **Rebindable Global Hotkeys:** Click the footer shortcuts (`Ctrl+Alt+Z` toggle, `Ctrl+Alt+R` emergency restore) to rebind with conflict detection.
- **Instant Bilingual UI (`VI | EN`):** Switch Vietnamese / English live from the header across all tabs, dialogs, and tray menus.
- **Zero-Idle Footprint:** Adaptive timer pauses (`~0% CPU`) while idle in the tray; optional **Start with Windows (`--tray`)**.
- **Built-in Update Check & Diagnostics:** On-demand GitHub Releases check and 1-click sanitized diagnostic report export.

---

## Quick Start

1. From [**Releases**](https://github.com/biuham/PT-ViewScale/releases/latest), download **`PTViewScale-v1.2.0-win-x64.zip`** *(recommended, 66.2 MB portable ZIP)*, **`PTViewScale.exe`** *(direct portable EXE, no extraction)*, or **`PTViewScale-v1.2.0-win-x64-net10.zip`** *(0.35 MB, requires [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0))*.
2. *(Optional)* Verify the download against `SHA256SUMS.txt`:
   ```powershell
   Get-FileHash .\PTViewScale-v1.2.0-win-x64.zip -Algorithm SHA256
   ```
3. Run **`PTViewScale.exe`** (portable single-file executable — no .NET install needed).
   > **SmartScreen notice:** Because this open-source release is unsigned, Windows may show *"Windows protected your PC"* on first launch. Click **More info → Run anyway**.

### Usage

- **Play Together:** Open the game in Windowed mode → pick a preset or enter custom dimensions → click **Enable wide view** (or `Ctrl+Alt+Z`).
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
