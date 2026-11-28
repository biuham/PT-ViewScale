# SECURITY_REVIEW — PT ViewScale Release Optimization (Track 2)

> **Trạng thái kiểm tra:** `STATIC REVIEW` toàn bộ mã nguồn trong `src/PTViewScale/` (13 file `.cs` + 5 file `.xaml`) và `src/PTViewScale.POC/` (5 file `.cs`), cùng metadata chữ ký số của `<Desktop>\PTViewScale.exe`.
> **Lưu ý tuân thủ (Sections 25, 26, 33):** Phân tích tĩnh không thay thế kiểm thử runtime hay quét antivirus thực tế. Tài liệu này **không** tuyên bố "antivirus clean" và **không** đưa ra cam kết tuyệt đối về anti-cheat.

---

## 1. Kiểm kê P/Invoke & Win32 API (Section 25)

### 1.1. `src/PTViewScale/` (khai báo trực tiếp)

| DLL | Hàm Win32 | Vị trí (`file:line`) | Mục đích sử dụng |
|---|---|---|---|
| `user32.dll` | `EnumWindows` | `CustomWindowScanner.cs:18` | Liệt kê cửa sổ top-level cho tab Custom Game |
| `user32.dll` | `IsWindowVisible` | `CustomWindowScanner.cs:19` | Lọc cửa sổ đang hiển thị |
| `user32.dll` | `GetWindowThreadProcessId` | `CustomWindowScanner.cs:20` | Lấy PID sở hữu cửa sổ |
| `user32.dll` | `GetWindowTextW` | `CustomWindowScanner.cs:21` | Đọc tiêu đề cửa sổ hiển thị trong danh sách chọn |
| `user32.dll` | `GetClientRect` | `CustomWindowScanner.cs:22` | Lọc cửa sổ có kích thước client >= 320×200 |
| `user32.dll` | `GetWindowLongPtrW` / `GetWindowLongW` | `CustomWindowScanner.cs:23-24` | Kiểm tra `WS_EX_TOOLWINDOW` (`0x80`) để bỏ qua tool window |
| `kernel32.dll` | `OpenProcess` (`PROCESS_QUERY_LIMITED_INFORMATION = 0x1000`) | `CustomWindowScanner.cs:25, 32` | Mở handle chỉ đọc để kiểm tra token elevation của process đích |
| `advapi32.dll` | `OpenProcessToken` (`TOKEN_QUERY = 0x0008`) | `CustomWindowScanner.cs:26, 36, 48` | Mở token chỉ đọc để kiểm tra quyền Admin |
| `advapi32.dll` | `GetTokenInformation` (`TokenElevation = 20`) | `CustomWindowScanner.cs:27, 37, 49` | Phát hiện game chạy quyền Admin để cảnh báo người dùng |
| `kernel32.dll` | `CloseHandle` | `CustomWindowScanner.cs:28, 38, 40, 50` | Đóng handle process/token trong `finally` |
| `user32.dll` | `EnumDisplayDevicesW` | `GpuDiagnostics.cs:23-24` | Nhận diện GPU chính (NVIDIA / AMD / Intel) |
| `dwmapi.dll` | `DwmSetWindowAttribute` | `UI/WindowPlacementHelper.cs:14, 52` | Bật dark title bar & bo góc cửa sổ PT ViewScale |
| `shcore.dll` | `GetDpiForMonitor` | `UI/WindowPlacementHelper.cs:15, 28, 33` | Tính DPI scale khi khôi phục vị trí cửa sổ |
| `user32.dll` | `MonitorFromPoint` | `UI/WindowPlacementHelper.cs:16, 28, 33` | Xác định monitor chứa tọa độ cửa sổ đã lưu |

### 1.2. `src/PTViewScale.POC/Program.cs` (lớp `Native` dùng chung cho `PTViewScale` và `PTViewScale.POC`)

