# PT ViewScale — Test Plan

> **Scope & Safety Boundary:** All tests evaluate external OS-level display-mode switching and window/borderless resizing only. No game memory modification, DLL injection, binary patching, synthetic `WM_EXITSIZEMOVE` injection, registry display staging, topology reconfiguration, devnode disabling (`CM_Disable_DevNode`), automation/macros, or anti-cheat bypass is permitted. **Only test display modes verified as available beforehand** (`EnumDisplaySettingsW` + `CDS_TEST`, landscape `width >= height`, `0°` / `DMDO_DEFAULT` orientation, target `DeviceName` active and topology-verified).

---

## 1. Status Codes & Gate Structure

### 1.1 Result Status Codes (All 6 Required)
| Code | Meaning |
|---|---|
| `PASS` | All required criteria for the gate/branch succeeded with complete raw evidence captured and verified. |
| `FAIL` | Reproducible defect: crash, black screen, unintended clipping/stretching, broken HUD/mouse mapping, style flicker, or incomplete A/B/A restore. |
| `PARTIAL` | Mechanism or partial check ran, but interference (e.g., camera drift or camera-wall collision) prevented clean measurement, or mechanism succeeded without full Gate B viewport proof; requires controlled retry. |
| `BLOCKED` | Cannot execute or conclude due to unconfirmed terms/permission to test the game, unverified installed build, or unmet environment preconditions (e.g., multi-monitor active when single-monitor condition is required, or UIPI elevation mismatch). **Distinct from `UNSUPPORTED`.** |
| `UNSUPPORTED` | Mode not enumerated by OS/GPU driver (`EnumDisplaySettingsW`) or rejected by `CDS_TEST`, or window/borderless resize blocked/clamped by the target runtime (e.g., exclusive fullscreen or container lock). |
| `UNTESTED` | Valid/eligible case not yet executed. |

> **Control Cases & Dual-Result Recording:**
> - `16:9` (`1920×1080`, `1280×720`) is the same-aspect control. For the owner's current goal, start with borderless `2560×720` and reduce the height to find the widest usable viewport on the laptop. The narrow profiles below retain their original vertical-expansion hypotheses as historical controls.
> - Every executed row must record **two separate outcomes**: **(1) Mechanism & Restore Result** (did the window/borderless/display change apply and restore cleanly?) and **(2) Viewport Result** (did active rendered scene/HUD/mouse meet criteria?).

### 1.2 Gate A — Research Gate (Master Prompt §21, Pre-POC)
Gate A accepts **research evidence only** before writing any POC code:
1. **Repository & License Audit:** Static audit of the 5 reference repositories at pinned SHAs, verified `LICENSE` checks (including `exytral` Commons Clause), and independent minimal architecture decision (`docs/REPOSITORY_RESEARCH.md`).
2. **Win32 / DPI / CCD Semantics & Safety Design:** Verified Microsoft Learn API semantics, read-only vs. mutating separation, UIPI/DPI awareness rules, single-monitor constraint, and independent watchdog/snapshot restore design (`docs/RENDERING_RESEARCH.md`).
3. **Hotsampling & Hypothesis Model:** Engine-dependency analysis, Plaza vs. Maze distinction, and falsifiable A1/B/A2 landmark measurement protocol.
4. **Distribution & Terms Audit:** Verified Steam EULA (`3198850_eula_0` §1, §2(a), §10(g)), HAEGIN ToS/Management Policy and VNGGames ToS (`VNG/ToU/110926` §7.1(c)(v) & `VNG/ToU/1226`). Local Steam build `26807139` is verified by manifest; no separate publisher confirmation was found for the proposed test.

### 1.3 Phase 0 — Pre-Game Runtime & Safety Gate (Before Any Game Testing)
Executed only after Gate A passes, **without launching or touching the game**:
1. **Read-Only Environment & Baseline Snapshot:**
   - Record actual local baseline (note: **`2560×1440` is an unverified target baseline**; the **local machine is currently `2560×1600 @ 75 Hz`**).
   - Log monitor/adapter identity (`EnumDisplayDevicesW` adapter + monitor `DeviceName`), orientation (`dmDisplayOrientation == DMDO_DEFAULT` / `0°`), current & registry `DEVMODE` (width, height, bpp, refresh rate, flags), CCD active paths (`QueryDisplayConfig` with `QDC_ONLY_ACTIVE_PATHS | QDC_VIRTUAL_MODE_AWARE`), and caller/target DPI awareness.
