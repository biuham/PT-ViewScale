# Nghiên cứu khả thi kỹ thuật & Anti-Cheat/ToS: EA Sports FC Online (Garena VN)

Tài liệu này đánh giá khả năng mở rộng **PT ViewScale** cho **EA Sports FC Online** (trước đây là *FIFA Online 4*, phát hành tại Việt Nam bởi Garena) chỉ bằng các Win32 API hiển thị và cửa sổ hợp pháp (`EnumDisplaySettingsW`, `ChangeDisplaySettingsExW`, `SetWindowPos`, `SetWindowLongPtr`).

> **Phạm vi & nguyên tắc an toàn:** Tuyệt đối không sử dụng DLL injection, đọc/ghi bộ nhớ tiến trình, chỉnh sửa file game, vượt mặt anti-cheat hay tự động hóa gameplay. Mọi nhận định chưa kiểm chứng trực tiếp trên client FC Online Garena VN đang chạy được gắn nhãn **`UNTESTED`**.

---

## 1. Kiến trúc tiến trình, cửa sổ & UIPI / quyền Admin

### Dữ kiện đã xác minh từ nguồn công khai
- **Chuỗi tiến trình khởi chạy:** Khi khởi chạy từ Garena PC (`Garena.exe`), launcher `fclauncher.exe` gọi tiến trình game chính **`fczf.exe`** (trước bản cập nhật đổi tên tháng 09/2023 là `fifa4zf.exe` / `fifazf.exe`) [1][2][3].
- **Engine đồ họa:** FC Online sử dụng **EA Sports Ignite Engine** (nền tảng FIFA 16, DirectX 11), không dùng Frostbite như các bản EA Sports FC chính thống [4][5].
- **Mức quyền của PT ViewScale:** Theo `src/PTViewScale/app.manifest`, PT ViewScale chạy ở mức quyền người dùng chuẩn (`asInvoker`, Medium Integrity Level), không yêu cầu `requireAdministrator`.

### Điểm chưa kiểm chứng (`UNTESTED`) & rủi ro UIPI
- **Window Class & Style mặc định của `fczf.exe`:** **`UNTESTED`** — chưa đo trực tiếp bằng `EnumWindows` / `GetClassName` / `GetWindowLongPtr` trên máy có cài FC Online Garena VN.
- **UIPI (User Interface Privilege Isolation):** **`UNTESTED`** — nếu `Garena.exe`, `fclauncher.exe` hoặc `fczf.exe` chạy ở mức Elevated (Admin / High Integrity Level) — hoặc người dùng tự bật *"Run as administrator"* để xử lý lỗi lag/Xigncode — thì Windows UIPI sẽ chặn các lời gọi `SetWindowPos`, `SetWindowLongPtr` và `SendMessageTimeoutW` từ `PTViewScale` (Medium IL).
- **Tự bảo vệ tiến trình:** Cộng đồng ghi nhận trường hợp `fczf.exe` trả về *Access Denied* khi người dùng cố can thiệp/đóng tiến trình từ user-mode [6], nhiều khả năng do cơ chế bảo vệ handle của anti-cheat.

---

## 2. Anti-Cheat & Rủi ro Điều khoản dịch vụ (ToS)

### Hệ thống Anti-Cheat theo khu vực
- **Garena Việt Nam (và Thái Lan):** Sử dụng **Wellbia XIGNCODE3** (`C:\Garena\Games\32837\Xigncode`, gồm driver kernel `xhunter1.sys` và các module `x3.xem`, `xcoronahost.xem`) — được xác nhận trực tiếp trên trang hỗ trợ chính thức của FC Online Garena VN (cập nhật 05/06/2026) [7][8][9].
- **Nexon Hàn Quốc:** Sử dụng **Nexon Game Security / BlackCipher** [8].

### Đánh giá rủi ro theo nhóm Win32 API
1. **Nhóm Display Mode API (`EnumDisplaySettingsW`, `ChangeDisplaySettingsExW` — `DisplayModeSession.cs`):**
   - Chỉ truy vấn và thay đổi cấu hình màn hình ở tầng Windows Display Driver / CCD, không mở handle tới `fczf.exe` và không sửa style cửa sổ game.
   - Rủi ro kích hoạt XIGNCODE3 rất thấp (tương đương đổi độ phân giải/Hz trong Windows Settings hoặc NVIDIA Control Panel).