| DLL | Nhóm hàm Win32 | Vị trí (`file:line`) | Mục đích sử dụng |
|---|---|---|---|
| `user32.dll` | `EnumDisplayDevices`, `EnumDisplaySettings`, `ChangeDisplaySettingsExW` | `Program.cs:271-272, 294` | Quét màn hình/chế độ hiển thị và đổi độ phân giải tạm thời (`dwflags = 0`, không ghi registry) |
| `user32.dll` | `GetDisplayConfigBufferSizes`, `QueryDisplayConfig`, `DisplayConfigGetDeviceInfo` (Source/Target) | `Program.cs:310-313` | Đọc topology CCD để xác minh màn hình không đổi trước khi apply/restore |
| `user32.dll` | `EnumWindows`, `IsWindow`, `IsWindowVisible`, `IsIconic`, `GetWindowThreadProcessId`, `GetClassNameW` | `Program.cs:273-276, 286, 306` | Xác định và xác minh danh tính cửa sổ game (`HWND`, `PID`, `ClassName`) |
| `user32.dll` | `GetClientRect`, `GetWindowRect`, `ClientToScreen`, `GetWindowPlacement`, `SetWindowPlacement`, `GetWindowLongPtrW`, `SetWindowLongPtrW`, `SetWindowPos`, `AdjustWindowRectExForDpi` | `Program.cs:287-293, 302-303` | Đọc/đặt kích thước và style borderless cho cửa sổ game, khôi phục nguyên trạng |
| `user32.dll` | `GetDpiForWindow`, `GetDpiForSystem`, `GetWindowDpiAwarenessContext`, `GetThreadDpiAwarenessContext`, `GetAwarenessFromDpiAwarenessContext`, `SetProcessDpiAwarenessContext`, `AreDpiAwarenessContextsEqual`, `MonitorFromWindow`, `GetMonitorInfo`, `GetSystemMetrics` | `Program.cs:295-301, 304-305, 309` | Đảm bảo `PerMonitorV2`, kiểm tra remote session (`SM_REMOTESESSION`), đọc bounds monitor |
| `user32.dll` | `SendMessageTimeoutW`, `PostMessageW`, `RegisterHotKey`, `UnregisterHotKey` | `Program.cs:307-308, 326-327` | Kiểm tra cửa sổ không bị treo (`WM_NULL`), đăng ký phím tắt toàn cục |
| `user32.dll` | `RegisterClassExW`, `CreateWindowExW`, `ShowWindow`, `UpdateWindow`, `DestroyWindow`, `DefWindowProcW`, `PostQuitMessage`, `GetMessageW`, `TranslateMessage`, `DispatchMessageW`, `SetTimer`, `KillTimer` | `Program.cs:314-325` | Chỉ dùng cho cửa sổ fixture/hotkey nội bộ trong `PTViewScale.POC` (`SelfResizeVerifier`, `GameProbeVerifier`) |
| `user32.dll` + `gdi32.dll` | `GetDC`, `ReleaseDC`, `PrintWindow`, `CreateCompatibleDC`, `DeleteDC`, `CreateCompatibleBitmap`, `SelectObject`, `DeleteObject`, `GetDIBits` | `Program.cs:277-285` | Chỉ dùng trong `PngCapture.cs` của `PTViewScale.POC` để chụp ảnh kiểm thử |
| `dwmapi.dll` | `DwmGetWindowAttribute` (`DWMWA_EXTENDED_FRAME_BOUNDS`) | `Program.cs:328` | Đọc khung DWM thực tế của cửa sổ |
| `kernel32.dll` | `GetModuleHandleW`, `ProcessIdToSessionId`, `WTSGetActiveConsoleSessionId`, `OpenProcess` (`SYNCHRONIZE` / `QUERY_LIMITED_INFORMATION`), `WaitForSingleObject`, `CloseHandle` | `Program.cs:329-334` | Kiểm tra console session, theo dõi tiến trình coordinator trong watchdog POC |

