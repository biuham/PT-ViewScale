# BINARY_AUDIT — PT ViewScale Release Optimization (Track 2)

> **Phạm vi & Phương pháp:** Tài liệu này được lập bằng **STATIC REVIEW** (chỉ đọc mã nguồn, cấu hình MSBuild và metadata của binary baseline hiện có; các số liệu benchmark Build A/B nằm trong `BUILD_COMPARISON.md` và `BENCHMARK_REPORT.md`).

---

## 1. Trạng thái Repository & Môi trường Build (Section 04)

| Hạng mục | Giá trị xác minh | Trạng thái |
|---|---|---|
| Git branch | `main` | `PASS` |
| Git `HEAD` commit | `e2ba79541826797b882b657766435a4cef62e2d6` | `PASS` |
| Working tree (trước khi tạo 4 báo cáo Track 2) | Sạch (`git status --short` rỗng) | `PASS` |
| .NET SDK | `10.0.404` (commit `2ab2854867`, MSBuild `18.9.15+2ab2854867`) | `PASS` |
| Host / Runtime RID | Windows `10.0.26300`, `win-x64`, Host `10.0.15` (`8e0f8ed231`) | `PASS` |
| Runtime packs (`~/.nuget/packages`) | `Microsoft.NETCore.App.Runtime.win-x64` `10.0.15` (189 files, `76.69 MiB`)<br>`Microsoft.WindowsDesktop.App.Runtime.win-x64` `10.0.15` (286 files, `94.41 MiB`) | `PASS` |
| GitHub Actions workflows (`.github/workflows/*`) | Không tồn tại thư mục `.github/` trong repo | `STATIC REVIEW` |
| Project chính | `src/PTViewScale/PTViewScale.csproj` (`WinExe`, `net10.0-windows`, `x64`) | `STATIC REVIEW` |
| Project phụ tham chiếu | `src/PTViewScale.POC/PTViewScale.POC.csproj` (`Exe`, `net10.0-windows`, `x64`, `InternalsVisibleTo` `PTViewScale`) | `STATIC REVIEW` |
| Script đóng gói release | `tools/build-release.ps1` | `STATIC REVIEW` |
| Script kiểm thử hiện có (`tests/`) | `app-valorant-smoke.ps1`, `app-viewport-smoke.ps1`, `poc-readonly-smoke.ps1`, `scripts.ps1`, `viewport-admin-close-check.ps1`, `viewport-geometry-check.ps1` | `STATIC REVIEW` |

---

## 2. Kiểm tra Desktop EXE Baseline (Section 02)

Kiểm tra chỉ đọc đối với `<Desktop>\PTViewScale.exe` (bản baseline trước đợt tối ưu):

| Thuộc tính | Giá trị đo thực tế (Desktop EXE) | Baseline Section 02 | Đối chiếu |
|---|---|---|---|
| File size (bytes) | `173,576,853` | `173,576,853` | Khớp chính xác |
| File size (MiB) | `165.54 MiB` | `165.54 MiB` | Khớp chính xác |
| SHA-256 | `1d21dde974dcfd6e4ac6754ddd4f3a057fb9f7f696a02a2bd50d599b58d7b787` | `1d21dde974dcfd6e4ac6754ddd4f3a057fb9f7f696a02a2bd50d599b58d7b787` | Khớp chính xác |
| `FileVersion` | `1.1.0.0` | `1.1.0.0` | Khớp |
| `ProductVersion` / `InformationalVersion` | `1.1.0+6ba1f0f5413b420a48661e5c816c9a73fc3c0bf4` | `1.1.0` + commit `6ba1f0f5413b420a48661e5c816c9a73fc3c0bf4` | Khớp |
| `ProductName` / `CompanyName` | `PT ViewScale` / `biuham` | — | Khớp `PTViewScale.csproj` |
| `OriginalFilename` | `PTViewScale.dll` | — | Chuẩn .NET single-file apphost |
| `Get-AuthenticodeSignature` | `NotSigned` | Không có chữ ký nhúng | Khớp |
| `LastWriteTimeUtc` | `2026-11-28T05:03:13.7430535Z` | — | — |

