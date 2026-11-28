# DEPENDENCY_AUDIT — PT ViewScale Release Optimization (Track 2)

> **Phạm vi & Phương pháp:** `STATIC REVIEW` trên `src/PTViewScale/`, `src/PTViewScale.POC/`, `obj/project.assets.json`, `bin/Release/net10.0-windows/PTViewScale.deps.json`, `PTViewScale.runtimeconfig.json`, và runtime packs `10.0.15` trong cache NuGet cục bộ.

---

## 1. Tổng quan Dependency Graph (Section 10)

### 1.1. NuGet Direct & Transitive Dependencies
Kiểm tra `src/PTViewScale/obj/project.assets.json` và `src/PTViewScale.POC/obj/project.assets.json`:
- **Third-party NuGet packages:** **0** (không có bất kỳ package bên thứ ba nào).
- **SDK auto-referenced build tool:** `Microsoft.NET.ILLink.Tasks/10.0.15` (`suppressParent: All`, chỉ phục vụ toolchain build/SDK, không đóng gói vào runtime output).
- `PTViewScale.deps.json` xác nhận runtime target `.NETCoreApp,Version=v10.0` chỉ chứa 2 assembly ứng dụng: `PTViewScale/1.1.0` (`PTViewScale.dll`) và `PTViewScale.POC/1.0.0` (`PTViewScale.POC.dll`).

### 1.2. Framework References (`PTViewScale.runtimeconfig.json` & `project.assets.json`)
- `Microsoft.NETCore.App` (`10.0.0` / runtime pack `10.0.15`, `privateAssets: all`)
- `Microsoft.WindowsDesktop.App` (`10.0.0` / runtime pack `10.0.15`, `privateAssets: none`) — được kích hoạt bởi `<UseWPF>true</UseWPF>` và `<UseWindowsForms>true</UseWindowsForms>` trong `src/PTViewScale/PTViewScale.csproj:5-6`.

### 1.3. Project References
- `src/PTViewScale/PTViewScale.csproj:28` tham chiếu `../PTViewScale.POC/PTViewScale.POC.csproj`.
- `src/PTViewScale.POC/PTViewScale.POC.csproj:10` khai báo `<InternalsVisibleTo Include="PTViewScale" />`.

### 1.4. Embedded Resources & XAML Assets
- `src/PTViewScale/app.ico` (`16,405` bytes): vừa là `<ApplicationIcon>` (`PTViewScale.csproj:11`), vừa là `<EmbeddedResource Include="app.ico" />` (`PTViewScale.csproj:20`), được nạp qua `Assembly.GetExecutingAssembly().GetManifestResourceStream("PTViewScale.app.ico")` tại `MainWindow.xaml.cs:120`.
- `src/PTViewScale/app.manifest` (`PerMonitorV2` DPI awareness).
- XAML compiled BAML resources: `MainWindow.xaml`, `Themes/ObsidianTokens.xaml`, `Themes/ObsidianControls.xaml`, `UI/SettingsPanel.xaml`, `UI/ObsidianConfirmDialog.xaml`. Không có font nhúng hay ảnh raster lớn ngoài `app.ico`.

---

## 2. Phân tích dung lượng Runtime Pack & Native / Satellite Assemblies (Sections 03, 10)

Vì `SelfContained=true` (`win-x64`), toàn bộ 2 runtime pack `10.0.15` được đưa vào bundle (`457` entries trong Desktop EXE baseline, `165.54 MiB` không nén):

| Runtime Pack (`10.0.15`) | Tổng file | Tổng dung lượng | Managed DLLs | Native files | Satellite `.resources.dll` |
|---|---:|---:|---:|---:|---:|
| `Microsoft.WindowsDesktop.App.Runtime.win-x64` | 286 | `94.41 MiB` | 60 (`69.56 MiB`) | 5 (`7.84 MiB`) | 221 (`17.02 MiB`) |
| `Microsoft.NETCore.App.Runtime.win-x64` | 189 | `76.69 MiB` | 174 (`60.30 MiB`) | 15 (`16.40 MiB`) | 0 |