### 1.3. Xác minh vắng mặt các API xâm nhập / nguy hiểm
Kết quả grep toàn bộ `src/` xác nhận **không tồn tại**:
- `ReadProcessMemory`, `WriteProcessMemory`, `VirtualAlloc`, `VirtualAllocEx`, `CreateRemoteThread`, `NtCreateThreadEx`, `LoadLibrary` injection.
- `SetWindowsHookEx` (global keyboard/mouse/CBT hook) — phím tắt dùng `RegisterHotKey` chuẩn của Windows.
- Bất kỳ thao tác đọc/ghi/vá file cài đặt của game (`Play Together`, `VALORANT`, hay custom game).

---

## 2. File I/O & Cấu hình cục bộ (Section 25)

Tất cả dữ liệu cấu hình và log của ứng dụng chính đều nằm trong `%LocalAppData%\PTViewScale\`:

| Tệp / Thư mục | Vị trí code | Mục đích & Kiểm soát |
|---|---|---|
| `settings.json` (hoặc `settings.Fixture.json`) | `ViewportSession.cs:207-208, 255-294` | Lưu kích thước, preset cá nhân, hotkey, ngôn ngữ, tùy chọn tray/startup bằng `System.Text.Json` |
| `window-placement.json` | `UI/WindowPlacementHelper.cs:13, 21, 47` | Lưu tọa độ/kích thước cửa sổ chính; clamp vào `WorkingArea` khi khôi phục |
| `logs\ptviewscale.log` (+ `.1.log`) | `AppLogger.cs:19-26, 68-76` | Ghi log sự kiện, tự xoay vòng khi đạt `256 KiB` (`MaxLogBytes`), lọc `\r`/`\n` chống log injection |
| `recovery.log` | `ViewportSession.cs:634-639` | Ghi lỗi nếu watchdog không thể tự khôi phục cửa sổ khi UI chết đột ngột |
| `PTViewScale-Diagnostic-*.txt` | `GpuDiagnostics.cs:75-110` | Xuất báo cáo chẩn đoán cục bộ (fallback sang Desktop nếu `%LocalAppData%` lỗi ghi); **ẩn danh `Environment.UserName` thành `<USER>`** (`line 95`) và chỉ xuất khi người dùng bấm nút |

---

## 3. Truy cập Registry (Section 25)

- **Ghi Registry duy nhất:** `MainWindow.xaml.cs:780-799` (`SyncStartupRegistry`) chỉ ghi/xóa giá trị `"PTViewScale"` dưới `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` với giá trị `"\"<Environment.ProcessPath>\" --tray"` khi người dùng bật/tắt tùy chọn *Start with Windows*. Bị vô hiệu hóa trong chế độ fixture (`VIEWPORT_FIXTURE`, `PTVIEWSCALE_FIXTURE`, hoặc `PTVIEWSCALE_NO_STARTUP_REG=1`).
- **Không ghi Registry màn hình:** `DisplayModeSession.cs:347, 413` gọi `ChangeDisplaySettingsExW(..., dwflags: 0, ...)` (chỉ đổi tạm thời trong phiên, không truyền `CDS_UPDATEREGISTRY`). `SelfResizeVerifier.ReadRegistryMode` (`SelfResizeVerifier.cs:1097-1103`) chỉ đọc `EnumDisplaySettings(..., -2, ...)` để xác minh registry mode không bị thay đổi.

---

## 4. Tạo tiến trình & IPC (Section 25)

| Nguồn gọi | Tiến trình đích | Cơ chế & Đánh giá an toàn |
|---|---|---|
| `ViewportSession.StartChild` (`ViewportSession.cs:392-410`) | `Environment.ProcessPath` với `--viewport-watchdog` | `UseShellExecute = false`, `CreateNoWindow = true`, truyền tham số qua `ArgumentList` (không nối chuỗi shell), giao tiếp JSON qua `StandardInput`/`StandardOutput`, khóa đơn phiên bằng `Mutex` (`Local\PTViewScale.Viewport`). Watchdog tự rollback trong `finally` nếu pipe đóng do UI crash (`lines 558-563`). |
| `DisplayModeSession.StartChild` (`DisplayModeSession.cs:294-300`) | `Environment.ProcessPath` với `--display-watchdog` | `UseShellExecute = false`, `CreateNoWindow = true`, `ArgumentList`, khóa `Mutex` (`Local\PTViewScale.DisplayWatchdog`). Tự hoàn tác sau `15` giây nếu không nhận lệnh `confirm` (`lines 355-370`) và trong `finally` (`lines 398-402`). |
| `MainWindow.xaml.cs:100-105` (`AboutLinkClick`) | URL từ `Button.Tag` | `UseShellExecute = true` mở trình duyệt mặc định; các URL trong `MainWindow.xaml:2058-2061` đều là HTTPS tĩnh (`pt-viewscale.vercel.app`, `github.com/biuham/PT-ViewScale`). |
| `MainWindow.V11.cs:882-887` (`UtilityStatusClick`) | `pendingReleaseUrl` | `UseShellExecute = true`; URL đã được `UpdateService.cs:34-35` kiểm tra bắt buộc `Uri.UriSchemeHttps` và `Host == "github.com"`. |
| `MainWindow.V11.cs:871`, `AppLogger.cs:51`, `GpuDiagnostics.cs:66-67` | `explorer.exe` / GPU Control Panel | Mở thư mục log, chọn file diagnostic vừa tạo, hoặc mở NVIDIA/AMD/Intel Control Panel từ đường dẫn `ProgramFiles` / `shell:AppsFolder\...` cố định. |

---

## 5. Kết nối mạng & Logic cập nhật (Section 25)

- **Endpoint duy nhất trong toàn bộ codebase:** `UpdateService.cs:10` — `https://api.github.com/repos/biuham/PT-ViewScale/releases/latest` (HTTPS, timeout `5` giây, `User-Agent: PTViewScale/<version>`).
- **Kích hoạt thủ công:** Chỉ chạy khi người dùng bấm *Check for updates* trong UI hoặc menu tray (`MainWindow.V11.cs:835-857`), không chạy ngầm tự động khi khởi động.
- **Không tự tải / tự thực thi binary:** `UpdateService` chỉ đọc `tag_name` và `html_url`, xác thực `html_url` phải là `https://github.com/...` (nếu không hợp lệ thì fallback về `https://github.com/biuham/PT-ViewScale/releases`), rồi hiển thị link để người dùng tự mở trình duyệt.
- **Không có telemetry ẩn:** Không có endpoint analytics, crash upload, hay gửi file chẩn đoán ra ngoài.