2. **Single-Monitor Stop Condition:**
   - Verify only **one active monitor** is attached/enabled. If the single-monitor condition is **not** met, **stop all write branches immediately** (`BLOCKED`) — do not disable monitors (`CM_Disable_DevNode`) or alter CCD topology.
3. **Driver Enumeration & `CDS_TEST` Validation:**
   - Enumerate all modes via `EnumDisplaySettingsW` (landscape `width >= height`, `0°` orientation only; no portrait).
   - Run `ChangeDisplaySettingsExW(..., CDS_TEST, ...)` on candidate matrix display modes. Mark absent modes or `DISP_CHANGE_BADMODE` as `UNSUPPORTED`; for other errors, log the code and classify as `FAIL` or `BLOCKED` by cause. Apply only after `DISP_CHANGE_SUCCESSFUL`.
4. **Harmless Win32 App Verification First:**
   - On a harmless controlled Win32 app (not the game), verify:
     - Window resize (`WIN-*`) and borderless same-client (`BLESS-*`) apply and restore exact `WINDOWPLACEMENT`, `GetWindowRect`, `GetClientRect` + `ClientToScreen`, `DWMWA_EXTENDED_FRAME_BOUNDS`, `GWL_STYLE`, and `GWL_EXSTYLE`.
     - **Timeout auto-revert** (10–15s unconfirmed), **panic/emergency restore hotkey**, and **crash recovery** (independent watchdog + persisted snapshot) restore the exact pre-test snapshot values.
5. **Desktop A/B/A Sanity:**
   - Switch actual baseline → a `CDS_TEST`-verified control mode (e.g., `1920×1080`) → actual baseline using transient flags (`0` / `CDS_FULLSCREEN`, never `CDS_UPDATEREGISTRY`), confirming exact snapshot restoration (mode, refresh rate, orientation, zero stale registry modes).

### 1.4 Gate B — In-Game Viewport Gate (Plaza & Maze Concluded Separately)
Executed only after **Phase 0 passes**, **installed build/channel is verified**, and **terms/permission to test the game are cleared** (otherwise `BLOCKED`):
1. **Static Screenshot Proof (Required):** Static A1 / B / A2 screenshots (captured before interactive tests) must prove **useful new world scene at the right edge** (excluding black bars, UI, stretching, or pixel interpolation). A route or turn that is visible earlier is the priority in Maze. Record avatar height in pixels and as a fraction of the active viewport to distinguish a smaller on-screen avatar from an actual camera pullback.
2. **Useful-Viewport Acceptance** (Section 2) and **Per-Edge, HUD, Mouse Mapping, Stability, and A/B/A Restore** checks all pass.
3. **Separate Environment Conclusions:** **Kaia Island Plaza** and **Maze / Obstacle Minigame** must be evaluated and concluded **separately**. Plaza passing Gate B does **not** unlock or substitute Gate B for Maze.

---

## 2. Useful-Viewport Acceptance Criteria

A target mode **B** achieves **Useful-Viewport Acceptance** only if **all** of the following hold:
1. **Useful New Scene at the Right Edge:** Static A1/B/A2 comparison shows a new right-side landmark or route beyond baseline. Compare each lower-height candidate with `2560×720` and the last usable candidate to identify actual gains, camera clamping, or loss of playability.
2. **True Client Render Adaptation:** The active rendered viewport (measured from actual render bounds, not assuming all black pixels are borders) adapts cleanly without unintended horizontal/vertical squashing or blind cropping.
3. **Zero Critical Clipping:** No gameplay-critical HUD element (movement/jump controls, chat, minimap/location, currency, interaction prompts, phone/menu buttons) is clipped off-screen or overlapped into an unusable state.
4. **1:1 Input Fidelity:** Mouse cursor position matches UI button hitboxes and world interaction targets across the center and all four corners of the active viewport.
5. **Visual Clarity & Stability:** Text and icons remain legible; no continuous resize flicker, black-screen lock, or Alt+Tab failure occurs.
6. **Clean Reversibility:** Restoring to actual baseline **A** leaves zero residual border artifacts, offset coordinates, or stuck display modes.

---

## 3. Core Definitions & Measurement Protocols