### Sai lệch giữa Desktop EXE và `HEAD` hiện tại
- Desktop EXE mang commit metadata `6ba1f0f5413b420a48661e5c816c9a73fc3c0bf4`, trong khi `HEAD` hiện tại là `e2ba79541826797b882b657766435a4cef62e2d6` (**4 commit sau `6ba1f0f`**, tổng cộng **13 file thay đổi** trong `git diff 6ba1f0f..HEAD --stat`).
- Đáng chú ý, commit `00568c6` sửa trực tiếp mã nguồn ứng dụng (`src/PTViewScale/MainWindow.xaml.cs`, `src/PTViewScale/UI/ObsidianConfirmDialog.xaml`, `src/PTViewScale/UI/ObsidianConfirmDialog.xaml.cs`), còn `c7d899b`, `b574b2d`, `e2ba795` sửa `web/`.
- **Kết luận baseline (Section 07):** Không được dùng `165.54 MiB` của Desktop EXE làm baseline duy nhất để so sánh với Build B; Track 1 bắt buộc phải build lại **Build A (Baseline)** và **Build B (Compressed)** từ cùng commit `HEAD` (`e2ba795`) và cùng SDK `10.0.404` / runtime pack `10.0.15`.
- Ghi nhận thêm từ `src/PTViewScale/bin/Release/net10.0-windows/win-x64/` (artifact build trước đó trên máy): `PTViewScale.dll` = `373,248` bytes, `PTViewScale.POC.dll` = `186,880` bytes (khớp số liệu Section 02).

---

## 3. Phân tích cấu hình Project & Quy trình Publish hiện tại (Section 06)

### 3.1. `src/PTViewScale/PTViewScale.csproj` & `src/PTViewScale.POC/PTViewScale.POC.csproj`
- `PTViewScale.csproj` (`lines 1-30`):
  - `OutputType=WinExe`, `TargetFramework=net10.0-windows`, `UseWPF=true`, `UseWindowsForms=true`, `PlatformTarget=x64`, `ImplicitUsings=enable`, `Nullable=enable`.
  - `ApplicationManifest=app.manifest` (`PerMonitorV2` DPI awareness), `ApplicationIcon=app.ico`, `EmbeddedResource Include="app.ico"`.
  - `Using Remove="System.Windows.Forms"` và `Using Remove="System.Drawing"` (tránh xung đột global implicit usings với WPF, nhưng vẫn dùng alias `Forms = System.Windows.Forms` và `Drawing = System.Drawing` trong code).
  - `Version=1.1.0`, `AssemblyVersion=1.1.0.0`, `FileVersion=1.1.0.0`, `Product=PT ViewScale`, `Authors=biuham`.
  - `ProjectReference` tới `../PTViewScale.POC/PTViewScale.POC.csproj`.
- `PTViewScale.POC.csproj` (`lines 1-12`):
  - `OutputType=Exe`, `TargetFramework=net10.0-windows`, `PlatformTarget=x64`, `InternalsVisibleTo Include="PTViewScale"`.

### 3.2. Static Review `tools/build-release.ps1`
- Tham số publish hiện tại (`tools/build-release.ps1:59-77`):
  - `dotnet publish src\PTViewScale\PTViewScale.csproj -c Release -r win-x64 --self-contained true -p:Version=$Version -p:AssemblyVersion=$Version.0 -p:FileVersion=$Version.0 -p:DebugType=none -p:DebugSymbols=false`
  - Khi `$SingleFile = $true`: thêm `-p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`.
  - Khi `$SingleFile = $false`: thêm `-p:PublishSingleFile=false`.
- **Cơ chế fallback (`lines 87-102`):** Nếu single-file publish hoặc `Test-WatchdogExe` thất bại, script tự động fallback sang portable self-contained folder (`PublishSingleFile=false`) và chạy lại `Test-WatchdogExe`. Cơ chế này phải được giữ nguyên theo Section 06.
- **Quan sát kỹ thuật trong `tools/build-release.ps1` (chỉ ghi nhận, không sửa trong Track 2):**
  1. `Publish-Target` được gọi **2 lần** (`line 89` cho `.scratch/release/PTViewScale-v1.1.0-win-x64` và `line 112` cho `.scratch/PTViewScale-win-x64`), làm tăng gấp đôi thời gian publish.
  2. `Test-WatchdogExe` (`lines 33-41`) gọi `$proc.StandardOutput.ReadLine()` đồng bộ trước `$proc.WaitForExit(5000)` và không đọc `StandardError` bất đồng bộ; nếu watchdog ghi nhiều dữ liệu ra stderr hoặc treo trước khi ghi stdout, `ReadLine()` có thể block vô thời hạn trước khi chạm `WaitForExit(5000)`.
  3. Script đóng gói `README.md` và `LICENSE` vào thư mục release (`lines 104-109`), nén bằng `Compress-Archive` (`line 118`), và xuất `SHA256SUMS.txt` UTF-8 không BOM (`lines 120-126`).

