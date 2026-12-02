<div align="right">
  <a href="README.md">English</a> · <strong>Tiếng Việt</strong>
</div>

<div align="center">
  <img src="docs/assets/readme-banner.svg" alt="PT ViewScale — Your screen. Your rules." width="100%" />

  <p><strong>PT ViewScale</strong> · <strong>Your screen. Your rules.</strong> · 視野を広げる。</p>

  <p>
    <a href="https://github.com/biuham/PT-ViewScale/releases/tag/v1.5.0">
      <img src="https://img.shields.io/badge/Phiên%20bản-v1.5.0-7BB7A8?style=flat-square&amp;labelColor=14171D" alt="Phiên bản v1.5.0" />
    </a>
    <a href="https://pt-viewscale.vercel.app/">
      <img src="https://img.shields.io/badge/Website-pt--viewscale.vercel.app-202630?style=flat-square&amp;labelColor=14171D" alt="Trang web chính thức" />
    </a>
    <img src="https://img.shields.io/badge/Nền%20tảng-Windows%20x64-202630?style=flat-square&amp;labelColor=14171D" alt="Windows x64" />
    <img src="https://img.shields.io/badge/.NET-10%20Portable-202630?style=flat-square&amp;labelColor=14171D" alt=".NET 10 Portable" />
    <img src="https://img.shields.io/badge/Giao%20diện-VI%20%7C%20EN-202630?style=flat-square&amp;labelColor=14171D" alt="Giao diện song ngữ VI | EN" />
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/Giấy%20phép-MIT-202630?style=flat-square&amp;labelColor=14171D" alt="Giấy phép MIT" />
    </a>
  </p>

  <p>
    <a href="https://pt-viewscale.vercel.app/"><strong>Website chính thức</strong></a>
    · <a href="https://github.com/biuham/PT-ViewScale/releases/latest"><strong>Tải v1.5.0</strong></a>
    · <a href="#tính-năng-cốt-lõi">Tính năng</a>
    · <a href="#ma-trận-tương-thích">Tương thích</a>
    · <a href="#hướng-dẫn-nhanh">Hướng dẫn nhanh</a>
    · <a href="#an-toàn-riêng-tư--khôi-phục">An toàn</a>
    · <a href="CHANGELOG.md">Lịch sử phiên bản</a>
  </p>
</div>

---

## Tổng quan sản phẩm

**PT ViewScale** (`v1.5.0 — The Precision Update`, *Obsidian Edition*) là tiện ích mã nguồn mở, miễn phí, chạy portable trên Windows x64 để mở rộng khung hình không viền, ghim cửa sổ game thật, chuyển đổi chế độ hiển thị tạm thời, giới hạn con trỏ thủ công và chẩn đoán cửa sổ Win32 chỉ đọc.

Được xây dựng hoàn toàn trên Win32 API chuẩn và .NET 10, PT ViewScale ưu tiên sự ổn định và khôi phục an toàn: mọi thao tác khung hình, độ phân giải, giữ khung hình và khóa con trỏ đều có cơ chế lưu trạng thái gốc, phím khôi phục khẩn cấp và tiến trình giám sát độc lập khi ứng dụng gặp sự cố.

> PT ViewScale là dự án mã nguồn mở độc lập của bên thứ ba, không liên kết và không được xác nhận bởi HAEGIN, Play Together, Riot Games hay Valorant.

---

## Ảnh chụp giao diện thực tế

Ảnh chụp thực tế từ **PT ViewScale v1.5.0 (Obsidian Edition)** trên Windows x64 *(tiêu đề cửa sổ cá nhân đã được che)*:

| Play Together — Mở rộng góc nhìn, Giữ khung hình, Tập trung & Thu nhỏ | Valorant — Chọn màn hình & True Stretched |
| :---: | :---: |
| ![Giao diện Play Together v1.5.0](web/assets/app-playtogether-vi.webp) | ![Giao diện Valorant v1.5.0](web/assets/app-valorant-vi.webp) |
| **Game khác — Chọn cửa sổ & Chế độ tập trung** | **Phân tích cửa sổ — Chẩn đoán Win32 chỉ đọc** |
| ![Giao diện Game khác v1.5.0](docs/assets/app-custom-vi.webp) | ![Phân tích cửa sổ v1.5.0](web/assets/app-inspector-vi.webp) |