### 3.1 Per-Branch Snapshot & Logging Requirements
Before and after every branch (A1, B, A2), log:
- **Display & Adapter:** Adapter `DeviceName`, monitor identity, `dmDisplayOrientation` (`0°` / `DMDO_DEFAULT`), `DEVMODE` width/height/bpp/refresh rate/flags, CCD active path summary.
- **Process & Window:** `HWND`, `PID`, process start time (to prevent handle-reuse mismatch), caller & target DPI awareness context.
- **Geometry & Style:** `WINDOWPLACEMENT`, `GetWindowRect`, `GetClientRect` + `ClientToScreen`, `DWMWA_EXTENDED_FRAME_BOUNDS`, `GWL_STYLE`, `GWL_EXSTYLE`.
- **Restore Rule:** Always restore the **actual captured snapshot values** (never hardcode `2560×1440` or pass `NULL` `DEVMODE` assuming it matches pre-test state).

### 3.2 Static A1 / B / A2 Protocol (Before Interactive Tests)
Every test case captures static evidence **before** any movement, HUD toggling, or Alt+Tab stability tests:
- **Phase A1 (Baseline):** Game stationary at the designated spot in actual baseline mode. Do **not** move character; lock **position, camera direction, zoom, UI state, and camera collision**. Capture raw PNG screenshot + full state log (Section 3.1).
- **Phase B (Target):** Apply target window, borderless (same client), or `CDS_TEST`-verified display mode. Wait for settle (2–3s) without moving character/camera. Capture raw PNG screenshot + full state log.
- **Phase A2 (Restore):** Trigger restore to actual baseline snapshot. Capture raw PNG screenshot + full state log; verify all logged fields and static framing match **A1**.
- **Interference Rule:** If camera drift, animation, or camera-wall collision alters framing between A1, B, and A2, mark the run **`PARTIAL`** and retry once camera/collision is controlled.

### 3.3 Active Viewport & Static Object Comparison
- **Save Raw Images:** Store unedited raw PNGs for A1, B, and A2. **Never warp, stretch, or crop images to force alignment.**
- **Measure Active Viewport from Render Bounds:** Identify the true rendered scene boundary (do **not** treat all black pixels as borders, as dark shadows, night sky, or UI panels may contain black pixels).
- **Compare Static Objects & Four Edges:**
  - Measure **object-height-to-viewport ratio** on stationary world objects (e.g., Plaza fountain rim, square floor tiles, lamppost, fixed maze wall corners) to detect stretching or vertical scaling.
  - Compare **all four edges (Top, Bottom, Left, Right)** against A1 using stationary landmarks. Record the furthest new landmark on the right and any cropping or letterboxing elsewhere.

### 3.4 Per-Edge, HUD, Mouse Mapping & Stability Checks (After Static A1/B/A2)
Only after static A1/B/A2 screenshots are saved, reapply B in a separate run under the same preconditions; verify restore again after the checks below:
- **Per-Edge Checks:** Inspect Top (no leftover `WS_CAPTION`, no clipped top bar), Bottom (no taskbar occlusion, no clipped action/chat bar), Left & Right (no 1px DWM border bleed, no clipped side menus, symmetric centering if letterboxed/pillarboxed).
- **HUD Check:** Open and inspect main HUD, Phone/Menu overlay, Inventory/Bag, Map, and Chat; verify zero overlapping widgets, legible text, and accessible close (`X`) buttons.
- **Mouse Mapping Check (5 Points):** Test hover and click activation at Center, Top-Left, Top-Right, Bottom-Left, and Bottom-Right HUD/world targets.
- **Stability Check:** Hold Phase B for **≥ 60 seconds** of active movement/camera rotation, perform **3× Alt+Tab** cycles, and trigger at least one UI transition (Phone/Map).

### 3.5 Restore & Rollback Check (Harmless App First)
All restore mechanisms must pass on a **harmless Win32 app** in Phase 0 before any game test:
- **Normal Restore:** Tool restore action / toggle hotkey → A2 matches A1 snapshot.
- **Emergency / Panic Restore:** Panic hotkey (`Ctrl+Alt+Shift+R` equivalent) → immediate revert to snapshot.
- **Timed Auto-Revert (Display Modes):** Apply display mode without confirming → automatic revert to actual baseline snapshot after 10–15s.
- **Crash Recovery:** Simulate unexpected tool termination while resized/borderless/mode-switched → independent watchdog / persisted snapshot restores original display mode, window style, and placement.

### 3.6 Plaza vs. Maze Distinction
- **Kaia Island Plaza (Social Hub):** Open outdoor space with wide camera distance, dense HUD, and static architectural landmarks. Concluded independently for Gate B.
- **Maze / Obstacle Minigame:** Enclosed corridors with tight camera-to-wall collision, rapid movement/jumping, and edge-critical visibility. Concluded independently for Gate B; **Plaza passing Gate B does not unlock Gate B for Maze**.

