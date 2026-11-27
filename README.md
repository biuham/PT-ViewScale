<div align="center">
  <img src="docs/assets/logo.svg" alt="PT ViewScale Logo" width="88" height="88" />
  <h1>PT ViewScale</h1>
  <p><strong>Khung nhìn siêu rộng &amp; Màn hình béo cho Windows · Ultrawide Borderless &amp; True Stretched Utility</strong></p>
  <p>
    <a href="https://github.com/biuham/PT-ViewScale/releases/latest">
      <img src="https://img.shields.io/github/v/release/biuham/PT-ViewScale?label=Release&amp;color=0284C7&amp;style=flat-square" alt="Latest Release" />
    </a>
    <img src="https://img.shields.io/badge/Platform-Windows%20x64-0E1B2B?style=flat-square" alt="Windows x64" />
    <img src="https://img.shields.io/badge/.NET-10%20Portable-0E1B2B?style=flat-square" alt=".NET 10 Portable" />
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/License-MIT-0E1B2B?style=flat-square" alt="MIT License" />
    </a>
  </p>
  <p>
    <a href="https://github.com/biuham/PT-ViewScale/releases/latest"><strong>Tải bản mới nhất / Download Latest</strong></a>
    · <a href="#tiếng-việt">Tiếng Việt</a>
    · <a href="#english">English</a>
  </p>
</div>

Tiện ích Windows x64 gọn nhẹ giúp bật khung nhìn siêu rộng không viền cho **Play Together**, chuyển độ phân giải **True Stretched (4:3 / 5:4)** cho **Valorant**, và tùy chỉnh khung/màn hình cho **Game khác** bằng Win32 API chuẩn, kèm tiến trình watchdog tự khôi phục an toàn.

---

## Tiếng Việt

### Tính năng chính

- **Play Together — Khung nhìn siêu rộng không viền:**
  - Tự tính 3 preset theo độ phân giải màn hình hiện tại (`64:9`, `16:3`, `32:9`) hoặc nhập kích thước tùy chỉnh.
  - Giữ nguyên độ phân giải desktop, chỉ thay đổi khung cửa sổ game.
- **Valorant — True Stretched đa màn hình & Trợ lý GPU Scaling:**
  - Quét toàn bộ màn hình đang hoạt động, chọn màn hình mục tiêu, độ phân giải `4:3` / `5:4` và tần số quét (`Hz`) cao nhất được driver hỗ trợ.
  - Hộp xác nhận **15 giây** (tự hoàn tác nếu không bấm giữ), tự khôi phục màn hình gốc khi thoát Valorant, và không ghi đè cấu hình vĩnh viễn vào registry (`CDS_UPDATEREGISTRY` không bao giờ được dùng).
  - Tự nhận diện GPU chính (NVIDIA / AMD / Intel) trong mục hướng dẫn 3 bước, hiển thị hướng dẫn bật Full-screen / Full panel và nút mở nhanh phần mềm điều khiển GPU.
- **Game khác (Custom Game):**
  - Quét các cửa sổ game đang chạy, cảnh báo nếu game đang chạy quyền Admin (UIPI), hỗ trợ 2 chế độ: **Khung không viền (Borderless)** hoặc **Đổi độ phân giải + Hz** (kèm xác nhận 15 giây và tự khôi phục khi game thoát).
  - Khóa chéo an toàn giữa 3 tab: chỉ một phiên hoạt động tại một thời điểm, `Ctrl+Alt+R` khôi phục ngay phiên đang bật.
- **Preset cá nhân (tối đa 5 mỗi tab) & Đồng bộ khay hệ thống:**
  - Lưu nhanh preset ngay trong tab Play Together và Valorant (`+ Lưu`), bấm chip để áp dụng hoặc `×` để xóa, đồng bộ trực tiếp vào menu **Preset nhanh** ở khay hệ thống.
- **Kiểm tra cập nhật & Xuất báo cáo chẩn đoán:**
  - Kiểm tra phiên bản mới từ GitHub Releases (`Kiểm tra cập nhật`) và xuất file báo cáo chẩn đoán ẩn danh tên người dùng (`Xuất báo cáo chẩn đoán`) ngay trong giao diện hoặc khay hệ thống.
- **Song ngữ tức thì (`VI | EN`):**
  - Nút chuyển `VI` / `EN` ngay góc phải tiêu đề, đổi toàn bộ giao diện, thông báo trạng thái, hướng dẫn 3 bước và menu khay hệ thống, lưu vào `settings.json`.