---

## 4. Thuộc tính MSBuild đã Resolve cho Release `win-x64` (Sections 06, 11)

Truy vấn trực tiếp bằng `dotnet msbuild src\PTViewScale\PTViewScale.csproj -p:Configuration=Release -p:RuntimeIdentifier=win-x64 -p:SelfContained=true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -getProperty:...` (không build/publish):

| Thuộc tính MSBuild | Giá trị resolved | Ghi chú kỹ thuật |
|---|---|---|
| `TargetFramework` | `net10.0-windows` | Khớp `PTViewScale.csproj` |
| `RuntimeIdentifier` | `win-x64` | Windows 64-bit |
| `SelfContained` | `true` | Đóng gói toàn bộ .NET + Windows Desktop runtime |
| `UseWPF` | `true` | Bắt buộc cho UI Obsidian WPF |
| `UseWindowsForms` | `true` | Bắt buộc cho `NotifyIcon`, `ContextMenuStrip`, `Screen` |
| `PublishSingleFile` | `true` | Đóng gói single-file apphost |
| `IncludeNativeLibrariesForSelfExtract` | `true` | Nhúng native DLL vào bundle để tự giải nén khi chạy |
| `EnableCompressionInSingleFile` | *(rỗng / unset)* | Mặc định `false` trong SDK → giải thích vì sao Desktop EXE có `Compressed entries = 0` (`165.54 MiB`) |
| `PublishReadyToRun` | *(rỗng / unset)* | Mặc định `false` (không pre-compile R2R) |
| `PublishReadyToRunComposite` | `false` | Tắt |
| `ReadyToRunUseCrossgen2` | *(rỗng / unset)* | Không kích hoạt vì R2R tắt |
| `PublishTrimmed` | *(rỗng / unset)* | Tắt (bắt buộc giữ tắt theo Section 09) |
| `PublishAot` | *(rỗng / unset)* | Tắt (bắt buộc giữ tắt theo Section 09) |
| `SatelliteResourceLanguages` | *(rỗng / unset)* | Mặc định đóng gói toàn bộ 13 culture satellite assemblies (`17.02 MiB`) |
| `InvariantGlobalization` | *(rỗng / unset)* | Mặc định `false` (bắt buộc giữ `false` theo Section 11) |
| `DebugType` / `DebugSymbols` | `none` / `false` | Không xuất PDB vào release |
| `TieredCompilation` / `TieredPGO` | `true` / `true` | Bật mặc định ở .NET 10 |
| `Version` / `FileVersion` / `AssemblyVersion` | `1.1.0` / `1.1.0.0` / `1.1.0.0` | Khớp `PTViewScale.csproj` |
| `InformationalVersion` | `1.1.0+e2ba79541826797b882b657766435a4cef62e2d6` | Gắn commit `HEAD` hiện tại |

### Ghi chú Section 11 (ReadyToRun & Localization)
- Không thay đổi `PublishReadyToRun` hoặc `SatelliteResourceLanguages` đồng thời với `EnableCompressionInSingleFile` trong thí nghiệm Build A/B của Track 1.
- Nếu muốn thử nghiệm `PublishReadyToRun` hoặc giới hạn `SatelliteResourceLanguages` sau này, phải tách thành thí nghiệm độc lập sau khi hoàn tất Build A/B và kiểm thử trên Windows với nhiều system locale khác nhau.
- Giữ nguyên `InvariantGlobalization=false` để bảo toàn xử lý Unicode, tiếng Việt, tiếng Anh và chuỗi tiếng Nhật trang trí (`視野を広げる。`).