---

## 4. Test Matrix

> **Pre-conditions:**
> 1. Gate A (research) must pass before Phase 0.
> 2. Phase 0 (single-monitor check, `EnumDisplaySettingsW` + `CDS_TEST`, harmless-app rollback, desktop A/B/A) must pass before any game test.
> 3. Installed build verification and terms/permission clearance are required before in-game Gate B tests (otherwise `BLOCKED`).
> 4. Window (`WIN-*`), Borderless same-client (`BLESS-*`), and Display (`DISP-*`) are split into separate Test IDs across all §31 matrix sizes.

| Test ID | Category | Target Size | Aspect | Mechanism | Gate | Expected Evidence | Initial Status |
|---|---|---|---|---|---|---|---|
| `P0-ENUM-01` | Phase 0 Read-Only | Local actual (`2560×1600 @ 75 Hz` observed; `2560×1440` unverified target) | Native | `EnumDisplayDevicesW`, `EnumDisplaySettingsW`, `QueryDisplayConfig`, single-monitor check | Phase 0 | Adapter/monitor ID, orientation `0°`, mode list, CCD paths, DPI awareness | `UNTESTED` |
| `P0-HARMLESS-01` | Phase 0 Safety | Harmless Win32 app + Desktop A/B/A | `16:9` / Native | Window, borderless, `CDS_TEST` mode, timeout/crash/emergency restore | Phase 0 | Snapshot before/after diff, 10–15s auto-revert log, crash watchdog log | `UNTESTED` |
| `BASE-01` | Baseline | Actual baseline (`2560×1440` target / `2560×1600` local) | Native | Native Desktop + Game Windowed/Borderless | Gate B | Full snapshot log, Plaza & Maze raw A1 PNGs | `BLOCKED` |
| `CTRL-WIN-1080` | 16:9 Control | `1920×1080` | `16:9` | Windowed (`SetWindowPos`) | Gate B | Mechanism/restore + viewport results, A1/B/A2 PNGs (Plaza & Maze) | `BLOCKED` |
| `CTRL-BLESS-1080` | 16:9 Control | `1920×1080` | `16:9` | Borderless same client (`SetWindowLongPtrW` + `SetWindowPos`) | Gate B | Mechanism/restore + viewport results, A1/B/A2 PNGs (Plaza & Maze) | `BLOCKED` |
| `CTRL-DISP-1080` | 16:9 Control | `1920×1080` | `16:9` | Display Mode (`EnumDisplaySettingsW` + `CDS_TEST` required) | Gate B | Enumeration/`CDS_TEST` proof, mechanism/restore + viewport results, A1/B/A2 PNGs | `BLOCKED` |
| `CTRL-WIN-720` | 16:9 Control | `1280×720` | `16:9` | Windowed (`SetWindowPos`) | Gate B | Mechanism/restore + viewport results, HUD/mouse, A1/B/A2 PNGs | `BLOCKED` |
| `CTRL-BLESS-720` | 16:9 Control | `1280×720` | `16:9` | Borderless same client (`SetWindowLongPtrW` + `SetWindowPos`) | Gate B | Mechanism/restore + viewport results, HUD/mouse, A1/B/A2 PNGs | `BLOCKED` |
| `CTRL-DISP-720` | 16:9 Control | `1280×720` | `16:9` | Display Mode (`EnumDisplaySettingsW` + `CDS_TEST` required) | Gate B | Enumeration/`CDS_TEST` proof, mechanism/restore + viewport results, A1/B/A2 PNGs | `BLOCKED` |
| `WIN-1920x1440` | Narrow Window | `1920×1440` | `4:3` | Windowed (`SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, object-height ratio, Plaza & Maze separate | `BLOCKED` |
| `BLESS-1920x1440` | Narrow Borderless | `1920×1440` | `4:3` | Borderless same client (`SetWindowLongPtrW` + `SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, render bounds, Plaza & Maze separate | `BLOCKED` |
| `DISP-1920x1440` | Narrow Display | `1920×1440` | `4:3` | Display Mode (`EnumDisplaySettingsW` + `CDS_TEST` required) | Gate B | Enumeration/`CDS_TEST` proof, static A1/B/A2 top/bottom edge proof, Plaza & Maze separate | `BLOCKED` |
| `WIN-1440x1080` | Narrow Window | `1440×1080` | `4:3` | Windowed (`SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, object-height ratio, Plaza & Maze separate | `BLOCKED` |
| `BLESS-1440x1080` | Narrow Borderless | `1440×1080` | `4:3` | Borderless same client (`SetWindowLongPtrW` + `SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, render bounds, Plaza & Maze separate | `BLOCKED` |
| `DISP-1440x1080` | Narrow Display | `1440×1080` | `4:3` | Display Mode (`EnumDisplaySettingsW` + `CDS_TEST` required) | Gate B | Enumeration/`CDS_TEST` proof, static A1/B/A2 top/bottom edge proof, Plaza & Maze separate | `BLOCKED` |
| `WIN-1350x1080` | Narrow Window | `1350×1080` | `5:4` | Windowed (`SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, object-height ratio, Plaza & Maze separate | `BLOCKED` |
| `BLESS-1350x1080` | Narrow Borderless | `1350×1080` | `5:4` | Borderless same client (`SetWindowLongPtrW` + `SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, render bounds, Plaza & Maze separate | `BLOCKED` |
| `DISP-1350x1080` | Narrow Display | `1350×1080` | `5:4` | Display Mode (`EnumDisplaySettingsW` + `CDS_TEST` required) | Gate B | Enumeration/`CDS_TEST` proof, static A1/B/A2 top/bottom edge proof, Plaza & Maze separate | `BLOCKED` |
| `WIN-1200x1080` | Narrow Window | `1200×1080` | `10:9` | Windowed (`SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, object-height ratio, Plaza & Maze separate | `BLOCKED` |
| `BLESS-1200x1080` | Narrow Borderless | `1200×1080` | `10:9` | Borderless same client (`SetWindowLongPtrW` + `SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, render bounds, Plaza & Maze separate | `BLOCKED` |
| `DISP-1200x1080` | Narrow Display | `1200×1080` | `10:9` | Display Mode (`EnumDisplaySettingsW` + `CDS_TEST` required) | Gate B | Enumeration/`CDS_TEST` proof, static A1/B/A2 top/bottom edge proof, Plaza & Maze separate | `BLOCKED` |
| `WIN-1080x1080` | Narrow Window | `1080×1080` | `1:1` | Windowed (`SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, object-height ratio, Plaza & Maze separate | `BLOCKED` |
| `BLESS-1080x1080` | Narrow Borderless | `1080×1080` | `1:1` | Borderless same client (`SetWindowLongPtrW` + `SetWindowPos`) | Gate B | Static A1/B/A2 top/bottom edge proof, render bounds, Plaza & Maze separate | `BLOCKED` |
| `DISP-1080x1080` | Narrow Display | `1080×1080` | `1:1` | Display Mode (`EnumDisplaySettingsW` + `CDS_TEST` required) | Gate B | Enumeration/`CDS_TEST` proof, static A1/B/A2 top/bottom edge proof, Plaza & Maze separate | `BLOCKED` |
| `WIDE-WIN-2560x1080` | Wide Control | `2560×1080` | `21:9` (`64:27`) | Windowed (`SetWindowPos`) | Gate B | Mechanism/restore + viewport results, static FOV comparison, Plaza & Maze PNGs | `BLOCKED` |
| `WIDE-BLESS-2560x1080` | Wide Control | `2560×1080` | `21:9` (`64:27`) | Borderless same client (`SetWindowLongPtrW` + `SetWindowPos`) | Gate B | Mechanism/restore + viewport results, static FOV comparison, Plaza & Maze PNGs | `BLOCKED` |
| `WIDE-DISP-2560x1080` | Wide Control | `2560×1080` | `21:9` (`64:27`) | Display Mode (`EnumDisplaySettingsW` + `CDS_TEST` required) | Gate B | Enumeration/`CDS_TEST` proof, mechanism/restore + viewport results, Plaza & Maze PNGs | `BLOCKED` |
| `WIDE-WIN-2560x720` | Wide Control | `2560×720` | `32:9` | Windowed (`SetWindowPos`) | Gate B | Mechanism/restore + viewport results, HUD clipping check, Plaza & Maze PNGs | `BLOCKED` |
| `WIDE-BLESS-2560x720` | Wide Control | `2560×720` | `32:9` | Borderless same client (`SetWindowLongPtrW` + `SetWindowPos`) | Gate B | Mechanism/restore + viewport results, HUD clipping check, Plaza & Maze PNGs | `BLOCKED` |
| `WIDE-DISP-2560x720` | Wide Control | `2560×720` | `32:9` | Display Mode (`EnumDisplaySettingsW` + `CDS_TEST` required) | Gate B | Enumeration/`CDS_TEST` proof, mechanism/restore + viewport results, Plaza & Maze PNGs | `BLOCKED` |

---

## 5. Execution & Evidence Checklist

For every executed row in Section 4, record:
1. **Environment & Identity Header:** Windows build, GPU driver version, monitor/adapter identity, orientation (`0°`), actual baseline mode/refresh (`2560×1600 @ 75 Hz` local vs. `2560×1440` unverified target), single-monitor verification, DPI awareness (caller & target), `HWND`/`PID`/process start time, and verified Play Together PC channel/build.
2. **Pre-Check Log:** Output of `EnumDisplaySettingsW` + `CDS_TEST` confirming whether each display-mode case is `SUPPORTED` vs. `UNSUPPORTED`.
3. **Artifacts & Dual Outcomes:** Raw unedited A1 / B / A2 PNGs (Plaza and Maze recorded separately), full placement/rect/style/DEVMODE JSON logs, **Mechanism & Restore Status**, and **Viewport Status** using the 6 status codes (`PASS` / `FAIL` / `PARTIAL` / `BLOCKED` / `UNSUPPORTED` / `UNTESTED`).

---

## 6. Valorant True Stretched

> **Scope & Safety Boundary:** Tab **Valorant True Stretched** switches the desktop display mode transiently on the selected active monitor (`ChangeDisplaySettingsExW` with `flags = 0` and explicit `DEVMODE` for `targetDeviceName`, never `CDS_UPDATEREGISTRY` or `NULL` `DEVMODE`) under per-target preflight preconditions and an independent watchdog (`15s` confirmation timeout, panic hotkey `Ctrl+Alt+R`, crash rollback preserving `dmPosition`, and topology/target mismatch refusal). No game memory modification, DLL injection, config-file tampering, or multi-monitor disabling (`CM_Disable_DevNode`) is permitted.

### 6.1 Automated Windows Test Matrix (`tests/app-valorant-smoke.ps1`, `tests/app-viewport-smoke.ps1` & Safety Gates)

| Test ID | Scenario | Verification Criteria | Oracle / Evidence | Initial Status |
|---|---|---|---|---|
| `PT-AUTO-PRESETS` | Dynamic Play Together presets | `ComputePreset` computes even-rounded `64:9`, `16:3`, `32:9` (`>= 640×200`, `W >= H`) for `1920×1080`, `2560×1440`, `3840×2160`; first run without `settings.json` defaults to Preset 1 (`64:9`) of current monitor; `Preset64x9`/`Preset16x3`/`Preset32x9` update inputs | `tests/app-viewport-smoke.ps1` + UIA | `UNTESTED` |
| `VAL-AUTO-SCAN` | Scan & UI state | `ScanAllDisplays()` enumerates all active `0°` monitors with `DeviceName`, `FriendlyName`, `IsPrimary`, `CurrentWidth/Height/Hz`, and `CDS_TEST` `Modes`; `ValMonitorCombo` hidden for 1 monitor and shown for `>= 2`; `ValMonitorInfo` non-empty, `ValResCombo` lists `>= 1` `4:3`/`5:4` mode, `ValHzCombo` auto-selects valid positive Hz | UIA tree + `ScanAllDisplays` contract + `PTViewScale.POC.exe list-modes` | `UNTESTED` |
| `VAL-AUTO-HZ` | Resolution -> Hz dynamic update | Select non-baseline mode (prefer `1600×1200`, then `1280×1024`, else first `4:3`/`5:4` candidate); `ValHzCombo` updates and defaults to the highest available Hz | UIA `SelectionPattern` + `ExpandCollapsePattern` | `UNTESTED` |
| `VAL-AUTO-TIMEOUT` | 15s auto-revert timeout | Invoke `ValApplyButton`; verify `current` switches to `(targetW, targetH, targetHz)` and `ValConfirmButton` appears; do not confirm; within `22s` display reverts to baseline and `registry` stays unchanged | `PTViewScale.POC.exe list-modes` | `UNTESTED` |
| `VAL-AUTO-CONFIRM-RESTORE` | Apply + Confirm + Restore | Invoke `ValApplyButton` -> `ValConfirmButton`; hold `2s` verifying mode stays at target; invoke `ValRestoreButton` -> display returns to baseline and `registry` stays unchanged | `PTViewScale.POC.exe list-modes` | `UNTESTED` |
| `VAL-AUTO-CRASH` | Apply + Confirm + Forced UI Kill | Invoke `ValApplyButton` -> `ValConfirmButton` -> `Kill()` UI process; independent watchdog restores baseline within `10s` and `registry` stays unchanged | `PTViewScale.POC.exe list-modes` | `UNTESTED` |
| `VAL-AUTO-MULTIMON` | Multi-monitor target & fail-closed refusal | `--display-watchdog` accepts `targetDeviceName`, preserves `dmPosition` on restore, and fails closed (`Active=false`) when `targetDeviceName` is missing/disconnected or CCD topology changes without calling `CM_Disable_DevNode`; unknown `ValDeviceName` in `settings.json` falls back to `IsPrimary` | `--display-watchdog` + `ValDeviceName` persistence + `list-monitors` | `UNTESTED` |
| `VAL-AUTO-REGISTRY` | Registry untouched invariant | Across all apply/confirm/timeout/restore/crash phases, `EnumDisplaySettingsW(..., ENUM_REGISTRY_SETTINGS)` equals pre-test baseline | `PTViewScale.POC.exe list-modes` (`registry`) | `UNTESTED` |
| `VAL-AUTO-PREVIEW` | Visual preview capture | Capture PerMonitorV2 `PrintWindow` client PNGs of `TabPlayTogether`, `TabValorant`, and `TabCustomGame` to `.scratch/preview-pt.png`, `.scratch/preview-valorant.png`, and `.scratch/preview-custom.png` | Valid PNG (`89 50 4E 47`, non-zero bytes) | `UNTESTED` |
| `VAL-AUTO-EXIT-RESTORE` | Auto-restore on target process exit | Launch with `PTVIEWSCALE_VAL_PROCESS` fixture; verify `ValAutoRestoreOnExit` defaults `On` (including legacy `settings.json`), holds mode while fixture has not started, and auto-restores baseline + updates `ValStateText` after fixture exits | `PTViewScale.POC.exe list-modes` + UIA `ValStateText` | `UNTESTED` |
| `UI-AUTO-I18N` | Bilingual `VI \| EN` toggle & persistence | `LanguageToggle` defaults to `VI`, switches all UI/tray/status strings between Vietnamese and English immediately, and persists `Language` (`"vi"`/`"en"`) in `settings.json` with legacy fallback to `"vi"` | `tests/app-viewport-smoke.ps1` + UIA `LanguageToggle` | `UNTESTED` |
| `UI-AUTO-HOTKEYS` | Customizable hotkeys & conflict warning | `HotkeyBinding` validates `Ctrl`/`Alt`/`Shift` + `A–Z`/`0–9`/`F1–F12`, deduplicates `ToggleHotkey`/`RestoreHotkey`, persists in `settings.json`, supports `EditToggleHotkey`/`EditRestoreHotkey` capture/cancel, and shows `HotkeyWarningText` on `RegisterHotKey` conflict | `tests/app-viewport-smoke.ps1` + UIA `EditToggleHotkey`/`EditRestoreHotkey`/`HotkeyWarningText` | `UNTESTED` |
| `UI-AUTO-LOGS` | Diagnostic logging & version metadata | `AppLogger` writes `[yyyy-MM-dd HH:mm:ss] [LEVEL] message` to `%LOCALAPPDATA%\PTViewScale\logs\ptviewscale.log` (or `ptviewscale.fixture.log` in fixture mode), rotates at 256 KB, exposes tray `Open logs`, and `HeaderVersion` displays `v1.1.0` | `PTViewScale.exe` launch + log file inspection + UIA `HeaderVersion` | `UNTESTED` |
| `V11-AUTO-PROFILES` | Custom profiles & tray sync | Inline `+ Lưu` / `+ Save` creates up to 5 `PtProfile`/`ValProfile` chips, applies/deletes cleanly, persists in `settings.json`, and syncs to tray `Quick presets` | `tests/app-viewport-smoke.ps1` + UIA `PtSaveProfileButton`/`PtProfileChip_0` | `UNTESTED` |
| `V11-AUTO-CUSTOM-GAME` | Tab 3 Custom Game & mutual exclusion | `CustomWindowScanner.ListCandidateWindows()` enumerates candidate windows with `IsElevated`; `TabCustomGame` switches `Borderless` / `Display` panels and enforces mutual exclusion across all 3 tabs | `tests/app-viewport-smoke.ps1` + UIA `TabCustomGame` | `UNTESTED` |
| `V11-AUTO-GPU-DIAG` | GPU Scaling Assistant & Diagnostics export | `GpuDiagnostics.DetectPrimaryGpu()` populates `ValGpuNameText`/`ValGpuGuideText`; `ExportDiagnosticReport("1.1.0", ...)` writes report omitting `Environment.UserName` | `tests/app-viewport-smoke.ps1` + `tests/app-valorant-smoke.ps1` | `UNTESTED` |
| `V11-AUTO-UPDATE` | Offline update check | `UpdateService.CheckForUpdatesAsync("1.1.0")` detects `UpdateAvailable=true` for `PTVIEWSCALE_UPDATE_MOCK_TAG=v1.2.0` and `false` for `v1.1.0`, updating `UtilityStatusText` | `tests/app-viewport-smoke.ps1` + UIA `CheckUpdateButton` | `UNTESTED` |
| `REL-AUTO-PACKAGE` | Release packaging & SHA256 verification | `tools/build-release.ps1` builds `PTViewScale-v1.1.0-win-x64.zip` + `SHA256SUMS.txt`, verifies `--viewport-watchdog` and `--display-watchdog` on the packaged `PTViewScale.exe`, and updates `.scratch/PTViewScale-win-x64` | `tools/build-release.ps1` + `Get-FileHash` + watchdog handshake | `UNTESTED` |

### 6.2 Manual In-Game Verification Checklist (`Practice Range`)

Execute only after `tests/app-valorant-smoke.ps1` passes and single-monitor preconditions hold. Evaluate **(a)** and **(b)** as **two separate criteria** — never treat "no black bars" as proof of True Stretched:

1. **(a) Full Panel / No Black Bars (Fill Check):**
   - [ ] Confirm GPU/display scaling fills the entire physical panel (`0 px` black pillarbox/letterbox bars on Left, Right, Top, and Bottom edges).
   - [ ] Record whether GPU scaling (`Full-screen` / `Override scaling mode set by games and programs`) was required to eliminate black bars.
   - [ ] Note explicitly: passing **(a)** alone only proves panel fill, **not** True Stretched 3D geometry.
2. **(b) True Stretched 3D Geometry & Character Model Check (Aspect/FOV Check):**
   - [ ] Stand at a fixed spot in **Practice Range** facing stationary bots/target board; capture static **A1** (native `16:9`/`16:10`) and **B** (`4:3`/`5:4` target) screenshots without moving camera or crosshair.
   - [ ] Verify Valorant in-game settings (`Display Mode: Fullscreen` or `Windowed Fullscreen` per test row, `Aspect Ratio Method: Fill`).
   - [ ] Measure horizontal-to-vertical pixel ratio of stationary 3D world objects (bot torso/head width vs. height, square crate/target, circular ability/reticle ring) between **A1** and **B** to confirm **3D models and world geometry actually stretch horizontally** (wider apparent target width in physical screen space), rather than merely cropping `16:9` or stretching only 2D HUD overlays.
   - [ ] Verify 5-point mouse/cursor alignment in Buy Menu / Settings / HUD and clean **A2** restore back to native baseline (`registry` untouched).

### 6.3 External 27" `2560×1440` Monitor Re-Verification Checklist (`Second screen only`)

When the project owner connects the external 27" `2560×1440` monitor:
- [ ] Set Windows projection (`Win+P`) to **Second screen only** so single-monitor preconditions hold (`ActiveGdiSourceCount == 1`, `AttachedMonitorCount == 1`, `CcdActivePathCount == 1`).
- [ ] Run `PTViewScale.POC.exe list-modes` and `ScanDisplay` to record the 27" baseline (`2560×1440 @ native Hz`), enumerated `4:3`/`5:4` modes (e.g., `1920×1440`, `1440×1080`, `1280×1024`), and highest supported refresh rate.
- [ ] Re-run `tests/app-valorant-smoke.ps1` on the 27" monitor and confirm `VAL-AUTO-SCAN`, `VAL-AUTO-HZ`, `VAL-AUTO-TIMEOUT`, `VAL-AUTO-CONFIRM-RESTORE`, `VAL-AUTO-CRASH`, and `VAL-AUTO-REGISTRY` all `PASS` back to `2560×1440`.
- [ ] Re-verify **Practice Range** checklist §6.2 **(a)** Full Panel (no black bars) and **(b)** True Stretched 3D model horizontal stretch on the 27" panel, recording GPU scaling behavior and final A2 restore.
