# PT ViewScale — Obsidian Release Candidate Checklist (§35 & §36)

**Target Version:** `v1.1.0`  
**Branch:** `main`  
**Checklist Date:** 2026-11-28

## 1. Acceptance Criteria (§35)

### P0 — Correctness
- [x] Preview 64:9 không bị clipping (`ViewportGeometry.cs` + `tests/viewport-geometry-check.ps1` PASS; visual screenshot verified).
- [x] Preview geometry đúng tỷ lệ (`16:9`, `32:9`, `16:3`, `64:9`, `21:9`, `4:3`, `5:4`, oversized `3200×360` PASS).
- [x] Label không ép kích thước viewport (`64:9` rendered above band, `2560 × 360` rendered below band when `ViewportHeight < 58`).
- [x] Visual Mode và Technical Mode dùng chung geometry (`ViewportGeometry.Compute`).
- [x] Không có nhãn FOV sai ngữ nghĩa.
- [x] Hz dropdown không cắt chữ quan trọng (`200 Hz (Max)` fully visible in `valorant.png`, `app-valorant-smoke.ps1` 8/8 PASS).
- [x] GPU Scaling state chính xác (`HƯỚNG DẪN` / `GUIDE` badge + vendor steps).
- [x] Apply/Restore đúng hành vi (`app-viewport-smoke.ps1` 17/17 PASS, `app-valorant-smoke.ps1` 8/8 PASS).
- [x] Global hotkeys hoạt động (`app-viewport-smoke.ps1` PASS).
- [x] Emergency Restore hoạt động (`Ctrl+Alt+R` verified in smoke suite).
- [x] Rollback 15 giây hoạt động (watchdog-synced countdown verified).
- [x] Watchdog hoạt động (process exit / crash auto-restore verified).

### P1 — Visual Quality
- [x] Workspace cân đối (`docs/obsidian-release/screenshots/*.png` verified).
- [x] Preview tận dụng tốt không gian (`MinHeight="230"`, balanced two-column grid).
- [x] Typography dễ đọc.
- [x] Preset có minh họa trực quan (proportional mini wireframes for `64:9`, `16:3`, `32:9`).
- [x] Numeric input có label riêng (`Chiều rộng (px)` / `Chiều cao (px)`).
- [x] Valorant không lặp lại thông số không cần thiết (single prominent `HIỆN TẠI → MỤC TIÊU` block).
- [x] Game khác có placeholder (`Chọn cửa sổ game hoặc ứng dụng` / `Select a game or app window`).
- [x] Refresh icon đúng ngữ nghĩa (RefreshCw circular outline path).
- [x] Settings giữ bố cục tinh giản + compact ArrowLeft `Quay lại` button.
- [x] Trang Phím tắt dễ hiểu (keyboard icon, description, `Bấm để chỉnh sửa` guidance, hotkey badge).
- [x] About sử dụng logo chính thức (vector Path matching Header).
- [x] Header và About cùng nhận diện.
- [x] Action Bar phù hợp từng ngữ cảnh.
- [x] Không thêm tính năng trang trí thừa.

### P2 — Release Readiness
- [x] Build thành công (`Release`: `0 Warning(s), 0 Error(s)`).
- [x] Smoke tests được thực hiện (`app-viewport-smoke.ps1` 17/17 PASS, `app-valorant-smoke.ps1` 8/8 PASS).
- [x] Geometry regression tests được thực hiện (`tests/viewport-geometry-check.ps1` PASS).
- [x] Virtual DPI (`100%–200%`) geometry được kiểm thử; physical `1080p` & mixed-DPI multi-monitor **UNVERIFIED**.
- [x] VI / EN không clipping (app + `web/` synced).
- [x] Keyboard navigation hoạt động (`AutomationId` preserved, web `#float-bar` `inert` fixed).
- [x] Không làm mất preset (`app-viewport-smoke.ps1` PASS).
- [x] Không làm mất cấu hình (`LoadSettings` / `SaveSettings` PASS).
- [x] Có báo cáo hiệu năng (`docs/obsidian-release/PERFORMANCE_REPORT.md`, post-integration metrics recorded).
- [x] Có screenshot thực tế sau tích hợp (`docs/obsidian-release/screenshots/` — 9 PNGs + synced `web/assets/*.png`).
- [x] Có danh sách vấn đề chưa xác minh (`UI_AUDIT.md`, `REGRESSION_TEST_REPORT.md` — live in-game, physical 1080p, mixed-DPI multi-monitor).
- [x] Website assets & copy đã được kiểm tra và đồng bộ (`web/index.html`, `web/app.js`, `web/assets/*.png`).
- [x] Không có lỗi nghiêm trọng chưa xử lý trong phạm vi phát hành.

## 2. Delivery Status (§36)

| Artifact | Path | Status |
|---|---|---|
| Design System | `docs/obsidian-release/DESIGN_SYSTEM.md` | **Ready** |
| UI Audit | `docs/obsidian-release/UI_AUDIT.md` | **Ready** |
| Regression Test Report | `docs/obsidian-release/REGRESSION_TEST_REPORT.md` | **Ready** |
| Performance Report | `docs/obsidian-release/PERFORMANCE_REPORT.md` | **Ready** (post-integration measured) |
| Release Checklist | `docs/obsidian-release/RELEASE_CHECKLIST.md` | **Ready** |
| Geometry Spec Sync | `docs/ui-polish/preview-geometry-spec.md` | **Synced** with `ViewportGeometry.cs` |
| Geometry Acceptance Test | `tests/viewport-geometry-check.ps1` | **PASS** |
| Website Sync | `web/index.html`, `web/app.js`, `web/assets/*.png` | **Synced** |
| Final RC Screenshots | `docs/obsidian-release/screenshots/` | **Captured (9 PNGs)** |

## 3. Release Recommendation

**READY FOR OBSIDIAN RELEASE CANDIDATE (`v1.1.0`):** All automated geometry checks, Release build (`0 warnings / 0 errors`), full UI smoke suites (`17/17` + `8/8`), post-integration performance capture, and visual screenshots are verified. Live in-game (Play Together Plaza/Maze, Valorant Practice Range), physical `1080p`, and physical mixed-DPI multi-monitor checks remain honestly documented as `UNVERIFIED`.