2. **Nhóm Window Manipulation API (`SetWindowPos`, `SetWindowLongPtr`, `SendMessageTimeoutW` — `ViewportSession.cs`):**
   - Tác động trực tiếp lên `HWND` của `fczf.exe` (gỡ viền `WS_CAPTION`/`WS_THICKFRAME`, đổi kích thước/vị trí).
   - Dù cộng đồng FIFA Online 4 / FC Online từng nhắc tới công cụ *Borderless Gaming* [10], phản ứng thực tế của XIGNCODE3 (`xhunter1.sys`) trên bản Garena VN hiện tại đối với việc thay đổi `GWL_STYLE` / `SetWindowPos` từ tiến trình ngoài là **`UNTESTED`** (có thể bị chặn âm thầm, báo lỗi Xigncode, hoặc hoạt động bình thường).

### Rủi ro Điều khoản dịch vụ (Garena VN ToS)
- Theo **Điều khoản dịch vụ Garena Việt Nam** (`garena.vn/terms/`, Mục 4.2) [11], người dùng không được phép:
  - *"sử dụng bất kỳ phiên bản Dịch Vụ đã sửa đổi, bị tấn công hoặc trái phép nào khác, bao gồm cả để gian lận, giành lợi thế không công bằng liên quan đến Người dùng khác"*;
  - *"trực tiếp hoặc gián tiếp cản trở, thao túng, làm gián đoạn, phá hủy hoặc hạn chế chức năng hay tính toàn vẹn của bất kỳ phần mềm... nào"*.
- **Phân biệt mức độ rủi ro ToS:**
  - Đổi độ phân giải/Hz hệ thống hoặc chuyển cửa sổ sang không viền đúng tỷ lệ màn hình (`16:9` Borderless) không tạo lợi thế gameplay ngoài chuẩn phần cứng.
  - Ép khung `21:9` trên màn hình `16:9` bằng công cụ ngoài để mở rộng tầm nhìn ngang sân bóng nằm ở **vùng xám ToS** (dù game có hỗ trợ `21:9` gốc cho màn hình `21:9`), vì có thể bị diễn giải là dùng phần mềm thứ ba để *"giành lợi thế không công bằng"* nếu bị phát hiện/khiếu nại.

---

## 3. Tỷ lệ khung hình & Hành vi Camera (Hor+ vs Pillarbox/Stretch)

### Dữ kiện đã xác minh
- **Hỗ trợ `21:9` gốc trong trận đấu (Hor+):** Từ bản cập nhật ra mắt chính thức FIFA Online 4 (05/2018) [12] và nhiều bài đánh giá/hướng dẫn cộng đồng [13][14][15], FC Online hỗ trợ tỷ lệ `21:9` trong trận đấu theo cơ chế **Hor+**: giữ nguyên kích thước cầu thủ theo chiều dọc và mở rộng tầm nhìn ngang hai bên sân (giúp quan sát cầu thủ chạy cánh/hậu vệ biên dâng cao từ khu vực giữa sân tới khung thành).
- **Cách cộng đồng giả lập `21:9` trên màn `16:9`:** Người chơi thường dùng một trong hai cách: (a) tạo Custom Resolution `21:9` (như `1920×810`, `2560×1080`, `3840×1620`) trong NVIDIA Control Panel [15][16], hoặc (b) chuyển game sang **Windowed Mode** rồi kéo dãn chiều ngang / thu hẹp chiều dọc cửa sổ [14][15].

### Điểm chưa kiểm chứng (`UNTESTED`)
- **Menu / Lobby vs Trận đấu online:** **`UNTESTED`** — chưa xác minh trên bản Garena VN hiện tại xem khi cửa sổ ở tỷ lệ `21:9`, giao diện sảnh chờ/menu có tự co giãn, bị pillarbox `16:9` ở giữa, hay bị kéo dãn/cắt nút bấm; và khi chuyển từ sảnh chờ vào trận đấu online (hoặc hết trận quay lại sảnh), `fczf.exe` có tự reset kích thước cửa sổ về preset `16:9` hay giữ nguyên khung `21:9`.