---

## Tính năng cốt lõi

- **Mở rộng góc nhìn (Wide View):** Áp dụng khung hình siêu rộng không viền căn giữa (`64:9`, `16:3`, `32:9` hoặc kích thước `Rộng × Cao` tùy chỉnh) mà không đổi độ phân giải desktop gốc, đi kèm bản xem trước trực quan và kỹ thuật theo thời gian thực.
- **Chế độ thu nhỏ (Mini Mode):** Thu nhỏ và ghim trực tiếp cửa sổ game Play Together thật (`Nhỏ 480×270`, `Vừa 640×360`, `Lớn 960×540` hoặc tùy chỉnh), luôn nổi trên cùng và nhận thao tác chuột/bàn phím trực tiếp khi được chọn.
- **Căn vị trí thông minh (Smart Snap):** Đưa cửa sổ Mini Mode đang bật vào 5 vị trí dựng sẵn (`Trên trái`, `Trên phải`, `Giữa`, `Dưới trái`, `Dưới phải`), ghi nhớ **Vị trí gần nhất** và hỗ trợ **Hút cạnh (Magnetic Snap)**.
- **Giữ khung hình (Frame Hold):** Tính năng tùy chọn, mặc định TẮT cho Play Together (Steam) ở chế độ cửa sổ có thanh tiêu đề; bật/tắt bằng một phím (mặc định `` ` ``), tự nhả khi chuyển cửa sổ hoặc thu nhỏ và có tiến trình giám sát độc lập.
- **Chế độ tập trung (Focus Mode):** Giới hạn con trỏ Win32 (`ClipCursor`) tùy chọn, mặc định TẮT với 3 chế độ (`Tự do`, `Giới hạn trong game`, `Giới hạn màn hình`), kích hoạt thủ công, không tự khóa lại, phát hiện xung đột khóa từ ngoài và có tiến trình giám sát phục hồi con trỏ độc lập.
- **Chọn màn hình (Monitor Picker):** Tự động nhận diện hoặc chọn thủ công màn hình chơi Valorant, hiển thị số thứ tự màn hình và liệt kê các chế độ đã kiểm thử `CDS_TEST` cho màn hình đó.
- **Chế độ hiển thị True Stretched:** Chuyển đổi tạm thời độ phân giải `4:3` / `5:4` / `16:10` ở tần số quét cao nhất (không ghi registry), tự hoàn tác sau 15 giây nếu không xác nhận, kèm hướng dẫn bật kéo giãn toàn màn hình cho NVIDIA / AMD / Intel.
- **Game khác (Custom Game):** Quét danh sách cửa sổ đang chạy kèm biểu tượng ứng dụng và cảnh báo quyền Admin/UIPI; hỗ trợ áp dụng khung không viền hoặc đổi độ phân giải + Hz tạm thời, cùng Chế độ tập trung cho cửa sổ tương thích.
- **Phân tích cửa sổ (Game Window Inspector):** Cửa sổ chẩn đoán Win32 chỉ đọc hiển thị định danh cửa sổ (`HWND`, `PID`, tiến trình, lớp cửa sổ), chế độ cửa sổ, hình học cửa sổ, màn hình & DPI, trạng thái con trỏ và mức độ tương thích của từng tính năng.
- **Cấu hình cá nhân (Personal Presets):** Lưu tối đa 5 cấu hình riêng cho mỗi tab và chuyển nhanh trực tiếp từ ứng dụng hoặc khay hệ thống.
- **Tùy chỉnh phím tắt:** Đổi toàn bộ 5 phím tắt toàn cục trong **Cài đặt → Phím tắt** kèm kiểm tra trùng lặp tự động.
- **Khôi phục khẩn cấp:** Một phím tắt toàn cục (`Ctrl+Alt+R`) đưa ngay khung hình, độ phân giải, Giữ khung hình, Mini Mode và Chế độ tập trung về trạng thái ban đầu.
- **Tiến trình giám sát phục hồi độc lập:** Các tiến trình giám sát riêng (`--viewport-watchdog`, `--display-watchdog`, `--frame-hold-watchdog`, `--cursor-watchdog`) tự động khôi phục cửa sổ, màn hình hoặc con trỏ nếu giao diện chính thoát đột ngột.
- **Chẩn đoán cục bộ:** Xuất báo cáo chẩn đoán TXT/JSON hoàn toàn cục bộ (có ẩn tên người dùng và tiêu đề cửa sổ) để kiểm tra lỗi hoặc đính kèm báo lỗi.
- **Giao diện song ngữ VI / EN:** Chuyển đổi trực tiếp giữa tiếng Việt và tiếng Anh trên toàn bộ không gian làm việc, cài đặt, hộp thoại và menu khay hệ thống.

---

## Có gì mới trong v1.5.0

**v1.5.0 — The Precision Update** (*Obsidian Edition*):

- **Chế độ tập trung (Focus Mode):** Giới hạn con trỏ Win32 thủ công (`Tự do`, `Giới hạn trong game`, `Giới hạn màn hình`) với phím mặc định `Ctrl+Alt+F`, mặc định TẮT, không tự khóa lại, tôn trọng khóa con trỏ từ ngoài và đi kèm `--cursor-watchdog`.
- **Phân tích cửa sổ (Game Window Inspector):** Cửa sổ chẩn đoán Win32 chỉ đọc với sơ đồ hình học đúng tỉ lệ, chế độ Chụp nhanh và Theo dõi trực tiếp (mặc định TẮT), nút Chọn cửa sổ và xuất báo cáo TXT/JSON cục bộ (ẩn tiêu đề cửa sổ mặc định bật).
- **Hoàn thiện không gian Obsidian:** Bố cục khởi động thích ứng `1440 × 900 DIP`, hàng thẻ `Giữ khung hình | Chế độ tập trung | Chế độ thu nhỏ` thẳng hàng, điều khiển Chế độ tập trung trong tab Game khác và mục phím tắt riêng trong Cài đặt.

Xem đầy đủ lịch sử thay đổi tại [CHANGELOG.md](CHANGELOG.md).

<details>
<summary>Các phiên bản trước (v1.4.1 → v1.0.0)</summary>

- **v1.4.1 — Smart Snap Enhancement:** Bổ sung 5 vị trí căn nhanh, ghi nhớ vị trí gần nhất, Hút cạnh (Magnetic Snap) và đổi vị trí trực tiếp theo DPI cho Mini Mode.
- **v1.4.0 — The Workspace Update:** Ra mắt Mini Mode (`Ctrl+Alt+M`), Chọn màn hình cho Valorant, biểu tượng ứng dụng trong Game khác và giao diện Cài đặt thích ứng.
- **v1.3.0 — Obsidian Edition:** Thêm Giữ khung hình (`` ` ``) tùy chọn cho Play Together (Steam) chế độ cửa sổ và kích thước khởi động thích ứng theo DPI.
- **v1.2.0 — Obsidian Edition:** Ra mắt giao diện Obsidian Edition, Xem trước khung hình trực tiếp, Cấu hình cá nhân và song ngữ VI/EN.
- **v1.1.0 & v1.0.0:** Các bản phát hành công khai đầu tiên với mở rộng khung hình không viền cho Play Together, True Stretched cho Valorant có hoàn tác 15 giây, hỗ trợ Game khác và tiến trình giám sát độc lập.

