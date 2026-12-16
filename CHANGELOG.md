# Changelog

All notable releases of **PT ViewScale** are documented here. For official download packages and SHA-256 checksums, see [GitHub Releases](https://github.com/biuham/PT-ViewScale/releases).

---

## [v1.6.2] — Idle Performance & Quick Command Fix (2026-12-16)

**Obsidian Edition**

### Improved
- Reused unchanged hotkey and tray UI, avoided duplicate preset rendering at startup, and reused the Play Together window lookup within a refresh. In the Windows x64 benchmark with the main window visible and idle, median CPU time fell 34.0%, managed allocation rate 81.4%, and private bytes 15.8% versus v1.6.1.

### Fixed
- Fixed a crash in the Quick Command Switcher caused by a nested close when Windows sent `WM_CLOSE` to `QuickCommandWindow`.

---

## [v1.6.1] — Performance & UX Improvements (2026-12-10)

**Obsidian Edition** · *Cleaner launch. Smoother experience.*

### Improved
- **Performance & UX improvements:** Expanded default startup window height (`924 DIP`) with adaptive `WorkArea` clamping and one-time layout migration so the full Play Together workspace fits cleanly on launch without vertical scrolling.

---

## [v1.6.0] — Ambient Dimmer & Quick Command Switcher (2026-12-10)

**Obsidian Edition** · *Focus deeper. Switch faster.*

### Added
- **Ambient Dimmer (Focus Backdrop):** Optional, default-OFF Obsidian dark backdrop (`#090C10`, opacity `10%–95%`, default `80%`, click-through enabled by default) placed immediately behind the active game window via Win32 `SetWindowPos` (`WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT`) during **Wide View** or **Custom Borderless**. Automatically hides on game minimize/close, Mini Mode transition, Restore / Emergency Restore (`Ctrl+Alt+R`), or app exit.
- **Quick Command Switcher (`Ctrl+Alt+Space`):** Spotlight-style floating Obsidian command palette accessible via customizable global hotkey (`Ctrl+Alt+Space`), header button, or tray menu. Features Vietnamese diacritic-insensitive fuzzy search, `1–9` instant run, saved presets, Mini Mode & Smart Snap, Focus Mode, Ambient Dimmer presets (`60% / 80% / 95%`), Game Window Inspector, and Emergency Restore. Automatically releases Focus Mode `ClipCursor` before opening and restores focus to the previous foreground window on close.

### Improved
- **Upgraded 3-Tab Icons & Card Headers:** Embedded the official Play Together logo as a WPF resource for both the tab badge and card header (matching Valorant's symmetry) and upgraded the **Custom Game** tab + card header to a crisp filled Gamepad emblem.
- **Single Display Mode Confirmation Dialog:** Hidden the redundant background confirmation banner while the `Confirm Display Mode` modal dialog is open.
- **Obsidian Control Consistency:** Custom dark `ObsidianSlider` and `DarkCheckBox` styling for Ambient Dimmer, unified 6-row Shortcuts settings layout, and fixed localized hotkey reset button labels.

---

## [v1.5.2] — One-Click Auto-Update (2026-12-03)

**Obsidian Edition** · *Check, verify, overwrite, relaunch.*

### Added
- **In-app one-click auto-update & overwrite:** Clicking **Check for updates** checks GitHub Releases and, when a newer version is available, switches the button to **Update now (vX.Y.Z)**. Clicking it downloads the matching release package (`win-x64` or `win-x64-net10`) with live progress, verifies its SHA-256 checksum against `SHA256SUMS.txt`, safely backs up and overwrites the running `PTViewScale.exe` via `--apply-update` (with UAC fallback if installed in a protected folder), cleans up temporary files, and relaunches the updated build automatically.

---

## [v1.5.1] — Startup & Idle Performance Update (2026-12-03)

**Obsidian Edition** · *Faster launch. Lighter idle.*

### Improved
- **ReadyToRun (R2R) self-contained builds:** Enabled `PublishReadyToRun=true` for the portable `win-x64` package so .NET precompiles x64 native code ahead of time, reducing startup CPU spikes and cutting average launch time from ~2.5s to ~0.5s.
- **Lazy tab & diagnostics scanning:** Deferred GPU detection, display mode enumeration, and running-window/icon enumeration off the startup path until the user switches to **Valorant**, **Custom Game**, or **Settings → Diagnostics**.
- **Low-overhead Play Together idle detection:** Added a Win32 `FindWindowExW("UnityWndClass")` fast path in `ViewportSession.FindTargetWindow` so idle polling avoids full OS process-table snapshots when Play Together is not open.

---

## [v1.5.0] — The Precision Update (2026-12-02)

**Obsidian Edition** · *More precision. More control.*

### Added
- **Focus Mode (Cursor Confinement):** Optional, default-OFF Win32 `ClipCursor` confinement with three modes (`Free Cursor`, `Lock to Game`, `Lock to Monitor`), configurable hotkey (`Ctrl+Alt+F`), manual activation with no auto-relock, external clip conflict detection, and independent `--cursor-watchdog` crash recovery. Supported for Play Together and compatible Custom Game windows.
- **Game Window Inspector:** Independent read-only Win32 diagnostic window displaying Window Identity (`HWND`, `PID`, process, class, title), Window Mode, Window Geometry (monitor, work area, outer/client rect), Display & DPI, Cursor State, aspect-accurate schematic preview, and per-feature eligibility (`Wide View`, `Mini Mode`, `Frame Hold`, `Smart Snap`, `Display Mode`, `Focus Mode`). Includes Snapshot / Live Monitoring (default OFF), Pick Window, and local TXT/JSON diagnostics export with window title redaction enabled by default.

### Improved
- Adaptive `1440 × 900 DIP` startup layout with responsive fallback and larger Live Viewport Preview.
- Unified `Frame Hold | Focus Mode | Mini Mode` card row when working area permits.
- Custom Game Focus Mode controls sharing the single Focus Mode engine.
- Dedicated Focus Mode section in **Settings → Shortcuts** and full VI/EN localization.

---

## [v1.4.1] — Smart Snap Enhancement (2026-12-02)

*Your window. Right where you want it.*

### Added
- **Smart Snap (Mini Mode):** Five predefined positions (`Top Left`, `Top Right`, `Center`, `Bottom Left`, `Bottom Right`), **Last Position** memory, and optional **Magnetic Snap** edge alignment.
- Live repositioning for active Mini Mode windows with DPI-aware monitor working-area calculations in VI/EN.

---

## [v1.4.0] — The Workspace Update (2026-12-01)

*More control. More freedom.*

### Added
- **Mini Mode (Play Together):** Resize and pin the real game window (`Small 480×270`, `Medium 640×360`, `Large 960×540`, or custom) with Always on Top, direct mouse/keyboard input when focused, configurable hotkey (`Ctrl+Alt+M`), snapshot restore, and independent watchdog recovery.
- **Monitor Picker (Valorant):** Automatic or manual display detection, monitor identification overlay, and per-monitor resolution/refresh rate selection.

### Improved
- Custom Game window selector with application icons and window details.
- Responsive Settings sidebar and bilingual Shortcuts, Updates, and Diagnostics views.

---

## [v1.3.0] — Obsidian Edition (2026-12-01)

### Added
- **Frame Hold (Play Together · Steam):** Opt-in, default-OFF single-key local frame hold (default `` ` ``, customizable) for windowed Play Together with a standard title bar, automatic release on focus loss/minimize/close, Emergency Restore (`Ctrl+Alt+R`) integration, and independent `--frame-hold-watchdog`.
- Adaptive DPI-aware startup sizing with backward-compatible window bounds persistence.

---

## [v1.2.0] — Obsidian Edition (2026-11-29)

### Changed
- Introduced the **Obsidian Edition** desktop visual identity, refined 3-tab workspace (`Play Together`, `Valorant`, `Custom Game`), Live Viewport Preview (Visual and Technical modes), Personal Presets, tray sync, and bilingual VI/EN localization.

---

## [v1.1.0] (2026-11-27)

### Added
- Custom Game workspace, rebindable global hotkeys, system tray integration, and sanitized local diagnostics export.

---

## [v1.0.0] (2026-11-27)

### Added
- Initial public release with Play Together borderless ultrawide viewport (`64:9`, `16:3`, `32:9`, custom), Valorant True Stretched display mode with 15-second rollback and GPU scaling guide, and independent crash-recovery watchdogs.