---

## 4. Độ phân giải, Tần số quét (Hz), Alt-Tab & Khả năng áp dụng `DisplayModeSession`

### Dữ kiện đã xác minh
- **Khóa 60Hz / V-Sync ở Fullscreen:** Theo bài phân tích kỹ thuật trên Inven (03/2024) [17] và phản ánh cộng đồng [18], FC Online mặc định khóa V-Sync 60fps và khi vào **Exclusive Fullscreen** thường ép màn hình về **60Hz** (kể cả trên màn 144Hz/165Hz), trừ khi người dùng tắt *Fullscreen Optimizations*, tắt V-Sync trong driver GPU và chỉnh lại Hz trong cài đặt game.
- **Thiếu Borderless Windowed gốc & lỗi Alt-Tab:** FC Online **không có tùy chọn Borderless Windowed (không viền) gốc** trong menu cài đặt [19]. Khi đang ở Fullscreen mà nhấn `Alt+Tab`, game thường tự chuyển về **Windowed Mode** (hoặc nhấp nháy màn hình nếu Hz trong game khác Hz Windows; người chơi phải nhấn `Alt+Enter` để vào lại Fullscreen) [18][20].
- **Giới hạn Hz ở Windowed Mode:** Một số người chơi phản ánh khi chạy Windowed Mode trên màn 144Hz, game bị kẹt ở 60Hz hoặc 72Hz (nửa tần số quét) do đồng bộ DWM/V-Sync [21].

### Khả năng áp dụng `DisplayModeSession` (`src/PTViewScale/DisplayModeSession.cs`)
- **Điểm phù hợp:** `DisplayModeSession` đã có sẵn cơ chế an toàn cao: quét mode hợp lệ qua `EnumDisplaySettings` + `CDS_TEST`, áp dụng qua `ChangeDisplaySettingsExW`, khóa 1 màn hình active (`CcdActivePathCount == 1`), và watchdog tự khôi phục sau 15 giây nếu không xác nhận (`ConfirmTimeoutSeconds = 15`). Có thể tái sử dụng trực tiếp để:
  1. Chuyển nhanh độ phân giải + Hz Windows khớp với cấu hình game (giảm nhấp nháy khi Alt-Tab hoặc ép đồng bộ 60Hz/120Hz/144Hz).
  2. Chuyển nhanh sang độ phân giải `21:9` **nếu** GPU driver / EDID màn hình đã khai báo sẵn mode đó.
- **Giới hạn hiện tại:**
  1. `ChangeDisplaySettingsExW` **không tự tạo được Custom Resolution** nếu EDID/driver chưa có sẵn mode `21:9` (ví dụ `2560×1080` trên màn `2560×1440`).
  2. `DisplayModeSession.ScanDisplay()` hiện chỉ gắn cờ `Recommended` cho các tỷ lệ `4:3`, `5:4`, `8:5` (`16:10`) phục vụ Valorant; nếu dùng cho FC Online cần bổ sung bộ lọc/gợi ý phù hợp (`16:9`, `21:9`, hoặc khớp Hz).

---

## 5. Xếp hạng 3 hướng tiếp cận & Kế hoạch kiểm thử Gate B

### Bảng xếp hạng khả thi

