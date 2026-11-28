# So sánh build release

## Môi trường

- Windows 11 Home build 26300; AMD Ryzen 9 8945HX, 32 logical processors; RAM 16.425.455.616 bytes; SSD YMTC YMSS2ED08D25MC; NVIDIA RTX 5060 Laptop và AMD Radeon 610M.
- SDK 10.0.404, host/runtime 10.0.15; commit `e2ba79541826797b882b657766435a4cef62e2d6`; `main`, working tree sạch trước khi chạy.
- `dotnet publish` Release, win-x64, self-contained, single-file, IncludeNativeLibrariesForSelfExtract=true, DebugType=none, DebugSymbols=false; chỉ đổi EnableCompressionInSingleFile false/true. SDK tại `<DOTNET_ROOT>`. Cả hai **PASS**; build A có ba cảnh báo IL3000, không coi build thành công là kiểm thử chức năng.
- MSBuild `-getProperty` với các tham số publish: PublishReadyToRun, SatelliteResourceLanguages, InvariantGlobalization, PublishTrimmed, PublishAot và EnableCompressionInSingleFile mặc định đều trả chuỗi rỗng; DebugType=none, DebugSymbols=false. Không suy diễn giá trị hiệu lực từ chuỗi rỗng; A/B đặt compression tường minh.
- ZIP dùng .NET ZipFile Optimal, gồm toàn bộ publish output và README.md, LICENSE nếu có. Artifact tại `.scratch/optimization/`; ZIP không có SHA256SUMS bên trong.

| Chỉ số | A baseline | B compressed |
|---|---:|---:|
| EXE bytes (MiB) | 173.576.853 (165,54) | 75.635.227 (72,13) |
| ZIP bytes (MiB) | 69.430.625 (66,21) | 69.855.928 (66,62) |
| Tổng sau giải nén, gồm tài liệu (bytes) | 173.585.131 | 75.643.505 |
| EXE SHA-256 | `81e23b47208003bcda754d864bb4a318126481a566fbf3dc8f7c5dfa2b7565e8` | `49f5fb1b4d9ce86ddea49d6e07e636a2886768481c53e543268c227eb2119b7` |
| ZIP SHA-256 | `b2f393d04b4b872ed019accccaede5057a3a35fa2f68cf69c1a892fb51b5697a` | `21b16e8cc43bb5fcd6332cf8c611da5fa60c2d8951931e0018f6e2340cf1d793` |

FileVersion cả hai `1.1.0.0`, ProductVersion `1.1.0+e2ba79541826797b882b657766435a4cef62e2d6`. Bundle entry count/compressed count **UNVERIFIED**; chưa phân tích header. Cache thử watchdog dùng chung 8.215.952 bytes, không phân bổ được riêng A/B.

**Đề xuất tạm thời:** giữ A; B giảm EXE 97.941.626 bytes nhưng ZIP tăng 425.303 bytes. Không phê duyệt release: các hard gate và benchmark quan trọng còn chưa xác minh.