### 2.1. Các thành phần chiếm dung lượng lớn nhất (đối chiếu Section 03)
- **Managed (.NETCore + WindowsDesktop):**
  - `System.Private.CoreLib.dll` (`15.29 MiB`)
  - `PresentationFramework.dll` (`15.09 MiB`)
  - `System.Windows.Forms.dll` (`13.08 MiB`)
  - `PresentationCore.dll` (`7.94 MiB`)
  - `System.Private.Xml.dll` (`7.43 MiB`)
  - `System.Windows.Forms.Design.dll` (`5.81 MiB`)
  - `coreclr.dll` (`4.40 MiB`, native)
  - `System.Windows.Forms.Primitives.dll` (`3.45 MiB`)
  - `System.Linq.Expressions.dll` (`3.47 MiB`)
  - `WindowsBase.dll` (`2.08 MiB`)
- **Native dependencies (`WindowsDesktop` — 5 files, `7.84 MiB`):**
  - `D3DCompiler_47_cor3.dll` (`4.52 MiB`), `wpfgfx_cor3.dll` (`1.87 MiB`), `PresentationNative_cor3.dll` (`1.18 MiB`), `PenImc_cor3.dll` (`0.15 MiB`), `vcruntime140_cor3.dll` (`0.12 MiB`).
- **Native dependencies (`NETCore` — 15 files, `16.40 MiB`):**
  - `coreclr.dll` (`4.40 MiB`), `Microsoft.DiaSymReader.Native.amd64.dll` (`2.28 MiB`), `clrjit.dll` (`2.00 MiB`), `mscordaccore.dll` (`1.29 MiB`), `mscordaccore_amd64_amd64_10.0.1526.53008.dll` (`1.29 MiB`), `mscordbi.dll` (`1.18 MiB`), `clrgcexp.dll` (`0.68 MiB`), `clrgc.dll` (`0.64 MiB`), `hostfxr.dll` (`0.36 MiB`), `hostpolicy.dll` (`0.36 MiB`), `clretwrc.dll` (`0.30 MiB`), `mscorrc.dll` (`0.13 MiB`), `createdump.exe` (`0.07 MiB`), v.v.
- **Satellite assemblies (`221` files, `17.02 MiB`):**
  - Phân bổ đều qua 13 culture của Windows Desktop Runtime: `cs`, `de`, `es`, `fr`, `it`, `ja`, `ko`, `pl`, `pt-BR`, `ru`, `tr`, `zh-Hans`, `zh-Hant` (~`1.31 MiB` mỗi culture).

---

## 3. Truy vết `UseWindowsForms` & Lý do tồn tại của `System.Windows.Forms*.dll` (Section 10)

### 3.1. Các điểm sử dụng trực tiếp trong `src/PTViewScale/`
Mặc dù `PTViewScale.csproj:21-22` gỡ implicit global usings cho `System.Windows.Forms` và `System.Drawing`, mã nguồn vẫn sử dụng trực tiếp qua alias `Forms` / `Drawing` hoặc tên đầy đủ:

| File & Dòng | API Windows Forms / System.Drawing | Chức năng nghiệp vụ |
|---|---|---|
| `src/PTViewScale/MainWindow.xaml.cs:19-20, 63-66` | `Forms.NotifyIcon`, `Forms.ContextMenuStrip`, `Forms.ToolStripMenuItem`, `Drawing.Icon` | Khai báo icon và menu khay hệ thống |
| `src/PTViewScale/MainWindow.xaml.cs:118-123` | `Drawing.Icon`, `Drawing.Icon.ExtractAssociatedIcon` | Nạp `PTViewScale.app.ico` cho tray icon |
| `src/PTViewScale/MainWindow.xaml.cs:206-238` | `Forms.ToolStripMenuItem`, `Forms.ToolStripSeparator`, `Forms.Control.DefaultFont`, `Drawing.Font`, `Drawing.FontStyle.Bold`, `Forms.NotifyIcon`, `Forms.MouseButtons.Left` | Khởi tạo System Tray, context menu, click mở lại cửa sổ |
| `src/PTViewScale/MainWindow.xaml.cs:2446-2449` | `trayIcon.Dispose()`, `trayMenu.Dispose()`, `appIcon?.Dispose()` | Giải phóng tài nguyên tray khi thoát |
| `src/PTViewScale/MainWindow.V11.cs:9, 372-392` | `Forms.ToolStripMenuItem`, `Forms.ToolStripSeparator` | Menu con "Preset nhanh" trong System Tray |
| `src/PTViewScale/MainWindow.V11.cs:852` | `trayIcon.ShowBalloonTip(..., Forms.ToolTipIcon.Info)` | Thông báo cập nhật khi app đang thu nhỏ ở tray |
| `src/PTViewScale/ViewportSession.cs:236` | `System.Windows.Forms.Screen.PrimaryScreen?.Bounds` | Fallback lấy kích thước màn hình chính nếu `GetMonitorInfo` thất bại |
| `src/PTViewScale/DisplayModeSession.cs:167` | `System.Windows.Forms.Screen.AllScreens.Length` | Đếm số màn hình fallback khi `ScanAllDisplays()` gặp lỗi |
| `src/PTViewScale/UI/WindowPlacementHelper.cs:6, 22, 24, 28, 33` | `Forms.Screen.PrimaryScreen`, `Forms.Screen.AllScreens`, `System.Drawing.Point` | Khôi phục vị trí cửa sổ theo màn hình và DPI |

### 3.2. Vì sao `System.Windows.Forms.dll` & `System.Windows.Forms.Design.dll` có mặt và KHÔNG được xóa
- Khi `<UseWindowsForms>true</UseWindowsForms>` được bật trong `PTViewScale.csproj:6`, SDK đưa toàn bộ profile `WindowsForms` của `Microsoft.WindowsDesktop.App.Runtime.win-x64` vào publish output (xác nhận trong `RuntimeList.xml` của runtime pack `10.0.15`: `System.Windows.Forms.dll`, `System.Windows.Forms.Design.dll`, `System.Windows.Forms.Design.Editors.dll`, `System.Windows.Forms.Primitives.dll` đều gắn `Profile="WindowsForms"`).
- `System.Windows.Forms.Design.dll` (`5.81 MiB`) là một phần của Windows Forms framework closure trong runtime pack (chứa các type designer/UITypeEditor/component model gắn với WinForms controls và `System.Windows.Forms.dll`).
- **Quy tắc bắt buộc (Sections 03, 09, 10):**
  - **Không** xóa `System.Windows.Forms.dll`, `System.Windows.Forms.Design.dll`, hay bất kỳ DLL/native/satellite file nào khỏi bundle bằng tay.
  - **Không** gỡ `<UseWindowsForms>true</UseWindowsForms>` hoặc viết lại System Tray / Screen detection chỉ để giảm dung lượng trong đợt tối ưu này.

---

## 4. Đánh giá `PTViewScale.POC.dll` (Section 10)

