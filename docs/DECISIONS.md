# Quyết định Phase 00

| Ngày | Trạng thái | Quyết định và lý do |
|---|---|---|
| 2026-11-26 | CONFIRMED | Gate A nghiệm thu nghiên cứu và review chéo trước khi viết POC. Runtime preflight và restore thuộc Phase 0, phải xác minh trước test trong game. Gate B yêu cầu ảnh tĩnh đối chứng và thêm cảnh hữu ích ở mục tiêu chính là mê cung. |
| 2026-11-26 | CONFIRMED | Dùng cơ chế hiển thị/cửa sổ bên ngoài của Windows. Khi client từ chối, ghi nhận giới hạn; không gửi thông điệp drag-end nhân tạo, lặp ép style, đổi topology hoặc vô hiệu hóa thiết bị để ép kết quả. |
| 2026-11-26 | CONFIRMED | Console C#/.NET 10 LTS x64 độc lập, dùng Win32 chuẩn, không fork. Audit không tìm thấy module phù hợp để đưa thẳng vào POC. |
| 2026-11-26 | CONFIRMED | Gate A PASS sau review chéo. Read-only trước; cô lập nhánh resize, borderless và display mode theo thứ tự trong [báo cáo khả thi](FEASIBILITY_REPORT.md). Trì hoãn UI và profile mặc định đến khi có kết quả Gate B. |

Đầu vào: [audit repo](REPOSITORY_RESEARCH.md), [Win32/rendering](RENDERING_RESEARCH.md), [test plan](TEST_PLAN.md). Chưa có khuyến nghị profile cho game.