| Hạng | Hướng tiếp cận | Nhãn đánh giá | Cơ chế Win32 chính | Tóm tắt lý do |
|---|---|---|---|---|
| **1** | **Quick Resolution + Hz switch** | **`FEASIBLE_TO_TEST`** | `EnumDisplaySettingsW` + `ChangeDisplaySettingsExW` (`DisplayModeSession`) | Không chạm tiến trình/cửa sổ `fczf.exe`, rủi ro XIGNCODE3 & ToS gần như bằng 0; giải quyết trực tiếp bài toán lệch Hz / nhấp nháy Alt-Tab và chuyển nhanh mode `21:9` nếu driver có sẵn. |
| **2** | **Borderless Fullscreen / smooth Alt-Tab** | **`LIKELY_LIMITED`** | `SetWindowLongPtr` + `SetWindowPos` (`ViewportSession`) | Nhu cầu thực tế cao vì game thiếu Borderless gốc và hay văng về Windowed khi Alt-Tab. Tuy nhiên phụ thuộc UIPI (nếu game chạy Admin), phản ứng của XIGNCODE3 (`xhunter1.sys`), khả năng game tự reset style/kích thước khi vào trận, và nguy cơ Windowed Mode bị khóa 60/72Hz. |
| **3** | **Ultrawide Borderless (`21:9` trên màn `16:9`)** | **`LIKELY_LIMITED`** | `SetWindowLongPtr` + `SetWindowPos` (`ViewportSession`) | Gặp toàn bộ rào cản kỹ thuật của Hạng 2, cộng thêm rủi ro giao diện menu/lobby `16:9` bị lệch/pillarbox, game reset khung khi vào trận, và rủi ro vùng xám ToS Garena cao hơn do mở rộng tầm nhìn ngang trên màn `16:9`. |

> **Điều kiện hạ xuống `NOT_RECOMMENDED`:** Nếu kiểm thử Gate B cho thấy `fczf.exe` chạy Elevated bắt buộc, XIGNCODE3 chặn/cảnh báo `SetWindowPos`/`SetWindowLongPtr`, hoặc game tự reset kích thước cửa sổ ngay khi vào trận đấu, thì Hướng 2 và Hướng 3 sẽ chuyển thành **`NOT_RECOMMENDED`**.

### Kế hoạch kiểm thử Gate B tối thiểu, rủi ro thấp

Thực hiện tuần tự trên máy có cài FC Online Garena VN, **chỉ dùng tài khoản phụ và chế độ Sảnh chờ / Đấu tập (Practice Arena)**, tuyệt đối không vào đấu hạng PvP và không sửa file game:

1. **Bước B1 — Quan sát chỉ đọc (Rủi ro: 0):**
   - Mở FC Online bình thường qua Garena PC.
   - Dùng script PowerShell/Win32 chỉ đọc (`Get-Process`, `EnumWindows`, `GetClassName`, `GetWindowLongPtr`, kiểm tra Token Integrity Level) để ghi nhận: tên tiến trình chính xác (`fczf.exe`), Window Class, `GWL_STYLE`/`GWL_EXSTYLE` ở Windowed vs Fullscreen, và mức quyền (Medium vs High/Admin).
2. **Bước B2 — Kiểm thử `DisplayModeSession` (Rủi ro: rất thấp):**
   - Chạy `DisplayModeSession.ScanDisplay()` để kiểm tra danh sách độ phân giải/Hz mà driver báo cáo (xem có sẵn mode `21:9` hay chỉ `16:9`).
   - Thử chuyển độ phân giải/Hz trước khi mở game (hoặc ở sảnh chờ), kiểm tra độ mượt Alt-Tab, hiện tượng nhấp nháy và Hz thực tế trong Đấu tập.
3. **Bước B3 — Kiểm thử `SetWindowPos` / `SetWindowLongPtr` có điều kiện (Chỉ chạy nếu B1 xác nhận cùng Medium IL):**
   - Đặt game ở Windowed Mode, thử áp dụng 1 lần khung Borderless `16:9` (Hướng 2) rồi `21:9` (Hướng 3) ở sảnh chờ và chuyển vào Đấu tập.
   - Ghi nhận 4 tiêu chí Pass/Fail: (i) Win32 API có trả về thành công không, (ii) XIGNCODE3 có báo lỗi/đóng game không, (iii) `fczf.exe` có giữ nguyên kích thước & style khi chuyển cảnh sảnh ↔ trận đấu không, và (iv) menu/lobby có bị cắt UI hay trận đấu có mở rộng Hor+ đúng kỳ vọng không.
   - Nếu xuất hiện bất kỳ cảnh báo XIGNCODE3 hoặc game tự reset khung → dừng ngay thử nghiệm cửa sổ và chỉ giữ Hướng 1 (`Quick Resolution + Hz switch`).

---

## Nguồn tham khảo

