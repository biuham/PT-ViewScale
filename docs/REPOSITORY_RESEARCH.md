# Repository, Hotsampling & Play Together PC Research

> **Scope & Constraints:** Static research and source-code audit only. No third-party binaries were executed, no display modes were changed, and no game client was launched. Installed build on the local test machine is **unverified**, and **in-game testing is not yet concluded as permitted**. Unverified items are explicitly marked.

---

## 1. Executive Summary & Recommendation

| Repository (Pinned SHA) | Stack | Verified `LICENSE` Check at Pinned SHA | Primary Mechanism | Restore / Rollback | Recommendation |
|---|---|---|---|---|---|
| [`dtgDTGdtg/SRWE`](https://github.com/dtgDTGdtg/SRWE/tree/ec048a8ee833122fc1eb893ef8324d9ed315a0a6) (`ec048a8`) | C# / WinForms (.NET 4.0) | MIT ([`LICENSE`](https://github.com/dtgDTGdtg/SRWE/blob/ec048a8ee833122fc1eb893ef8324d9ed315a0a6/LICENSE) HTTP 200) | `SetWindowPos`, `SetWindowLong`, `WM_EXITSIZEMOVE` | None built-in | **Reference only** (legacy Win32 patterns; do not adopt synthetic `WM_EXITSIZEMOVE`) |
| [`DelmonDev/fake-fullscreen`](https://github.com/DelmonDev/fake-fullscreen/tree/0272a5c1cef0f7e68f0d2bc80536f96d591de73d) (`0272a5c`) | C# / WPF (.NET 8) | **Missing `LICENSE` file** (HTTP 404; [`README.md`](https://github.com/DelmonDev/fake-fullscreen/blob/0272a5c1cef0f7e68f0d2bc80536f96d591de73d/README.md) claims MIT) | `SetWindowLongPtr`, `SetWindowPos`, black backdrop, `RegisterHotKey` | `SavedWindowState` + `restore-state.json` crash recovery | **Reference pattern** (do not fork/reuse directly due to missing `LICENSE` & forced admin) |
| [`Mxlted/WindowSizer`](https://github.com/Mxlted/WindowSizer/tree/4f42add85b9ac29da1763eee1150faa837e6321f) (`4f42add`) | C# / WPF (.NET 9) | MIT ([`LICENSE`](https://github.com/Mxlted/WindowSizer/blob/4f42add85b9ac29da1763eee1150faa837e6321f/LICENSE) HTTP 200) | `SetWindowPos`, `MoveWindow`, `ShowWindow`, `RegisterHotKey` | `ShowWindow(SW_RESTORE)` only (no rect/style snapshot) | **Reference only** (clean .NET 9 P/Invoke & `HotkeyService`) |
| [`zac15987/DisplayProfileManager`](https://github.com/zac15987/DisplayProfileManager/tree/8911723888754f72defe1b30dc1cd53b23b56920) (`8911723`) | C# / WPF (.NET 4.8) | MIT ([`LICENSE`](https://github.com/zac15987/DisplayProfileManager/blob/8911723888754f72defe1b30dc1cd53b23b56920/LICENSE) HTTP 200); fork [`exytral`](https://github.com/exytral/DisplayProfileManager/tree/e9e276337a05b0f478980cfe4a480ed5eff390bb) (`e9e2763`) uses **MIT + Commons Clause v1.0** ([`LICENSE`](https://github.com/exytral/DisplayProfileManager/blob/e9e276337a05b0f478980cfe4a480ed5eff390bb/LICENSE) HTTP 200) | `ChangeDisplaySettingsEx`, `SetDisplayConfig`, `RegisterHotKey` | Profile switching only (no timed auto-revert) | **Do not fork/reuse** (paused upstream, .NET 4.8/WMI/audio bloat, fork license restriction) |
| [`lxzydev/QuickRes`](https://github.com/lxzydev/QuickRes/tree/6338454f94b28bf8753a6c277aa227cf5748da13) (`6338454`) | Python 3.14 + `pywebview` | **Conflict:** [`LICENSE`](https://github.com/lxzydev/QuickRes/blob/6338454f94b28bf8753a6c277aa227cf5748da13/LICENSE) is MIT (HTTP 200), [`README.md`](https://github.com/lxzydev/QuickRes/blob/6338454f94b28bf8753a6c277aa227cf5748da13/README.md) says *"Do not sell"* | `ChangeDisplaySettingsW`, `CM_Disable_DevNode`, `RegisterHotKey` | `_rollback_pending_registry_mode`, `entry_res` restore, 10s monitor guard | **Reference pattern only** (do not fork/reuse due to license conflict, Python/WebView2 weight, registry staging, and `CM_Disable_DevNode` risk) |

**Overall Recommendation — Independent Minimal Implementation:**
Build PT ViewScale independently (e.g., lightweight C#/.NET 8+ or native Win32) rather than forking or embedding any of the five repositories:
1. **Avoid legal/licensing ambiguity:** `DelmonDev/fake-fullscreen` lacks a `LICENSE` file (HTTP 404 at pinned SHA); `lxzydev/QuickRes` has a non-commercial `README.md` clause conflicting with its MIT `LICENSE`; `exytral/DisplayProfileManager` (`e9e276337a05b0f478980cfe4a480ed5eff390bb`) adds Commons Clause v1.0.
2. **Avoid unnecessary surface area & unsafe OS mutations:**
   - **Do NOT adopt** synthetic `WM_EXITSIZEMOVE` injection (`SRWE`), persistent registry staging (`CDS_UPDATEREGISTRY | CDS_NORESET` in `QuickRes`), display topology changes (`SetDisplayConfig` path removal/reconfiguration in `DisplayProfileManager`), or monitor devnode disabling (`CM_Disable_DevNode` in `QuickRes`).
   - Keep display changes strictly transient (`0` / `CDS_FULLSCREEN` after `EnumDisplaySettingsW` + `CDS_TEST`), single-monitor scoped, and backed by an independent watchdog restoring the exact pre-test snapshot.
3. **Selectively adopt safe Win32 patterns:**
   - From `fake-fullscreen`: `SavedWindowState` snapshot + disk-persisted `restore-state.json` for crash recovery, plus `GWL_STYLE` border stripping with `SWP_FRAMECHANGED`.
   - From `QuickRes`: pre-enumerating supported modes via `EnumDisplaySettingsW` and failing closed if the current mode cannot be read (without adopting registry staging or `CM_Disable_DevNode`).
   - From `WindowSizer` / `DisplayProfileManager`: `RegisterHotKey` with `MOD_NOREPEAT` on a dedicated message window (`HwndSource`).

---

## 2. Detailed Repository Audits

### 2.1 `dtgDTGdtg/SRWE` (Simple Runtime Window Editor)
- **URL:** https://github.com/dtgDTGdtg/SRWE/tree/ec048a8ee833122fc1eb893ef8324d9ed315a0a6
- **Branch / HEAD SHA:** `master` @ `ec048a8ee833122fc1eb893ef8324d9ed315a0a6` (2026-08-03)
- **Latest Releases:** `SRWE_v236` (2020-11-17), `SRWE_v233` (2017-03-17), `2.3.0` (2016-10-29)
- **README Summary:** Built to manipulate size, position, and window styles of running windowed-mode games (borderless fullscreen, alignment, and high-resolution hotsampling for screenshots) ([`README.md`](https://github.com/dtgDTGdtg/SRWE/blob/ec048a8ee833122fc1eb893ef8324d9ed315a0a6/README.md)).
- **License:** MIT ([`LICENSE`](https://github.com/dtgDTGdtg/SRWE/blob/ec048a8ee833122fc1eb893ef8324d9ed315a0a6/LICENSE) verified HTTP 200; GitHub API `spdx_id: MIT`).
- **Dependencies & Runtime:** C# WinForms targeting `.NET Framework v4.0` (`SRWE/SRWE.csproj`), `x86` / `AnyCPU`, no external NuGet packages; uses `app.manifest`.
- **Key APIs (`SRWE/Window.cs`, `SRWE/MainForm.cs`):**
  - **Window enumeration & manipulation:** `EnumThreadWindows`, `EnumChildWindows`, `GetWindowInfo`, `GetWindowLong` / `SetWindowLong` (`GWL_STYLE`, `GWL_EXSTYLE`, `WS_THICKFRAME`, `WS_DLGFRAME`, `WS_BORDER`, `WS_EX_*`), `SetWindowPos` (`SWP_FRAMECHANGED`, `SWP_NOZORDER`, `SWP_NOACTIVATE`), `ShowWindow`, `SendMessage(..., WM_EXITSIZEMOVE, ...)`.
  - **Display APIs:** None (window-level only).
  - **Hotkey APIs:** `GetAsyncKeyState` polling (no `RegisterHotKey`).
  - **Restore / Rollback:** None built-in; users must manually reload a saved "Default" XML profile (`Profiles/*.xml`).
- **Issues & Risks:**
  - Open issues include `#59` (game not detected), `#39` (blocked by anti-cheat in PUBG), `#29` (user confusion over monitor settings), `#19` (duplicate child window enumeration), `#4`/`#7` (missing keybindings/reset).
  - Legacy .NET 4.0 WinForms codebase; `GetAsyncKeyState` polling and synthetic `WM_EXITSIZEMOVE` messaging can trigger AV/anti-cheat heuristics or unexpected window-loop behavior; no automatic restore on exit or crash.
- **Unverified Items:** Runtime compatibility of `SetWindowPos` / `SetWindowLong` against Play Together PC's actual window loop (engine/runtime of the installed build is unverified).

### 2.2 `DelmonDev/fake-fullscreen` (Borderless Forcer)
- **URL:** https://github.com/DelmonDev/fake-fullscreen/tree/0272a5c1cef0f7e68f0d2bc80536f96d591de73d
- **Branch / HEAD SHA:** `main` @ `0272a5c1cef0f7e68f0d2bc80536f96d591de73d` (2026-07-28); legacy Python branch `old-version` @ `fccd525fbd3e912d30bc00f885b7ddaef68115f7`
- **Latest Release:** `v2.0.0` (2026-07-28)
- **README Summary:** Forces any windowed game into borderless fake fullscreen at a chosen aspect ratio (32:9, 21:9, 16:9, 4:3, 1:1, custom `W:H`) with a black backdrop window, always-on-top click-through overlays, per-game JSON profiles, and panic restore ([`README.md`](https://github.com/DelmonDev/fake-fullscreen/blob/0272a5c1cef0f7e68f0d2bc80536f96d591de73d/README.md)).
- **License:** **Missing `LICENSE` file** (`raw.githubusercontent.com/.../0272a5c1cef0f7e68f0d2bc80536f96d591de73d/LICENSE` returned HTTP 404; `license: null` in GitHub API on `main`). `README.md` on both `main` and `old-version` states `MIT`, creating legal ambiguity for redistribution/forking until a `LICENSE` file is committed.
- **Dependencies & Runtime:** C# WPF + WinForms (`Screen.AllScreens` only) targeting `net8.0-windows` (`FakeFullscreen.csproj`), zero third-party NuGet packages. `app.manifest` enforces `requireAdministrator` and `PerMonitorV2` DPI awareness.
- **Key APIs (`Native/Win32.cs`, `Services/FullscreenController.cs`):**
  - **Window manipulation:** `EnumWindows`, `GetWindowLongPtrW` / `SetWindowLongPtrW` (strips `WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU`), `SetWindowPos` (`SWP_FRAMECHANGED`), `ShowWindow(SW_RESTORE)`, `SetForegroundWindow`, `DWMWA_CLOAKED`.
  - **Display APIs:** Read-only monitor bounds via `Screen.AllScreens` / `MonitorFromWindow` (does not change OS display resolution).
  - **Hotkey APIs:** `RegisterHotKey` (`MOD_NOREPEAT`, `WM_HOTKEY`), default toggle `Ctrl+Alt+F` and panic restore `Ctrl+Alt+Shift+R`.
  - **Restore / Rollback:** Captures `SavedWindowState` (`Style`, `ExStyle`, `Left`, `Top`, `Width`, `Height`, `WasMaximized`, overlay `ExStyle`) and persists to `%LocalAppData%\FakeFullscreen\restore-state.json` for crash recovery.
- **Issues & Risks:**
  - Zero open issues (new repo, 0 stars), meaning minimal field testing.
  - `requireAdministrator` manifest forces UAC elevation even when target games run non-elevated; autostart uses Task Scheduler to bypass UAC.
  - `Reassert()` timer continuously re-strips borders and repositions windows, which can cause flicker or fight games that enforce aspect/size constraints.
- **Unverified Items:** Exact behavior of `BackdropWindow` focus tracking and `Reassert()` loop with Play Together PC (Steam or Google Play Games on PC).

### 2.3 `Mxlted/WindowSizer`
- **URL:** https://github.com/Mxlted/WindowSizer/tree/4f42add85b9ac29da1763eee1150faa837e6321f
- **Branch / HEAD SHA:** `main` @ `4f42add85b9ac29da1763eee1150faa837e6321f` (2026-05-10)
- **Latest Release:** `v1.0.0` (2026-05-10)
- **README Summary:** Lightweight WPF utility to resize, reposition, snap, pin topmost, and apply size/layout presets to open windows via UI, tray, or global hotkeys.
- **License:** MIT ([`LICENSE`](https://github.com/Mxlted/WindowSizer/blob/4f42add85b9ac29da1763eee1150faa837e6321f/LICENSE) verified HTTP 200; GitHub API `spdx_id: MIT`).
- **Dependencies & Runtime:** C# WPF + WinForms targeting `net9.0-windows` (`WindowSizer.csproj`), `CommunityToolkit.Mvvm` `8.3.2`, `app.manifest`.
- **Key APIs (`WindowSizer/Services/WindowService.cs`, `HotkeyService.cs`):**
  - **Window manipulation:** `EnumWindows`, `GetWindowRect`, `SetWindowPos` (`SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED`) with `MoveWindow` fallback, `ShowWindow` (`SW_RESTORE`, `SW_MAXIMIZE`, `SW_MINIMIZE`), `MonitorFromWindow` / `GetMonitorInfo` / `EnumDisplayMonitors`. Does **not** strip window borders (`SetWindowLong` is absent).
  - **Display APIs:** Read-only monitor work-area queries.
  - **Hotkey APIs:** `RegisterHotKey` / `UnregisterHotKey` via `HwndSource.AddHook` (`WM_HOTKEY`).
  - **Restore / Rollback:** `Restore(IntPtr)` only calls `ShowWindow(handle, SW_RESTORE)` (un-maximizes/un-minimizes); it does **not** save or restore prior `X/Y/Width/Height`.
- **Issues & Risks:**
  - Open issue `#1`: VirusTotal flagged `WindowSizer.dll` (2/67 engines) on the unsigned self-contained .NET 9 single-file build; README also notes Windows SmartScreen warnings.
  - No border-stripping (`WS_CAPTION`) and no pre-resize geometry snapshot/restore.
- **Unverified Items:** Whether the 2/67 VirusTotal detections are purely unsigned .NET 9 single-file false positives (not independently scanned here).

### 2.4 `zac15987/DisplayProfileManager`
- **URL:** https://github.com/zac15987/DisplayProfileManager/tree/8911723888754f72defe1b30dc1cd53b23b56920
- **Branch / HEAD SHA:** `main` @ `8911723888754f72defe1b30dc1cd53b23b56920` (2026-10-22)
- **Latest Releases:** `v1.3.0` (2025-10-14), `v1.2.0` (2025-10-09)
- **README Summary:** System-tray Windows display profile manager supporting per-monitor resolution, refresh rate, DPI scaling, HDR, rotation, monitor enable/disable, display topology, and default audio device switching. **Upstream maintenance is paused**; README points to fork [`exytral/DisplayProfileManager`](https://github.com/exytral/DisplayProfileManager/tree/e9e276337a05b0f478980cfe4a480ed5eff390bb).
- **License:** Upstream is MIT ([`LICENSE`](https://github.com/zac15987/DisplayProfileManager/blob/8911723888754f72defe1b30dc1cd53b23b56920/LICENSE) verified HTTP 200; `THIRD-PARTY-LICENSES.md` present). **Warning:** The recommended fork `exytral/DisplayProfileManager` at commit [`e9e276337a05b0f478980cfe4a480ed5eff390bb`](https://github.com/exytral/DisplayProfileManager/commit/e9e276337a05b0f478980cfe4a480ed5eff390bb) (2026-10-31) changed its [`LICENSE`](https://github.com/exytral/DisplayProfileManager/blob/e9e276337a05b0f478980cfe4a480ed5eff390bb/LICENSE) (verified HTTP 200) to **MIT License with the Commons Clause License Condition v1.0** (prohibits selling, paid hosting, or paid consulting/support).
- **Dependencies & Runtime:** C# WPF targeting `.NET Framework 4.8` (`packages.config`): `AudioSwitcher.AudioApi` `3.0.0`, `AudioSwitcher.AudioApi.CoreAudio` `3.0.3`, `Newtonsoft.Json` `13.0.3`, `NLog` `6.0.4`, plus `System.Management` (WMI) and Inno Setup (`DisplayProfileManager.Setup.iss`).
- **Key APIs (`src/Helpers/DisplayHelper.cs`, `DisplayConfigHelper.cs`, `GlobalHotkeyHelper.cs`):**
  - **Display APIs:** `EnumDisplaySettings`, `EnumDisplayDevices`, `ChangeDisplaySettingsEx` (`CDS_UPDATEREGISTRY`, `CDS_RESET`, `CDS_NORESET`, etc.), `GetDisplayConfigBufferSizes`, `QueryDisplayConfig`, `SetDisplayConfig`, `DisplayConfigGetDeviceInfo` / `DisplayConfigSetDeviceInfo` (HDR/advanced color), plus `DpiHelper.cs` and `AudioHelper.cs`.
  - **Window APIs:** None for external game windows.
  - **Hotkey APIs:** `RegisterHotKey` / `UnregisterHotKey` (`MOD_NOREPEAT`, `WM_HOTKEY`) on a hidden `HwndSource` message window (also declares `SetWindowsHookEx` P/Invoke in `GlobalHotkeyHelper.cs`).
  - **Restore / Rollback:** Saves initial settings as a `"Default"` profile on first launch; no automatic timed confirmation/revert if a mode leaves the screen unreadable.
- **Issues & Risks:**
  - Open PRs/issues highlight real bugs in upstream: `#30` (WMI memory leaks & `SetDisplayConfig` struct alignment), `#31` (refresh rate on newly-enabled displays in staged mode), `#34` (rotated monitor restoration), `#35` (primary display failure with inactive displays), `#26` (HDR not activating on Windows 11), `#32` (multi-monitor failures).
  - Heavy scope (audio, WMI, HDR, topology changes) unrelated to single-monitor viewport scaling.
- **Unverified Items:** Full code diff of `exytral/DisplayProfileManager` beyond commit metadata and `LICENSE` at `e9e276337a05b0f478980cfe4a480ed5eff390bb`.

### 2.5 `lxzydev/QuickRes`
- **URL:** https://github.com/lxzydev/QuickRes/tree/6338454f94b28bf8753a6c277aa227cf5748da13
- **Branch / HEAD SHA:** `main` @ `6338454f94b28bf8753a6c277aa227cf5748da13` (2026-11-04)
- **Latest Releases:** `v1.3.0` (2026-11-04), `v1.2.0` (2026-08-28)
- **README Summary:** Windows resolution switcher built primarily for stretched resolutions in Valorant, with hotkey toggling, custom resolution entry (requires pre-registration in GPU driver), monitor disabling, and Velopack auto-updates ([`README.md`](https://github.com/lxzydev/QuickRes/blob/6338454f94b28bf8753a6c277aa227cf5748da13/README.md)).
- **License:** **License conflict:** [`LICENSE`](https://github.com/lxzydev/QuickRes/blob/6338454f94b28bf8753a6c277aa227cf5748da13/LICENSE) is standard MIT (verified HTTP 200; `spdx_id: MIT`), but [`README.md`](https://github.com/lxzydev/QuickRes/blob/6338454f94b28bf8753a6c277aa227cf5748da13/README.md) states: *"Do not sell this tool or any modified version of it."*
- **Dependencies & Runtime:** Python 3.14 (`requirements.txt` hash-pinned): `pywebview==6.2.1` (EdgeChromium/WebView2 + `pythonnet==3.1.0` + `bottle`), `pyinstaller==6.22.1`, `velopack==1.2.161`.
- **Key APIs (`quickres/display.py`, `monitors.py`, `hotkey.py`):**
  - **Display APIs:** `EnumDisplaySettingsW`, `ChangeDisplaySettingsW` (`CDS_UPDATEREGISTRY | CDS_NORESET` followed by `CDS_RESET`), `get_max_refresh_rate` (ignores `0`/`1` placeholder rates).
  - **Monitor APIs:** `SetupAPI` + `CfgMgr32` (`CM_Disable_DevNode` / `CM_Enable_DevNode`) via an elevated helper CLI (`ShellExecuteExW` UAC) to disable secondary/all monitors for Valorant stretched-res behavior.
  - **Hotkey APIs:** `RegisterHotKey` (`MOD_NOREPEAT`, `WM_HOTKEY`) on a dedicated worker thread (`HotkeyToggle`).
  - **Restore / Rollback:**
    - `_rollback_pending_registry_mode`: if `CDS_RESET` fails after `CDS_UPDATEREGISTRY | CDS_NORESET`, immediately re-writes and applies the prior `original_width`/`original_height`/`original_frequency` so a failed mode isn't left queued in the registry for next reboot/wake.
    - `HotkeyToggle` tracks `entry_res` and restores it when stopping the hotkey.
    - `GuardedDisableSession`: 10-second confirmation window that auto-reverts disabled monitors if unconfirmed, plus boot-time pending recovery (`recovery.py`).
- **Issues & Risks:**
  - Open issues `#14` ("Virus?"), `#16` ("quick res patched?"), `#18` ("Custom Resolution."), `#19` (PR for saving custom resolutions).
  - `CM_Disable_DevNode` is invasive and risky for general desktop/game use (can leave displays disabled if helper crashes or UAC times out).
  - `ChangeDisplaySettingsW` with `CDS_UPDATEREGISTRY` mutates persistent Windows registry display settings rather than transient mode changes.
  - License contradiction between `LICENSE` (MIT) and `README.md` (non-commercial).
- **Unverified Items:** Contents of external `sites.google.com/view/quickresonline/home` ("False-ban information") and runtime AV false-positive rate of PyInstaller builds.

---

## 3. Hotsampling Research

**Primary Sources:** [FRAMED — The Basics (Hotsampling)](https://framedsc.com/basics.htm) and [SRWE README](https://github.com/dtgDTGdtg/SRWE/blob/ec048a8ee833122fc1eb893ef8324d9ed315a0a6/README.md).

1. **Definition & Engine-Dependent Mechanism:**
   - **Hotsampling** resizes a game's window (in **Windowed** or **Borderless Windowed** mode) to arbitrary dimensions—either larger than the physical monitor (for high-res screenshots) or to custom aspect ratios (e.g., `4:5`, `1:1`, `21:9`, `10:9`)—using Win32 APIs (`SetWindowPos`, `SetWindowLongPtr` to strip borders).
   - **Whether hotsampling works depends entirely on the game engine and window loop:** it relies on the engine detecting the new client-area size (e.g., via `WM_SIZE` or swapchain resize handling), recreating its render target/swapchain at that exact pixel size, and updating its camera projection/UI layout accordingly. Some engines defer resize until drag-end (`WM_EXITSIZEMOVE`), while others clamp dimensions, lock aspect ratio, or ignore external resize requests altogether.
   - Unlike **OS display-mode switching** (`ChangeDisplaySettingsExW`), hotsampling does **not** change the monitor's desktop resolution or refresh rate.
   - Unlike **DSR/VSR** (GPU driver downsampling in exclusive fullscreen), hotsampling can target arbitrary non-native aspect ratios on the fly when the engine supports dynamic client resizing.
2. **Common Failure Modes in Games:**
   - **Stretching or black bars:** The engine keeps a fixed internal render resolution or fixed aspect ratio (e.g., 16:9) and stretches or letterboxes/pillarboxes inside the resized window.
   - **Deferred or ignored resize:** The engine ignores `SetWindowPos` or defers swapchain resize until manual drag completion.
   - **Size clamping / style re-assertion:** The engine intercepts `WM_GETMINMAXINFO` or periodically resets `GWL_STYLE` / window bounds back to monitor work area or preset resolutions.
   - **Mouse/HUD desync:** Stripping `WS_CAPTION` or resizing past/below expected aspect ratios can misalign cursor hitboxes or clip/overlap HUD elements if UI anchors assume 16:9.

---

## 4. Play Together PC: Distribution Channels & Terms Analysis

> **Important Notice:** No separate publisher confirmation was found for the proposed OS-level tests. The local Steam manifest identifies AppID `3198850`, build `26807139`, and the install directory is present. This verifies the local installed channel and build metadata; the game was not launched.

### 4.1 Distribution Channels

| Channel | Package / App ID | Publisher | Verified Platform / Metadata Notes |
|---|---|---|---|
| **Steam** | AppID `3198850` ([Steam Store API](https://store.steampowered.com/api/appdetails?appids=3198850)) | HAEGIN Co., Ltd. | Released `2025-01-13`; Steam Store API lists Windows 10 64-bit, DirectX 11 (also macOS 10.14+). **Engine/runtime internals (e.g., Unity/IL2CPP/CEF) are not stated in Steam Store API metadata and remain unverified** until the installed build is inspected. |
| **Google Play Games on PC (Global)** | `com.haegin.playtogether` ([PC Store US](https://play.google.com/pc-store/games/details?id=com.haegin.playtogether&hl=en&gl=US)) | HAEGIN Co., Ltd. | Official Google Play Games PC catalog (`Install` available in US/global; regionally restricted in VN). Runs Android build inside Google's PC runtime/container. |
| **Google Play Games on PC (Vietnam)** | `com.vng.playtogether` ([PC Store VN](https://play.google.com/pc-store/games/details?id=com.vng.playtogether)) | VNG GROUP JSC | Official Google Play Games PC catalog (`Install` available in VN). Runs VNG Android build inside Google's PC runtime/container. |
| **Play Together VNG (Mobile / Official Portal)** | `com.vng.playtogether` ([playtogether.vnggames.com](https://playtogether.vnggames.com/)) | VNG GROUP JSC | Vietnam regional publisher (G1 license 127/GP-PTTH&TTĐT). No standalone native Windows `.exe` client verified on the VNG portal (links to App Store, Google Play, APK, and Google Play Games on PC). |

### 4.2 Terms of Service, EULA & Policy Clauses

1. **Steam Game-Specific EULA — Play Together** ([`store.steampowered.com/eula/3198850_eula_0`](https://store.steampowered.com/eula/3198850_eula_0), Last updated Nov 19, 2024):
   - **Section 1 (General):** Binds the user to (1) this License Agreement, (2) Haegin's Privacy Policy, (3) individual game service terms and conditions, and the Steam Subscriber Agreement (SSA).
   - **Section 2(a) (Grant of License):** Prohibits modifying, translating, reverse engineering, decompiling, disassembling, or creating derivative works based upon the Application or Documentation; violation immediately terminates the license.
   - **Section 10(g) (Service Use Restriction):** Permits cancelling the service contract without prior notice *"In case of using a computer program, device or device not provided or approved by the company to disable technical protection of company services or interfere with the normal operation of the game"*.
2. **HAEGIN Terms of Service** ([haegin.kr ToS](https://www.haegin.kr/management_view.php?type=ToS&ca_name=ENG), Effective Aug 31, 2018; version selector shows `2025.05.19`):
   - **Section 4.4 (User Conduct):** Prohibits using *"any cheats, exploits, automation software, bots, hacks, mods or any unauthorized third-party software designed to modify or interfere with the Services"*, disrupting/interfering with the normal flow of the Services, or decompiling/reverse engineering/circumventing security.
3. **HAEGIN Management Policy** ([Play Together Management Policy](https://help-playtogether.haegin.kr/hc/en-us/articles/30710188672409-Management-Policy), Effective Oct 19, 2026):
   - **Article 5.1.2 — Illegal Programs:** Prohibits using/distributing illegal programs or modified applications, developing illegal software or modifying the Game's client program without authorization, or using a modified client to use the Game in abnormal ways. Sanction: **Game Data Reset or Permanent Suspension** (plus possible judicial investigation).
   - **Article 5.1.2 — Misuse of System Error or Bug:** Covers *"using the Game abnormally"* or gaining illicit benefits (3-day to permanent suspension + data reset).
4. **VNGGames Terms of Service:**
   - **Currently effective (`VNG/ToU/110926`, Effective Sep 11, 2026)** ([`policies.vnggames.vn/dieukhoanvngcorp.html`](https://policies.vnggames.vn/dieukhoanvngcorp.html)):
     - **Section 7.1(b)(iv):** Prohibits copying, modifying, adding, removing, or changing features or operational effectiveness of the Service, client-server data, or system data—including plug-ins, auto, or related systems connecting with third-party tools—without prior written consent.
     - **Section 7.1(c)(iii) & (v):** Prohibits breaking fairness via bugs/design flaws, using third-party software/apps/devices to interfere with the Game/server, gaining unfair advantage, or *"Sử dụng phần mềm, ứng dụng, công cụ (tool) bên ngoài để tác động vào Trò Chơi, Dịch Vụ"* (using external software/apps/tools to act upon the Game/Service).
     - **Section 9.1:** Permits installing and using the Service without any act to alter its state.
   - **Upcoming version (`VNG/ToU/1226`, Effective Dec 7, 2026)** ([`policies.vnggames.com/dieukhoanvngcorp.html`](https://policies.vnggames.com/dieukhoanvngcorp.html)): Retains equivalent prohibitions under **Section VII.1(b)(iv)**, **Section VII.1(c)(iii) & (v)**, and **Section IX.1**.
5. **Steam Subscriber Agreement** ([`store.steampowered.com/subscriber_agreement`](https://store.steampowered.com/subscriber_agreement/)):
   - **Section 4.B (Cheating) & 4.C (Automation):** Prohibits tampering with execution of Steam or Content and Services, using unauthorized third-party software to modify processes or UI, and using scripts/bots/macros/automation.

### 4.3 Compliance Boundary & Pre-Test Gate
- **Strictly out of bounds:** DLL injection, memory reading/writing, binary/IL2CPP patching, shader/overlay injection, synthetic window-message injection (`WM_EXITSIZEMOVE`), input automation/macros, or anti-cheat bypass.
- **External OS-level boundary:** Any future POC must operate strictly via standard Windows OS APIs (`SetWindowPos`, `SetWindowLongPtrW`, transient `ChangeDisplaySettingsExW` after `EnumDisplaySettingsW` + `CDS_TEST`).
- **Current permission status:** Local Steam in-game testing is `BLOCKED` pending clarification of how Steam EULA §10(g) and HAEGIN policy apply to these tests, including the maze. Confirm channel/build again if the target machine or client changes.
