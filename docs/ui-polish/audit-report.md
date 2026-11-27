# PT ViewScale — Obsidian Final Polish Audit Report

**Branch:** `feat/obsidian-final-polish`  
**Base:** `main` (`d73921c` — Obsidian Edition UI redesign)  
**Scope:** UI/UX precision polish only. Zero changes to core Win32 viewport/display scaling, watchdog, 15s rollback, crash recovery, or anti-cheat safety boundaries.

## P0 Fixes (Critical Visual / Accuracy Defects)

1. **Accurate Play Together Viewport Preview Geometry**
   - **Before:** Fixed `264×148` frame with `MinHeight="74"` caused `64:9` (`2560×360` on `2560×1440`) to render at ~50% monitor height instead of its true 25%.
   - **After:** Added pure `UI/ViewportGeometry.cs` (`ViewportGeometry.Compute(...)`) and wired `MainWindow.UpdateSizePreview()` dynamically to the available right-column container size. `64:9` now renders at exact **25%** height (`32:9` = **50%**, `16:3` = **33.3%**, `16:9` = **100%**). Verified by `tests/viewport-geometry-check.ps1`.
   - Removed misleading `TỶ LỆ / FOV` claim; replaced with honest 3-column metrics (`KHUNG MỤC TIÊU`, `CHIỀU CAO`, `CHẾ ĐỘ`).

2. **Valorant Text Clipping & Honest GPU Scaling Status**
   - **Before:** Long resolution/Hz/GPU strings clipped with `...`, and GPU Scaling implied verified readiness.
   - **After:** Removed `TextTrimming` clipping on Valorant preview/metric text (`ValStage3Sub`, `ValPreviewBannerText`, `ValMetricGpuVal`, `ValMetricSafetyVal`), consolidated into a crisp `Gốc → Mục tiêu` summary, and made the `Trợ lý GPU Scaling` expander explicitly state that Full Panel must be enabled in the GPU driver (not auto-verified). Added a circle → stretched-ellipse vector cue in the 3-stage comparison.

3. **Update Status Isolated from Diagnostics**
   - **Before:** Diagnostics export wrote status into `UtilityStatusText`, bleeding Update Check state across Settings sections.
   - **After:** Dedicated `DiagnosticStatusText` (`AutomationId="DiagnosticStatusText"`) inside Settings → Diagnostics; Update Check status remains exclusively inside Settings → Updates.

## P1 Fixes (Typography, Hierarchy, Independent Settings & About)

1. **Header & Navigation**
   - Upgraded default window to `880×680` (`MinWidth="640"`, `MinHeight="560"`), responsive 2-column → 1-column below `720` DIP.
   - Refined header: `38` DIP logo, `22` DIP Bold `PT ViewScale`, subtle `Your screen. Your rules. | 視野を広げる。` tagline; removed loud header pills and moved `HeaderVersionText` cleanly to the Settings footer.
   - Upgraded Play Together numeric inputs (`28` DIP bold tabular numbers) and preset cards.

2. **Contextual Action Bar & Independent Settings**
   - When `SettingsViewPanel` is open and no scaling session is active, the game Action Bar (`Bật khung rộng` / `Chờ game`) is hidden and replaced with a clean footer (`PT ViewScale · Obsidian Edition` | `v1.1.0 · MIT License`).
   - When a scaling session IS active, a compact `Khôi phục ngay` button appears in the Settings footer so emergency recovery is always one click away.
   - Flattened Settings sections (`Chung`, `Phím tắt`, `Cập nhật`, `Chẩn đoán`) from nested cards to clean horizontal rows with `#222933` dividers.

3. **About Brand Page (`Thông tin`)**
   - Centered Apple × Linear layout: tilted subtle viewport outline frames behind a `68×68` logo badge, `視野を広げる。`, `PT ViewScale`, italic `Obsidian Edition` (`Georgia` `#A8C5E5`), `Your screen. Your rules.`, dynamic `Version 1.1.0 · Open Source · MIT License`, 4 external links (`Website ↗`, `GitHub ↗`, `Releases ↗`, `Báo lỗi ↗`), and safety statement (`Native Windows API · Automatic Recovery`).

## P2 Fixes (Motion & Feedback)

- Lightweight 150ms EaseOut opacity fade on tab/settings transitions (toggleable in Settings → Chung; zero background animation loops).
- Non-blocking `ToastBanner` (`2.6s` auto-hide via single `DispatcherTimer`) for preset save/delete, scan, update check, diagnostic export, and hotkey save.
