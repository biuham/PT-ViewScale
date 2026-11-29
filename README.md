<div align="center">
  <img src="docs/assets/logo.svg" alt="PT ViewScale Logo" width="96" height="96" />
  <h1>PT ViewScale</h1>
  <p><strong>Lightweight Windows x64 Display &amp; Borderless Viewport Utility</strong></p>
  <p>
    Ultrawide borderless viewports for <strong>Play Together</strong>, multi-monitor True Stretched display switching for <strong>Valorant</strong>, and safe custom profiles for other games — built strictly on standard Win32 APIs with independent crash-recovery watchdogs.
  </p>
  <p>
    <a href="https://github.com/biuham/PT-ViewScale/releases/latest">
      <img src="https://img.shields.io/github/v/release/biuham/PT-ViewScale?label=Release&amp;color=0284C7&amp;style=flat-square" alt="Latest Release" />
    </a>
    <img src="https://img.shields.io/badge/Platform-Windows%20x64-0E1B2B?style=flat-square" alt="Windows x64" />
    <img src="https://img.shields.io/badge/.NET-10%20Self--Contained-0E1B2B?style=flat-square" alt=".NET 10 Self-Contained" />
    <img src="https://img.shields.io/badge/UI-VI%20%7C%20EN-0E1B2B?style=flat-square" alt="Bilingual UI" />
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/License-MIT-0E1B2B?style=flat-square" alt="MIT License" />
    </a>
  </p>
  <p>
    <a href="https://github.com/biuham/PT-ViewScale/releases/latest"><strong>Download Latest</strong></a>
    · <a href="#features">Features</a>
    · <a href="#quick-start">Quick Start</a>
    · <a href="#safety--transparency">Safety</a>
    · <a href="#build-from-source">Build from Source</a>
  </p>
</div>

---

## Features

| Mode | What it does | Safety & Recovery |
|---|---|---|
| **Play Together** | Applies a centered borderless ultrawide viewport while keeping your desktop resolution untouched. Auto-scales 3 quick presets (`64:9`, `16:3`, `32:9`) to your monitor width, plus custom `Width × Height` and a live aspect-ratio preview. | Snapshots original window style, rect, and placement; independent `--viewport-watchdog` restores the window on exit or crash. |
| **Valorant** | Scans all active monitors (multi-monitor supported), verifies `4:3` / `5:4` / `16:10` resolutions and highest refresh rates (`Hz`) via `CDS_TEST`, and switches temporarily without writing to the registry. Includes GPU Scaling Assistant (**NVIDIA / AMD / Intel**). | 15-second confirmation countdown with automatic revert, independent `--display-watchdog` crash rollback, and optional auto-restore when Valorant exits. |
| **Custom Game** | Lists running top-level windows with automatic Admin/UIPI elevation detection. Supports either **Borderless Viewport** or **Display Resolution + Hz** (with optional auto-restore on exit). | Strict 3-tab mutual exclusion (only one active session at a time) and instant global emergency restore (`Ctrl+Alt+R`). |

### Additional Highlights

- **Personal Presets & Tray Sync** — Save up to 5 custom presets inline on both Play Together and Valorant tabs (`+ Save`), delete with `×`, and switch directly from the system tray menu.
- **Customizable Global Hotkeys** — Click any shortcut cluster in the footer (`Ctrl+Alt+Z` toggle, `Ctrl+Alt+R` emergency restore) to rebind with automatic conflict detection against NVIDIA, AMD, or other apps.
- **Instant Bilingual UI (`VI | EN`)** — Switch between Vietnamese and English directly from the header; applies immediately to all tabs, status messages, and the system tray menu.
- **Zero-Idle Background Footprint** — Adaptive background timer pauses completely (`~0% CPU`) while minimized to the system tray with no active session; optional **Start with Windows (`--tray`)**.
- **Built-in Update Check & 1-Click Diagnostics** — On-demand GitHub Releases check and sanitized diagnostic report export (Windows username automatically redacted) for faster issue reporting.

---

## Quick Start

1. Download **`PTViewScale-v1.2.0-win-x64.zip`** from [**Releases**](https://github.com/biuham/PT-ViewScale/releases/latest) and extract it to a folder.
2. Run **`PTViewScale.exe`** (self-contained single-file executable — no .NET runtime install required).
3. **Windows SmartScreen notice:** Because this open-source release is not signed with a commercial Code Signing certificate, Windows may show *"Windows protected your PC"* on first launch. Click **More info → Run anyway** (you can verify the file hash against `SHA256SUMS.txt` first).

### Usage

- **Play Together:** Launch the game in Windowed mode → pick an auto-scaled preset or enter custom dimensions → click **Enable wide view** (or press `Ctrl+Alt+Z`).
- **Valorant:** Select your target monitor, resolution (`4:3` / `5:4`), and highest `Hz` → click **Apply** → click **Keep settings** within 15 seconds. If black bars appear, expand the 3-step guide for your GPU's **Full Panel / Full-screen scaling** setting.
- **Custom Game:** Click **Rescan** to pick a running game window, choose **Borderless** or **Resolution + Hz**, and apply.

---

## Safety & Transparency

- **Standard Win32 APIs only:** Uses `EnumDisplaySettingsW`, `ChangeDisplaySettingsExW` (temporary mode `flags = 0`, never `CDS_UPDATEREGISTRY`), `SetWindowPos`, `SetWindowLongPtr`, and `RegisterHotKey`.
- **Zero game tampering:** No DLL injection, no process memory reading/writing, no game file modification, and no anti-cheat bypass.
- **Independent recovery watchdogs:** Both viewport and display sessions spawn a separate watchdog child process that automatically restores your window or monitor if the main UI exits unexpectedly.
- **Disclaimer:** Users are responsible for complying with each game publisher's current Terms of Service when using display or window management utilities.

---

## Diagnostics & Troubleshooting

- **Logs:** `%LOCALAPPDATA%\PTViewScale\logs\ptviewscale.log` (automatically rotated; open anytime via the tray menu **Open logs**).
- **1-Click Diagnostic Report:** Click **Export diagnostics** in the app or tray menu to generate a sanitized `.txt` report (monitors, GPU vendor, Windows version, and recent log lines with your username redacted) ready to attach to a [GitHub Issue](https://github.com/biuham/PT-ViewScale/issues).

---

## Build from Source

Requires **Windows 10/11 x64** and **.NET 10 SDK (x64)**.

```powershell
# Build Release
dotnet build src/PTViewScale/PTViewScale.csproj -c Release

# Package portable single-file release (.zip + SHA256SUMS.txt)
powershell -ExecutionPolicy Bypass -File tools/build-release.ps1
```

### Automated Verification

```powershell
powershell -ExecutionPolicy Bypass -File tests/poc-readonly-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/app-viewport-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/app-valorant-smoke.ps1
```

---

## License

Released under the [MIT License](LICENSE).