- **Tùy chỉnh phím tắt & cảnh báo trùng phím:**
  - Mặc định `Ctrl+Alt+Z` (bật/tắt theo tab) và `Ctrl+Alt+R` (khôi phục ngay).
  - Bấm trực tiếp vào cụm phím ở chân trang để đổi tổ hợp (`Ctrl` / `Alt` / `Shift` + `A–Z`, `0–9`, `F1–F12`), tự kiểm tra trùng nhau và hiện cảnh báo nếu phím tắt bị ứng dụng khác (NVIDIA, AMD, Unikey…) chiếm.
- **Khay hệ thống & Khởi động cùng Windows:**
  - Tùy chọn thu gọn xuống khay hệ thống khi bấm `X` và khởi động cùng Windows (`--tray`).

### Tải về & Sử dụng nhanh

1. Tải file `PTViewScale-v1.1.0-win-x64.zip` từ trang **Releases** của `biuham/PT-ViewScale` và giải nén vào một thư mục riêng.
2. Chạy `PTViewScale.exe`.
3. **Nếu Windows SmartScreen hiện cảnh báo *"Windows protected your PC"*:**
   - Do bản phát hành cộng đồng chưa mua chứng chỉ Code Signing thương mại, Windows có thể hiện cảnh báo SmartScreen ở lần chạy đầu.
   - Bấm **More info** (*Thông tin thêm*) → **Run anyway** (*Vẫn chạy*). Bạn có thể đối chiếu mã SHA-256 trong `SHA256SUMS.txt` trước khi chạy.
4. **Play Together:** Mở game ở chế độ cửa sổ bình thường → chọn preset hoặc nhập kích thước → bấm **Bật khung rộng** (hoặc `Ctrl+Alt+Z`).
5. **Valorant:** Chọn màn hình, độ phân giải `4:3` / `5:4` và `Hz` cao nhất → bấm **Áp dụng** → bấm **Giữ cấu hình** trong 15 giây. Nếu còn viền đen 2 bên, bật **Full Panel / Full-screen scaling** trong AMD Software hoặc NVIDIA Control Panel.

### Minh bạch kỹ thuật & Miễn trừ trách nhiệm

- **Chỉ dùng Win32 API hợp lệ của Windows:** `EnumDisplaySettingsW`, `ChangeDisplaySettingsExW` (chế độ tạm thời `flags = 0`), `SetWindowPos`, `SetWindowLongPtr`, `RegisterHotKey`.
- **Không can thiệp game:** Không DLL injection, không đọc/sửa bộ nhớ tiến trình game, không sửa file cấu hình game, không can thiệp anti-cheat.
- **Watchdog độc lập:** Nếu app chính bị tắt đột ngột, tiến trình watchdog riêng sẽ tự khôi phục cửa sổ hoặc chế độ màn hình về trạng thái ban đầu khi điều kiện an toàn còn khớp.
- **Miễn trừ trách nhiệm:** Người dùng tự chịu trách nhiệm tuân thủ Điều khoản dịch vụ (ToS) của nhà phát hành game khi sử dụng công cụ thay đổi cửa sổ hoặc độ phân giải màn hình.

### Khắc phục sự cố & Nhật ký chẩn đoán (Logs)

- Nhật ký hoạt động và lỗi được lưu tại:
  `%LOCALAPPDATA%\PTViewScale\logs\ptviewscale.log` (tự xoay vòng khi vượt 256 KB, không ghi thông tin cá nhân).
- Mở nhanh bằng cách chuột phải vào biểu tượng **PT ViewScale** ở khay hệ thống → **Mở thư mục log**.
- Khi báo lỗi trên GitHub Issues, vui lòng đính kèm file `ptviewscale.log` và mô tả cấu hình màn hình đang dùng.

### Build & Kiểm thử từ mã nguồn

Yêu cầu **.NET 10 SDK (x64)** trên Windows:

```powershell
# Đóng gói bản phát hành + SHA256SUMS.txt vào .scratch/release/
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\build-release.ps1 -Dotnet (Get-Command dotnet).Source

# Chạy các bộ kiểm thử smoke
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\poc-readonly-smoke.ps1 -EntryPoint .\.scratch\PTViewScale-win-x64\PTViewScale.POC.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\app-viewport-smoke.ps1 -Dotnet (Get-Command dotnet).Source
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\app-valorant-smoke.ps1 -Dotnet (Get-Command dotnet).Source
```

---

## English

### Key Features

- **Play Together — Borderless Ultrawide Viewport:**
  - Automatically computes 3 presets from your current monitor width (`64:9`, `16:3`, `32:9`) or accepts custom dimensions.
  - Keeps your desktop resolution untouched and only resizes the game window frame.