</details>

---

## Ma trận tương thích

Đã đối chiếu trực tiếp với `FeatureEligibilityService.cs` trong **v1.5.0**:

| Tính năng | Play Together | Valorant | Game khác | Ghi chú |
|---|:---:|:---:|:---:|---|
| **Mở rộng góc nhìn (Wide View)** | Hỗ trợ | — | Hỗ trợ | Chỉ áp dụng cho cửa sổ chế độ cửa sổ/không viền; giữ nguyên độ phân giải màn hình |
| **Chế độ thu nhỏ (Mini Mode)** | Hỗ trợ | — | — | Dành cho Play Together (Steam) chế độ cửa sổ; khôi phục Wide View trước khi bật |
| **Căn vị trí thông minh (Smart Snap)** | Hỗ trợ | — | — | Yêu cầu Mini Mode đang bật; chưa kiểm chứng đầy đủ trên nhiều màn hình vật lý |
| **Giữ khung hình (Frame Hold)** | Hỗ trợ | — | — | Play Together (Steam) chế độ cửa sổ có thanh tiêu đề; mặc định TẮT |
| **Chế độ tập trung (Focus Mode)** | Hỗ trợ | — | Hỗ trợ | Mặc định TẮT; kích hoạt thủ công; chưa hỗ trợ Valorant trong v1.5.0 |
| **Chọn màn hình (Monitor Picker)** | — | Hỗ trợ | — | Tự nhận diện hoặc chọn thủ công + hiển thị số thứ tự màn hình |
| **True Stretched / Đổi độ phân giải** | — | Hỗ trợ | Hỗ trợ | Đổi tạm thời đã kiểm thử `CDS_TEST`, tự hoàn tác sau 15 giây; cần bật kéo giãn trong driver GPU |
| **Cấu hình cá nhân (Personal Presets)** | Hỗ trợ | Hỗ trợ | Hỗ trợ | Lưu tối đa 5 cấu hình cho mỗi tab |
| **Khôi phục khẩn cấp & Giám sát** | Hỗ trợ | Hỗ trợ | Hỗ trợ | Phím toàn cục `Ctrl+Alt+R` + các tiến trình giám sát khôi phục độc lập |