1. Inven — *fc온라인 패치 직후 버벅거림 해결방법* (xác nhận đổi tên `fifa4zf.exe` → `fczf.exe`): https://www.inven.co.kr/board/fifaonline4/3146/7909119
2. Nexon FC Online Tip — *fclauncher.exe gọi fczf.exe*: https://m.fconline.nexon.com/community/tip/view?n4ArticleSN=2125750
3. File.net — *fifazf.exe (Garena - FIFA ONLINE)*: https://www.file.net/process/fifazf.exe.html
4. Wikipedia — *EA Sports FC Online* (Ignite Engine): https://en.wikipedia.org/wiki/EA_Sports_FC_Online
5. SoccerGaming — *What Is EA Sports FC Online?* (Ignite Engine, không dùng Frostbite): https://soccergaming.com/what-is-ea-sports-fc-online/
6. Quasarzone — *fczf.exe 강제종료 액세스 거부 (Access Denied)*: https://quasarzone.com/bbs/qf_sw/views/155316
7. Garena FC Online VN (chính thức, cập nhật 05/06/2026) — *Hướng dẫn sửa lỗi Xigncode FC Online* (`C:\Garena\Games\32837\Xigncode`): https://fconline.garena.vn/huong-dan-sua-loi-xigncode/
8. ZenHAX — *FIFA Online 4 anti-cheat (Xigncode ở bản ĐNA vs BlackCipher ở bản Hàn)*: https://zenhax.com/viewtopic.php@t=11671.html
9. Microsoft Q&A / CVE-2026-3609 — *Wellbia XIGNCODE3 `xhunter1.sys` kernel driver*: https://learn.microsoft.com/en-us/answers/questions/3767594/what-exactly-is-the-xhunter1-sys-driver và https://www.cve.org/CVERecord?id=CVE-2026-3609
10. Naver Blog — *울트라 와이드 지원 게임 목록 & Borderless Gaming (FIFA Online 4)*: https://blog.naver.com/thechaotic/222231444440
11. Garena Việt Nam (chính thức) — *Điều Khoản Dịch Vụ* (Mục 4.2): https://www.garena.vn/terms/
12. Sports Chosun (05/2018) — *피파 온라인 4 정식 서비스 시작* (bổ sung hỗ trợ độ phân giải `21:9`): https://www.sportschosun.com/entertainment/2018-05-25/201805260100227220017612
13. Tistory (Samnamlife) — *피파온라인4, 모니터 추천 (21:9 시야)*: https://samnamlife.tistory.com/entry/FIFAOnline4-monitor-recommendation
14. FMKorea — *21대9 울트라 와이드로 게임 하시는분 계실까요?*: https://m.fmkorea.com/9525823815
15. Tistory (Robocomman) — *16:9 일반모니터로 21:9 처럼 피파온라인4 경기장 넓게, 고주사율(120Hz) 설정*: https://robocomman.tistory.com/515
16. Reddit r/nvidia — *How to run 21:9 on a 16:9 monitor using Nvidia control panel*: https://www.reddit.com/r/nvidia/comments/6q3vf5/how_to_run_219_on_a_169_monitor_using_nvidia/
17. Inven Webzine (03/2024) — *[기획] 축구 게임 모니터, 어떻게 선택해야 할까? - FC 온라인편* (khóa 60Hz Fullscreen & 21:9): https://www.inven.co.kr/webzine/news/?news=294390&site=samsungodyssey
18. Inven / Naver Blog — *전체화면 60Hz 고정 및 Alt+Tab 시 창모드 전환*: https://www.inven.co.kr/board/fifaonline4/3145/34644 và https://blog.naver.com/just5210-/223732170403
19. Nexon FC Online Q&A (chính thức) — *피파온라인4 테두리 없는 창모드를 만들어주세요*: https://fconline.nexon.com/community/qa/view?n4articlesn=87803
20. Cộng đồng FC Online VN — *Làm sao để FC Online không chuyển sang chế độ cửa sổ khi mở tab khác?*: https://www.facebook.com/groups/easportsfconlinevn/posts/1780432143111959/
21. Arca.live — *피파 창모드 주사율 문제 (72Hz 고정)*: https://arca.live/b/fifaonline4/178794230