- **Kích thước:** `186,880` bytes (`~0.18 MiB`, chiếm ~`0.11%` tổng dung lượng EXE `165.54 MiB`).
- **Chức năng thực tế:**
  1. **Lớp Win32 `Native` dùng chung (`src/PTViewScale.POC/Program.cs:55-509`):** Cung cấp toàn bộ P/Invoke và helper cho `MainWindow.xaml.cs` (`EnablePerMonitorV2`, `RegisterHotKey`, `UnregisterHotKey`, `WmHotkey`, `IsIconic`), `ViewportSession.cs` (`MonitorFromWindow`, `GetMonitorInfo`, `IsWindow`, `IsWindowVisible`, `GetWindowThreadProcessId`, `EnumWindows`, `GetWindowClassName`, `GetWindowRect`, `TryGetProcessStartTimeUtc`, `SendMessageTimeoutW`), và `DisplayModeSession.cs` (`EnumDisplaySettings`, `ChangeDisplaySettingsExW`, `QueryDisplayConfig`, `DisplayConfigGetDeviceInfo`, `ProcessIdToSessionId`, `WTSGetActiveConsoleSessionId`, `GetThreadDpiAwarenessContext`).
  2. **Engine thao tác & khôi phục cửa sổ (`GameProbeVerifier.cs`, `SelfResizeVerifier.cs`):** `ViewportSession.cs` gọi trực tiếp `SelfResizeVerifier.CaptureAndValidatePreflight`, `CaptureWindowSnapshot`, `FlushWindowMessages`, `CompareSnapshots`, `ReadCurrentMode` và `GameProbeVerifier.ApplyCenteredBorderless`, `RestoreWindowWithFallback`.
  3. **CLI kiểm thử & chẩn đoán độc lập (`Program.cs:11-45`):** Hỗ trợ `info`, `list-monitors`, `list-windows`, `list-modes`, `inspect-window`, `verify-self-resize`, `verify-self-borderless`, `validate-modes`, `verify-display-switch`, `probe-window` và các `--internal-*` fixture/watchdog/crash-coordinator.
- **Ghi chú bảo trì tương lai:**
  - Hiện tại `PTViewScale.POC` vừa đóng vai trò thư viện lõi (`Native` + `SelfResizeVerifier` + `GameProbeVerifier`) vừa là CLI verifier (`OutputType=Exe`).
  - Theo Section 05 & 10, **không đổi tên hoặc hợp nhất `PTViewScale.POC.dll` trong đợt này**. Về dài hạn (ngoài phạm vi release hiện tại), có thể tách phần Win32 `Native` + window/display snapshot core sang một class library riêng (ví dụ `PTViewScale.Core`) để `PTViewScale` và `PTViewScale.POC` cùng tham chiếu, giúp ranh giới production vs. test harness rõ ràng hơn.

---

## 5. Các kỹ thuật tối ưu bị loại bỏ (Sections 09, 11)

| Kỹ thuật | Trạng thái | Lý do kỹ thuật loại bỏ |
|---|---|---|
| `<PublishTrimmed>true</PublishTrimmed>` | **Cấm / Loại bỏ** | WPF và Windows Forms không tương thích với IL trimming (reflection, XAML BAML loading, COM interop, `TypeDescriptor`, `System.Text.Json` reflection serialization). Ép trimming gây crash runtime hoặc mất tính năng. |
| `<PublishAot>true</PublishAot>` | **Cấm / Loại bỏ** | Native AOT không hỗ trợ WPF/WinForms trên .NET 10 và phá vỡ kiến trúc hiện tại. |
| UPX / Executable packers / Obfuscators | **Cấm / Loại bỏ** | Làm tăng mạnh nguy cơ antivirus false positive, cản trở kiểm tra binary/hash và có thể làm chậm hoặc lỗi cơ chế self-extract single-file của .NET. |
| `<InvariantGlobalization>true</InvariantGlobalization>` | **Cấm / Loại bỏ** | Ứng dụng hỗ trợ UI tiếng Việt, tiếng Anh và chuỗi tiếng Nhật (`視野を広げる。`), cần chuẩn hóa/so sánh chuỗi Unicode và định dạng ngày giờ/số theo culture Windows. |
| Xóa DLL / native / satellite thủ công | **Cấm / Loại bỏ** | Phá vỡ tính toàn vẹn của runtime pack `Microsoft.WindowsDesktop.App.Runtime.win-x64` và gây lỗi thiếu assembly trên máy người dùng có system locale khác nhau. |