---

## 6. Authenticode, SmartScreen & Giới hạn tuyên bố (Section 26)

- **Trạng thái hiện tại:** `<Desktop>\PTViewScale.exe` có `Get-AuthenticodeSignature` = `NotSigned` (không có chữ ký Authenticode nhúng).
- **Tác động người dùng:** Người dùng Windows tải file từ Internet có thể gặp cảnh báo **Windows Defender SmartScreen** (*"Windows protected your PC"*). Đây là hành vi bình thường đối với binary mã nguồn mở chưa ký số và **không** phải lỗi cần sửa trong đợt tối ưu dung lượng.
- **Các hành động bị cấm (Section 26):** Không tạo chữ ký giả/self-signed không tin cậy, không tự ý mua chứng chỉ, không tắt SmartScreen/Windows Defender, không hướng dẫn người dùng bỏ qua mọi cảnh báo một cách vô điều kiện.
- **Quy trình chuẩn nếu triển khai Code Signing trong tương lai:**
  1. Ký Authenticode lên artifact cuối cùng (`PTViewScale.exe`).
  2. Xác minh chữ ký (`Get-AuthenticodeSignature` / `signtool verify /pa`).
  3. Tính lại `SHA-256` **sau khi ký** (vì chữ ký nhúng làm thay đổi hash file).
  4. Đóng gói đúng artifact đã ký vào `.zip` và cập nhật `SHA256SUMS.txt`.
  5. Kiểm tra lại toàn bộ gói `.zip` và release manifest.