> **Về Phân tích cửa sổ (Game Window Inspector):** Đây là **công cụ chẩn đoán chỉ đọc** mở từ thanh tiêu đề — **không phải** một không gian game độc lập và không chỉnh sửa bất kỳ cửa sổ nào. Công cụ có thể đọc thông số của mọi cửa sổ Win32 hợp lệ thuộc Play Together, Valorant hoặc Game khác.

---

## Tải xuống & Cài đặt

Các gói chính thức v1.5.0 trên [GitHub Releases](https://github.com/biuham/PT-ViewScale/releases/tag/v1.5.0):

| Gói tải xuống | Dung lượng | Yêu cầu |
|---|---:|---|
| [`PTViewScale-v1.5.0-win-x64.zip`](https://github.com/biuham/PT-ViewScale/releases/download/v1.5.0/PTViewScale-v1.5.0-win-x64.zip) | 66.5 MiB | **Khuyên dùng**, bản portable đầy đủ (không cần cài runtime) |
| [`PTViewScale-v1.5.0-win-x64-net10.zip`](https://github.com/biuham/PT-ViewScale/releases/download/v1.5.0/PTViewScale-v1.5.0-win-x64-net10.zip) | 0.54 MiB | Yêu cầu [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0) |

*(Trang phát hành v1.5.0 cũng cung cấp tệp [`PTViewScale.exe`](https://github.com/biuham/PT-ViewScale/releases/download/v1.5.0/PTViewScale.exe) độc lập và bảng mã kiểm tra [`SHA256SUMS.txt`](https://github.com/biuham/PT-ViewScale/releases/download/v1.5.0/SHA256SUMS.txt).)*

**Liên kết chính thức:**
- Website: https://pt-viewscale.vercel.app/
- Bản phát hành mới nhất: https://github.com/biuham/PT-ViewScale/releases/latest
- Bản phát hành v1.5.0: https://github.com/biuham/PT-ViewScale/releases/tag/v1.5.0

### Kiểm tra mã băm SHA-256

Trước khi chạy tệp thực thi, hãy kiểm tra tệp ZIP đã tải có khớp với mã băm chính thức trong `SHA256SUMS.txt` hay không:

```powershell
Get-FileHash .\PTViewScale-v1.5.0-win-x64.zip -Algorithm SHA256
```

Mã SHA-256 chính thức của `PTViewScale-v1.5.0-win-x64.zip`:

```text
30cd6b4e5fa9d9e149c7addb9b493c636541fcb56008318fed55578a19b9cc5f
```

Bạn cũng có thể kiểm tra trực tiếp trên trình duyệt bằng công cụ **Xác minh SHA-256** tại [pt-viewscale.vercel.app](https://pt-viewscale.vercel.app/#verify). Công cụ tính toán hoàn toàn phía máy khách qua Web Crypto API — tệp của bạn không bao giờ bị tải lên máy chủ.

> **Tính toàn vẹn và Độ an toàn:** Mã SHA-256 khớp chỉ xác minh tệp bạn tải giống hệt bản phát hành chính thức trên GitHub và không bị chỉnh sửa trong quá trình tải xuống; nó **không** tự thân chứng minh phần mềm an toàn tuyệt đối.
>
> **Cảnh báo Windows SmartScreen:** Vì bản phát hành mã nguồn mở này chưa ký chứng chỉ số thương mại, Windows SmartScreen có thể hiển thị cảnh báo ở lần mở đầu tiên. Luôn kiểm tra đúng nguồn tải `github.com/biuham/PT-ViewScale/releases` và đối chiếu mã SHA-256 trước khi quyết định chạy ứng dụng.

---

## Hướng dẫn nhanh

1. Tải và giải nén **`PTViewScale-v1.5.0-win-x64.zip`** vào một thư mục bất kỳ, sau đó mở **`PTViewScale.exe`**.
2. Chọn quy trình sử dụng phù hợp:
   - **Play Together (Mở rộng góc nhìn):** Mở game ở chế độ **Cửa sổ (Windowed)** → chọn tỉ lệ (`64:9`, `16:3`, `32:9`) hoặc kích thước tùy chỉnh → bấm **Bật góc nhìn rộng** hoặc nhấn `Ctrl+Alt+Z`.
   - **Play Together (Mini Mode & Smart Snap):** Khôi phục góc nhìn rộng nếu đang bật → chọn kích thước Mini Mode → bấm **Bật Mini Mode** (hoặc `Ctrl+Alt+M`) → mở **Vị trí** để căn góc.
   - **Play Together (Giữ khung hình):** Giữ game ở chế độ cửa sổ có thanh tiêu đề → bật công tắc **Giữ khung hình** → nhấn `` ` `` để giữ hoặc tiếp tục.
   - **Chế độ tập trung (Play Together / Game khác):** Bật **Chế độ tập trung**, chọn `Giới hạn trong game` hoặc `Giới hạn màn hình`, chọn cửa sổ game rồi nhấn `Ctrl+Alt+F`.
   - **Valorant (True Stretched):** Chọn màn hình, chọn độ phân giải `4:3` / `5:4` và tần số quét cao nhất, bấm **Áp dụng** rồi xác nhận trong 15 giây. Thiết lập kéo giãn toàn màn hình trong driver GPU theo hướng dẫn tích hợp.
   - **Phân tích cửa sổ:** Bấm **Phân tích cửa sổ** trên thanh tiêu đề để xem thông số hình học, DPI, trạng thái con trỏ và điều kiện hỗ trợ mà không làm thay đổi cửa sổ nào.
3. Nhấn **`Ctrl+Alt+R`** bất kỳ lúc nào để **Khôi phục khẩn cấp**.

---

## Phím tắt bàn phím

Bảng phím tắt mặc định đã xác minh trong `ViewportSession.cs`:

| Tính năng | Phím tắt mặc định |
|---|---|
| **Mở rộng góc nhìn (Wide View)** | `Ctrl + Alt + Z` |
| **Chế độ thu nhỏ (Mini Mode)** | `Ctrl + Alt + M` |
| **Giữ khung hình (Frame Hold)** | `` ` `` *(Phím dưới Esc)* |
| **Chế độ tập trung (Focus Mode)** | `Ctrl + Alt + F` |
| **Khôi phục khẩn cấp (Emergency Restore)** | `Ctrl + Alt + R` |

Cả 5 phím tắt đều có thể tùy chỉnh trong **Cài đặt → Phím tắt** với cơ chế kiểm tra trùng phím. Mỗi phím tắt chỉ hoạt động khi cửa sổ mục tiêu đáp ứng đủ điều kiện của tính năng đó (ví dụ: Giữ khung hình yêu cầu Play Together ở chế độ cửa sổ có thanh tiêu đề; Chế độ tập trung yêu cầu cửa sổ được hỗ trợ đang ở tiền cảnh).

---

## An toàn, Riêng tư & Khôi phục

- **Chỉ dùng Win32 API chuẩn:** Sử dụng `EnumDisplaySettingsW`, `ChangeDisplaySettingsExW` (`flags = 0`, không dùng `CDS_UPDATEREGISTRY`), `SetWindowPos`, `SetWindowLongPtr`, `RegisterHotKey`, `ClipCursor`, `GetClipCursor`, `GetWindowInfo` và `DwmGetWindowAttribute`.
- **Không can thiệp dữ liệu game:** Không tiêm DLL, không đọc/ghi bộ nhớ game, không chỉnh sửa tệp game và không vượt qua hệ thống chống gian lận.
- **Tiến trình giám sát khôi phục độc lập:** Các tiến trình con riêng biệt theo dõi ứng dụng chính và tự động trả lại trạng thái cửa sổ, màn hình, giữ khung hình hoặc con trỏ nếu giao diện chính thoát đột ngột.
- **Tự hoàn tác màn hình sau 15 giây:** Thay đổi độ phân giải tạm thời sẽ tự động quay về cấu hình gốc nếu bạn không xác nhận trong 15 giây.
- **Mặc định an toàn:** **Chế độ tập trung** và **Giữ khung hình** luôn **TẮT mặc định**. Chế độ tập trung chỉ bật theo thao tác chủ động, không tự khóa lại sau khi nhả và tự nhường nếu game đang áp dụng khóa `ClipCursor` riêng.
- **Chẩn đoán chỉ đọc & lưu cục bộ:** Phân tích cửa sổ hoàn toàn chỉ đọc. Nhật ký (`%LOCALAPPDATA%\PTViewScale\logs\ptviewscale.log`) và báo cáo chẩn đoán xuất ra (TXT/JSON, mặc định bật ẩn tiêu đề cửa sổ) chỉ lưu trên máy và không bao giờ gửi ra ngoài.
- **Phân biệt telemetry ứng dụng và phân tích website:** **Ứng dụng desktop PT ViewScale** không thu thập telemetry và không gửi dữ liệu ngầm (chỉ kiểm tra bản cập nhật GitHub Releases khi người dùng chủ động bấm). **Website chính thức** (`pt-viewscale.vercel.app`) sử dụng **Vercel Web Analytics** để thống kê lượt truy cập tổng hợp, không theo dõi cá nhân.
- **Lưu ý trách nhiệm:** PT ViewScale không tuyên bố an toàn 100% với mọi hệ thống chống gian lận và không cam kết tương thích mọi trò chơi. Người dùng chịu trách nhiệm tuân thủ Điều khoản dịch vụ của từng nhà phát hành game.

---

## Giới hạn đã biết

- **Windows 10:** Kiểm thử chính được thực hiện trên Windows 11 x64 (`2560 × 1600`, `150% DPI`). Phiên bản Windows 10 x64 dự kiến tương thích nhờ dùng Win32/.NET 10 chuẩn nhưng chưa được kiểm chứng đầy đủ trên máy Windows 10 thật.
- **Phần cứng nhiều màn hình vật lý:** Chọn màn hình, Smart Snap và Chế độ tập trung chưa được kiểm chứng đầy đủ trên hệ thống nhiều màn hình vật lý trong chu kỳ phát hành này.
- **Chế độ tập trung trên Valorant:** Không hỗ trợ Valorant trong phiên bản v1.5.0.
- **Toàn màn hình độc quyền (Exclusive Fullscreen) và Chế độ cửa sổ:** Mở rộng góc nhìn, Mini Mode, Giữ khung hình và Chế độ tập trung chỉ hoạt động với chế độ cửa sổ hoặc không viền tương thích; không áp dụng cho Exclusive Fullscreen.
- **Phạm vi Giữ khung hình:** Chỉ giữ khung hiển thị cục bộ của cửa sổ game, **không** tạm dừng máy chủ game hay kết nối mạng.
- **Hình học khung hình và góc nhìn (FOV):** Thay đổi tỉ lệ cửa sổ hoặc độ phân giải không đảm bảo một mức FOV cụ thể; cách chiếu camera phụ thuộc hoàn toàn vào engine của từng trò chơi.

---

## Website chính thức & Demo tương tác

Truy cập **[pt-viewscale.vercel.app](https://pt-viewscale.vercel.app/)** (*Obsidian Titanium × Obsidian Horizon*):

![Website chính thức PT ViewScale — Obsidian Horizon](docs/assets/website-obsidian-horizon-vi.webp)

- **Hero Obsidian Horizon** tích hợp **Xem trước khung hình trực tiếp (Live Viewport)**.
- **So sánh Trước / Sau** trực quan hóa sự khác biệt tỉ lệ khung hình.
- **Demo không gian làm việc** cho Play Together, Valorant và Game khác.
- **Trưng bày giao diện** bằng ảnh chụp v1.5.0 thật (VI/EN) có phóng lớn Lightbox.
- **Xem trước Phân tích cửa sổ** mô phỏng bảng chẩn đoán chỉ đọc.
- **Thanh điều hướng dính thông minh** và **Khung tải xuống gọn gàng**.
- **Công cụ xác minh SHA-256 phía máy khách** và chuyển đổi **VI / EN** tức thì.

> **Lưu ý quan trọng:** Mọi bản demo trên website chỉ là **mô phỏng giao diện và hình học khung hình trên trình duyệt**, không làm thay đổi màn hình hay cửa sổ thật trên máy bạn. Đợt nâng cấp giao diện website Obsidian Horizon là bản cập nhật trang giới thiệu, **không phải** phiên bản ứng dụng desktop mới ngoài `v1.5.0`.

<details>
<summary>Kết quả Lighthouse Website Production (Đo ngày 02/12/2026)</summary>

Kết quả trung vị đo trực tiếp trên `https://pt-viewscale.vercel.app/` qua 3 lượt Desktop và 3 lượt Mobile tại thời điểm triển khai ngày **02/12/2026** *(số liệu tại thời điểm nghiệm thu, không phải số liệu thời gian thực)*:

| Hạng mục | Desktop | Mobile |
|---|---:|---:|
| Performance | 99 | 97 |
| Accessibility | 100 | 100 |
| Best Practices | 100 | 100 |
| SEO | 100 | 100 |

</details>

---

## Tự biên dịch từ mã nguồn

Yêu cầu **Windows 11 x64** *(đã xác minh; Windows 10 x64 dự kiến tương thích, chưa kiểm thử đầy đủ)* và **.NET 10 SDK (x64)**.

```powershell
# Biên dịch bản Release
dotnet build src/PTViewScale/PTViewScale.csproj -c Release

# Đóng gói bản portable single-file (.zip + SHA256SUMS.txt)
powershell -ExecutionPolicy Bypass -File tools/build-release.ps1
```

<details>
<summary>Các kịch bản kiểm thử tự động</summary>

```powershell
powershell -ExecutionPolicy Bypass -File tests/poc-readonly-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/app-viewport-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/app-valorant-smoke.ps1
powershell -ExecutionPolicy Bypass -File tests/viewport-geometry-check.ps1
powershell -ExecutionPolicy Bypass -File tests/viewport-admin-close-check.ps1
```

</details>

---

## Đóng góp & Báo lỗi

- **Báo lỗi & góp ý tính năng:** Tạo [GitHub Issue](https://github.com/biuham/PT-ViewScale/issues) kèm phiên bản Windows, độ phân giải/DPI màn hình và các bước tái hiện.
- **Đính kèm chẩn đoán:** Dùng nút **Xuất chẩn đoán** (trong Cài đặt hoặc khay hệ thống) hoặc **Phân tích cửa sổ → Xuất báo cáo** (giữ bật **Ẩn tiêu đề cửa sổ**) để gửi báo cáo đã ẩn thông tin cá nhân.
- **Pull Request:** Fork kho lưu trữ, tạo nhánh riêng gọn gàng, kiểm chứng thay đổi và gửi PR vào nhánh `main`.

---

## Giấy phép

Phát hành theo [Giấy phép MIT](LICENSE).