- **Valorant — Multi-Monitor True Stretched & GPU Scaling Assistant:**
  - Scans all active displays, lets you pick the target monitor, `4:3` / `5:4` resolution, and highest driver-supported refresh rate (`Hz`).
  - Includes a **15-second confirmation banner** (auto-reverts if unconfirmed), auto-restores the original display when Valorant exits, and never writes permanent display modes to the registry (`CDS_UPDATEREGISTRY` is never used).
  - Detects your primary GPU (NVIDIA / AMD / Intel) inside the 3-step guide, shows vendor-specific Full-screen / Full panel instructions, and provides a quick-launch button for the GPU control panel.
- **Custom Game (Tab 3):**
  - Scans running game windows, warns when a target runs elevated (UIPI), and supports both **Borderless frame** resizing and **Display resolution + Hz** switching (with 15s confirmation and auto-restore on process exit).
  - Enforces strict mutual exclusion across all 3 tabs; `Ctrl+Alt+R` restores whichever session is active.
- **Custom Profiles (up to 5 per tab) & Tray Sync:**
  - Save inline presets in Play Together and Valorant (`+ Save`), click a chip to apply or `×` to delete, synced directly to the **Quick presets** tray submenu.
- **Update Check & Diagnostic Report Export:**
  - Check GitHub Releases for newer versions (`Check for updates`) and export a username-redacted diagnostic report (`Export diagnostics`) from the UI or tray menu.
- **Instant Bilingual UI (`VI | EN`):**
  - Compact `VI` / `EN` toggle in the top-right header switches all UI labels, status messages, 3-step guide, and system tray menu immediately, persisted in `settings.json`.
- **Customizable Global Hotkeys & Conflict Warning:**
  - Defaults to `Ctrl+Alt+Z` (toggle active tab) and `Ctrl+Alt+R` (restore immediately).
  - Click either shortcut in the footer to rebind (`Ctrl` / `Alt` / `Shift` + `A–Z`, `0–9`, `F1–F12`), with duplicate prevention and an amber warning if another app (NVIDIA, AMD, Unikey, etc.) already holds the shortcut.
- **System Tray & Start with Windows:**
  - Optional minimize-to-tray on close and Start with Windows (`--tray`).

### Download & Quick Start

1. Download `PTViewScale-v1.1.0-win-x64.zip` from the **Releases** page of `biuham/PT-ViewScale` and extract it to a folder.
2. Launch `PTViewScale.exe`.
3. **If Windows SmartScreen shows *"Windows protected your PC"*:**
   - Because this community release is not signed with a commercial Code Signing certificate, Windows may show SmartScreen on first launch.
   - Click **More info** → **Run anyway**. You can verify the archive hash against `SHA256SUMS.txt` before running.
4. **Play Together:** Open the game in normal windowed mode → pick a preset or enter custom dimensions → click **Enable wide view** (or press `Ctrl+Alt+Z`).
5. **Valorant:** Select your monitor, a `4:3` / `5:4` resolution, and highest `Hz` → click **Apply** → click **Keep changes** within 15 seconds. If black bars remain, enable **Full Panel / Full-screen scaling** in AMD Software or NVIDIA Control Panel.

### Technical Transparency & Disclaimer

- **Standard Win32 APIs only:** `EnumDisplaySettingsW`, `ChangeDisplaySettingsExW` (transient `flags = 0`), `SetWindowPos`, `SetWindowLongPtr`, `RegisterHotKey`.
- **Zero game tampering:** No DLL injection, no process memory reading/writing, no game config modification, and no anti-cheat interference.
- **Independent watchdog:** If the main UI exits unexpectedly, the watchdog process restores the window or display mode back to baseline when safety preconditions match.
- **Disclaimer:** Users are solely responsible for complying with each game publisher's Terms of Service when adjusting window frames or display modes.

### Troubleshooting & Diagnostic Logs

- Diagnostic logs are written to:
  `%LOCALAPPDATA%\PTViewScale\logs\ptviewscale.log` (auto-rotates at 256 KB; no personal data is logged).
- Right-click the **PT ViewScale** tray icon → **Open logs** to open the log folder directly.
- When filing a GitHub issue, please attach `ptviewscale.log` along with your monitor setup details.

### Build & Test from Source

Requires **.NET 10 SDK (x64)** on Windows:

```powershell
# Build release package + SHA256SUMS.txt into .scratch/release/
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\build-release.ps1 -Dotnet (Get-Command dotnet).Source

# Run smoke test suites
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\poc-readonly-smoke.ps1 -EntryPoint .\.scratch\PTViewScale-win-x64\PTViewScale.POC.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\app-viewport-smoke.ps1 -Dotnet (Get-Command dotnet).Source
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\app-valorant-smoke.ps1 -Dotnet (Get-Command dotnet).Source
```

---

## License

[MIT License](LICENSE)
