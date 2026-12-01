(() => {
  "use strict";

  const REPO = "biuham/PT-ViewScale";
  const FALLBACK_RELEASE = {
    version: "v1.4.0",
    file: "PTViewScale-v1.4.0-win-x64.zip",
    sizeBytes: 69617449,
    date: "2026-12-01",
    downloads: 0,
    downloadUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.4.0/PTViewScale-v1.4.0-win-x64.zip",
    sumsUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.4.0/SHA256SUMS.txt",
    sha256: "3d930e88898fabfb85fec8b2563c8a91fa39689becfa8b1d3deb6cdd98f968ea"
  };

  const I18N = {
    vi: {
      "aria.nav": "Điều hướng chính",
      "aria.lang": "Ngôn ngữ",
      "aria.comparePresets": "Tỷ lệ so sánh",
      "aria.compareRange": "So sánh tỷ lệ khung hình trước và sau",
      "aria.fhWindow": "Bật hoặc tắt minh họa Frame Hold",
      "aria.showcaseTabs": "Các tab của PT ViewScale",
      "aria.focusPt": "Xem tab Play Together",
      "aria.focusVal": "Xem tab Valorant",
      "aria.focusCustom": "Xem tab Game khác",
      "aria.lightbox": "Xem trước ảnh ứng dụng",
      "aria.lbPrev": "Ảnh trước",
      "aria.lbNext": "Ảnh tiếp theo",
      "aria.lbClose": "Đóng xem trước",
      "aria.dismiss": "Đóng",
      "nav.skip": "Bỏ qua tới nội dung",
      "nav.compare": "So sánh",
      "nav.features": "Tính năng",
      "nav.app": "Giao diện",
      "nav.specs": "Thông số",
      "nav.verify": "Xác minh",
      "nav.download": "Tải xuống",
      "hero.badge": "MỚI TRONG v1.4.0 — BẢN CẬP NHẬT KHÔNG GIAN CHƠI GAME",
      "hero.eyebrow": "MỞ RỘNG TẦM NHÌN",
      "hero.tagline": "Kiểm soát nhiều hơn. Tự do hơn.",
      "hero.subtitle": "Mở rộng khung hình. Ghim cửa sổ game. Chọn màn hình chơi.",
      "hero.download": "Tải xuống cho Windows",
      "hero.meta": "Mã nguồn mở · Portable · Windows x64",
      "hero.changelog": "Nhật ký thay đổi ↗",
      "hero.downloadsSuffix": "lượt tải",
      "hero.net10Zip": "ZIP .NET 10 ↗",
      "hero.runtime": "Yêu cầu .NET 10 Desktop Runtime",
      "compare.before": "TRƯỚC · 16:9",
      "compare.afterPrefix": "SAU · ",
      "compare.val43": "4:3 Kéo giãn",
      "compare.val43After": "SAU · 4:3 KÉO GIÃN",
      "compare.caption": "Kéo thanh trượt để so sánh. Minh họa bố cục, không phải kết quả render game thực tế.",
      "mini.eyebrow": "PLAY TOGETHER <span>·</span> MINI MODE",
      "mini.titleSans": "Thu nhỏ cửa sổ.",
      "mini.titleSerif": "Tương tác trực tiếp.",
      "mini.desc": "Thu nhỏ và ghim chính cửa sổ Play Together bên trên ứng dụng khác. Dùng chuột và bàn phím trực tiếp khi cửa sổ game có tiêu điểm.",
      "mini.hotkey": "Bật hoặc khôi phục cửa sổ gốc",
      "mini.otherApp": "Ứng dụng khác",
      "mini.pinned": "Đã ghim",
      "mini.small": "Nhỏ",
      "mini.medium": "Vừa",
      "mini.large": "Lớn",
      "mini.restore": "Khôi phục",
      "mini.caption": "Minh họa tính năng tương tác — chuyển đổi giữa cửa sổ bình thường, Mini Mode và khôi phục.",
      "fh.eyebrow": "PLAY TOGETHER <span>·</span> FRAME HOLD <span>·</span> v1.3.0+",
      "fh.titleSans": "Giữ khung hình.",
      "fh.titleSerif": "Tiếp tục khi muốn.",
      "fh.desc": "Giữ khung hình cục bộ của cửa sổ Play Together (Steam) và tiếp tục ngay chỉ với một phím tắt.",
      "fh.keyPrompt": "Nhấn phím <code>`</code> (dưới Esc) để giữ hoặc tiếp tục.",
      "fh.clickHint": "Bấm vào phím, cửa sổ bên phải hoặc nhấn ` trên bàn phím",
      "fh.hl1Title": "Điều khiển một phím",
      "fh.hl1Desc": "Giữ và tiếp tục bằng phím tắt tùy chỉnh.",
      "fh.hl2Title": "Tự động nhả",
      "fh.hl2Desc": "Tự nhả khi chuyển ứng dụng, thu nhỏ hoặc đóng game.",
      "fh.hl3Title": "Khôi phục độc lập",
      "fh.hl3Desc": "Watchdog độc lập và Khôi phục khẩn cấp (<code>Ctrl+Alt+R</code>).",
      "fh.scopeNote": "Mặc định tắt. Chỉ khả dụng trên <strong>Play Together (Steam)</strong> ở chế độ cửa sổ có thanh tiêu đề hợp lệ.",
      "fh.cardTitle": "Frame Hold",
      "fh.colHotkey": "PHÍM TẮT",
      "fh.colStatus": "TRẠNG THÁI",
      "fh.colRestore": "KHÔI PHỤC KHẨN CẤP",
      "fh.statusReady": "Sẵn sàng",
      "fh.statusHolding": "Đang giữ khung hình",
      "fh.holdPill": "II Đang giữ khung hình",
      "fh.demoCaption": "Minh họa tính năng tương tác — mô phỏng cơ chế giữ/nhả cục bộ, không ghi hình từ game thực tế.",
      "monitor.eyebrow": "VALORANT <span>·</span> MONITOR PICKER",
      "monitor.titleSans": "Game của bạn.",
      "monitor.titleSerif": "Màn hình bạn chọn.",
      "monitor.desc": "Tự nhận diện màn hình đang chạy Valorant hoặc chọn thủ công, rồi chọn độ phân giải và tần số quét cho màn hình đó.",
      "monitor.one": "Màn hình chơi game",
      "monitor.two": "Màn hình phụ",
      "monitor.target": "Đang chọn · Độ phân giải mục tiêu:",
      "monitor.caption": "Mô phỏng giao diện. Màn hình còn lại giữ nguyên trong minh họa; áp dụng độc lập chỉ khả dụng với cấu hình màn hình được hỗ trợ.",
      "showcase.title": "Một công cụ. Ba khả năng.",
      "showcase.custom": "Game khác",
      "showcase.hint": "Bấm ảnh giữa để phóng to · Dùng phím ← → để chuyển tab",
      "showcase.altPlaytogether": "PT ViewScale v1.4.0 — Tab Play Together với khung hình, Frame Hold và Mini Mode",
      "showcase.altValorant": "PT ViewScale v1.4.0 — Tab Valorant với Chọn màn hình và chế độ hiển thị mục tiêu",
      "showcase.altCustom": "PT ViewScale v1.4.0 — Tab Game khác với danh sách chọn cửa sổ và xem trước",
      "hotkeys.toggle": "Bật/Tắt nhanh",
      "hotkeys.frameHold": "Giữ khung hình",
      "hotkeys.restore": "Khôi phục gốc",
      "spec.ultra": "Siêu rộng không viền",
      "spec.stretch": "Kéo giãn toàn màn hình",
      "spec.custom": "Hồ sơ tùy chỉnh",
      "spec.oss": "Mã nguồn mở · Win32 API",
      "spec.rollback": "Tự hoàn tác màn hình",
      "spec.free": "Miễn phí & Portable",
      "spec.frameHold": "Frame Hold · Điều khiển một phím",
      "spec.autoVal": "Tự động",
      "spec.watchdog": "Watchdog độc lập & Tự động nhả",
      "spec.adaptive": "Tự căn bố cục theo DPI & màn hình",
      "spec.monitor": "Chọn màn hình",
      "spec.workspace": "Cài đặt linh hoạt",
      "verify.shaTitle": "Xác minh SHA-256 trên trình duyệt",
      "verify.dropTitle": "Chọn hoặc kéo thả tệp ZIP vừa tải để kiểm tra",
      "verify.dropSub": "Tính bằng Web Crypto API ngay trên máy bạn — không tải lên máy chủ. SHA-256 chỉ xác minh tệp khớp với mã băm tham chiếu, không tự chứng minh phần mềm an toàn.",
      "verify.trust": "Nguồn tải chính thức duy nhất: <strong>pt-viewscale.vercel.app</strong> &amp; <strong>GitHub</strong> · Soi mã Win32: <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/ViewportSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">ViewportSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/FrameHoldSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">FrameHoldSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/DisplayModeSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">DisplayModeSession.cs</a>",
      "verify.copy": "Sao chép",
      "verify.copied": "Đã chép",
      "verify.hashing": "Đang tính mã băm SHA-256 cục bộ...",
      "verify.match": "✓ Khớp với mã băm tham chiếu của bản phát hành",
      "verify.mismatch": "✕ Mã băm không khớp với tệp ZIP đã công bố",
      "verify.noRef": "Đã tính SHA-256 cục bộ — hãy đối chiếu thủ công với SHA256SUMS.txt",
      "verify.unavailable": "Trình duyệt không hỗ trợ Web Crypto API trong ngữ cảnh này.",
      "toast.smartscreen": "Nếu Windows SmartScreen hiện lên → chọn <strong>More info</strong> → <strong>Run anyway</strong>",
      "toast.verify": "Xác minh SHA-256",
      "float.free": "Miễn phí",
      "qs.title": "Bắt đầu trong 3 bước.",
      "qs.tag": "3 BƯỚC",
      "qs.s1Title": "Tải xuống &amp; giải nén",
      "qs.s1Desc": "Tải tệp ZIP portable và giải nén vào một thư mục bất kỳ.",
      "qs.s2Title": "Mở game của bạn",
      "qs.s2Desc": "Mở Play Together, Valorant hoặc game khác rồi chạy <code>PTViewScale.exe</code>.",
      "qs.s3Title": "Chọn chế độ phù hợp",
      "qs.s3Desc": "Chọn tỷ lệ khung hình, Mini Mode, Frame Hold hoặc màn hình mục tiêu.",
      "qs.hotkeysTitle": "Phím tắt mặc định",
      "qs.hotkeysNote": "Đây là các phím tắt mặc định và có thể tùy chỉnh trong Cài đặt.",
      "compat.title": "Tương thích &amp; Khôi phục",
      "compat.win": "<strong>Windows x64:</strong> Tối ưu cho Windows 11 x64; bản ZIP mặc định chạy portable, không cần cài thêm runtime.",
      "compat.windowed": "<strong>Chế độ cửa sổ:</strong> Mini Mode và Frame Hold yêu cầu Play Together (Steam) ở chế độ cửa sổ có thanh tiêu đề hợp lệ.",
      "compat.recovery": "<strong>Khôi phục an toàn:</strong> Hỗ trợ Khôi phục khẩn cấp (<code>Ctrl+Alt+R</code>), tự hoàn tác màn hình sau 15 giây và Watchdog tự nhả khi thoát.",
      "compat.limits": "<strong>Giới hạn đã biết:</strong> Windows 10 và cấu hình đa màn hình vật lý chưa được kiểm thử đầy đủ; không đưa ra cam kết tuyệt đối về anti-cheat.",
      "finalCta.sub": "Miễn phí. Mã nguồn mở. Portable.",
      "finalCta.github": "Xem trên GitHub ↗",
      "footer.desc": "Công cụ điều chỉnh khung hình, ghim cửa sổ và chọn màn hình chơi game mã nguồn mở cho Windows x64.",
      "footer.colProduct": "SẢN PHẨM",
      "footer.colResources": "TÀI NGUYÊN",
      "footer.colOss": "MÃ NGUỒN MỞ",
      "footer.quickStart": "Hướng dẫn nhanh",
      "footer.changelog": "Nhật ký thay đổi",
      "footer.repo": "Mã nguồn",
      "footer.releases": "Bản phát hành",
      "footer.issues": "Báo lỗi",
      "faq.title": "Câu hỏi thường gặp",
      "faq.groupStart": "BẮT ĐẦU",
      "faq.groupSafety": "AN TOÀN &amp; KHÔI PHỤC",
      "faq.q0": "Cách dùng nhanh trong 3 bước?",
      "faq.a0": "<strong>Khung hình:</strong> 1. Giải nén ZIP · 2. Mở game &amp; chạy <code>PTViewScale.exe</code> · 3. Chọn tỷ lệ hoặc nhấn <code>Ctrl+Alt+Z</code>.<br /><strong>Frame Hold:</strong> 1. Mở Play Together Steam ở chế độ cửa sổ · 2. Bật <strong>Frame Hold</strong> · 3. Nhấn <code>`</code> để giữ hoặc tiếp tục khung hình.",
      "faq.qFhWhat": "Frame Hold là gì? Có tạm dừng máy chủ game không?",
      "faq.aFhWhat": "Frame Hold giúp bạn giữ và tiếp tục khung hình cục bộ của cửa sổ Play Together (Steam) chỉ với một phím tắt. Tính năng này <strong>không</strong> tạm dừng máy chủ game và không can thiệp dữ liệu hay bộ nhớ game.",
      "faq.qFhAvail": "Cách bật Frame Hold? Vì sao có lúc hiển thị Không khả dụng?",
      "faq.aFhAvail": "Frame Hold mặc định <strong>tắt</strong> — bật công tắc ngay trong thẻ Frame Hold ở tab Play Together hoặc trong <strong>Cài đặt → Phím tắt</strong>. Trạng thái sẽ là <em>Không khả dụng</em> nếu Play Together Steam chưa mở, hoặc game đang ở chế độ Fullscreen / Borderless không có thanh tiêu đề hợp lệ.",
      "faq.qFhKeys": "Có đổi phím tắt được không? Khi Alt+Tab hoặc cần khôi phục khẩn cấp thì sao?",
      "faq.aFhKeys": "Bạn có thể đổi phím tắt bất kỳ lúc nào trong <strong>Cài đặt → Phím tắt</strong> (mặc định là phím <code>`</code> dưới <code>Esc</code>). Khi bạn <code>Alt+Tab</code>, thu nhỏ hoặc đóng game, Frame Hold sẽ <strong>tự động nhả</strong>. Luôn có thể nhấn <code>Ctrl+Alt+R</code> để khôi phục khẩn cấp, kèm Watchdog độc lập tự nhả nếu ứng dụng thoát đột ngột.",
      "faq.qMini": "Mini Mode là gì?",
      "faq.aMini": "Thu nhỏ cửa sổ Play Together thật và có thể ghim nổi trên các ứng dụng khác.",
      "faq.qInput": "Có thể tương tác trực tiếp với cửa sổ nhỏ không?",
      "faq.aInput": "Có. Bấm vào cửa sổ game để lấy tiêu điểm, rồi dùng chuột và bàn phím như bình thường.",
      "faq.qWindow": "Mini Mode có yêu cầu chế độ cửa sổ không?",
      "faq.aWindow": "Có. Chuyển Play Together sang chế độ cửa sổ được hỗ trợ trước khi bật Mini Mode.",
      "faq.qRestore": "Làm sao khôi phục cửa sổ game?",
      "faq.aRestore": "Bấm Khôi phục trong thẻ Mini Mode, nhấn lại Ctrl+Alt+M (mặc định), hoặc dùng Ctrl+Alt+R để khôi phục khẩn cấp.",
      "faq.qWide": "Có thể dùng Mini Mode cùng Wide View không?",
      "faq.aWide": "Hai chế độ không chạy đồng thời. Khôi phục chế độ đang bật rồi chuyển sang chế độ còn lại.",
      "faq.qSelect": "Cách chọn màn hình cho Valorant?",
      "faq.aSelect": "Trong tab Valorant, dùng tự nhận diện hoặc chọn màn hình thủ công rồi chọn độ phân giải và tần số quét.",
      "faq.qSecondary": "Màn hình phụ có giữ nguyên không?",
      "faq.aSecondary": "Ứng dụng nhắm tới màn hình đã chọn. Chỉ các cấu hình hỗ trợ áp dụng độc lập mới có hành vi này; kiểm thử đa màn hình vật lý chưa được xác minh đầy đủ.",
      "faq.qIdentify": "Nhận diện màn hình làm gì?",
      "faq.aIdentify": "Hiện số trên màn hình để bạn đối chiếu với sơ đồ và danh sách chọn.",
      "faq.q1": "Tại sao Windows SmartScreen hiện cảnh báo?",
      "faq.a1": "Ứng dụng mã nguồn mở chưa có chứng chỉ ký số thương mại. Chỉ tiếp tục (<strong>More info</strong> → <strong>Run anyway</strong>) nếu bạn tải trực tiếp từ GitHub Releases chính thức, đã đối chiếu SHA-256 khớp với <code>SHA256SUMS.txt</code> và tin tưởng mã nguồn.",
      "faq.q2": "Cơ chế hoạt động với Anti-cheat?",
      "faq.a2": "Chỉ dùng Windows API chuẩn (<code>SetWindowPos</code>, <code>ChangeDisplaySettingsEx</code>) — không inject DLL, không đọc bộ nhớ hay sửa tệp game. Quyết định kiểm duyệt vẫn thuộc về nhà phát hành từng game."
    },
    en: {
      "aria.nav": "Primary navigation",
      "aria.lang": "Language",
      "aria.comparePresets": "Comparison presets",
      "aria.compareRange": "Compare before and after aspect ratio",
      "aria.fhWindow": "Toggle Frame Hold preview",
      "aria.showcaseTabs": "PT ViewScale tabs",
      "aria.focusPt": "Focus Play Together tab",
      "aria.focusVal": "Focus Valorant tab",
      "aria.focusCustom": "Focus Custom Game tab",
      "aria.lightbox": "App screenshot preview",
      "aria.lbPrev": "Previous preview",
      "aria.lbNext": "Next preview",
      "aria.lbClose": "Close preview",
      "aria.dismiss": "Dismiss",
      "nav.skip": "Skip to main content",
      "nav.compare": "Compare",
      "nav.features": "Features",
      "nav.app": "Interface",
      "nav.specs": "Specs",
      "nav.verify": "Verify",
      "nav.download": "Download",
      "hero.badge": "NEW IN v1.4.0 — THE WORKSPACE UPDATE",
      "hero.eyebrow": "EXPAND YOUR VIEW",
      "hero.tagline": "More control. More freedom.",
      "hero.subtitle": "Expand your viewport. Pin your game. Choose your display.",
      "hero.download": "Download for Windows",
      "hero.meta": "Open source · Portable · Windows x64",
      "hero.changelog": "Changelog ↗",
      "hero.downloadsSuffix": "downloads",
      "hero.net10Zip": ".NET 10 ZIP ↗",
      "hero.runtime": "Requires .NET 10 Desktop Runtime",
      "compare.before": "BEFORE · 16:9",
      "compare.afterPrefix": "AFTER · ",
      "compare.val43": "4:3 Stretched",
      "compare.val43After": "AFTER · 4:3 STRETCHED",
      "compare.caption": "Drag to compare. Conceptual framing illustration — not an exact in-engine game render.",
      "mini.eyebrow": "PLAY TOGETHER <span>·</span> MINI MODE",
      "mini.titleSans": "Small window.",
      "mini.titleSerif": "Full interaction.",
      "mini.desc": "Resize the original Play Together window and pin it above another app. Use your mouse and keyboard directly when the game window has focus.",
      "mini.hotkey": "Toggle Mini Mode or restore the original window",
      "mini.otherApp": "Another app",
      "mini.pinned": "Pinned",
      "mini.small": "Small",
      "mini.medium": "Medium",
      "mini.large": "Large",
      "mini.restore": "Restore",
      "mini.caption": "Interactive Feature Preview — switch from Normal Window to Mini Mode and back.",
      "fh.eyebrow": "PLAY TOGETHER <span>·</span> FRAME HOLD <span>·</span> v1.3.0+",
      "fh.titleSans": "Hold your view.",
      "fh.titleSerif": "Resume anytime.",
      "fh.desc": "Hold the local Play Together (Steam) window view and resume immediately with a single hotkey.",
      "fh.keyPrompt": "Press the <code>`</code> key (below Esc) to hold or resume.",
      "fh.clickHint": "Click the keycap, preview window, or press ` on your keyboard",
      "fh.hl1Title": "One-key Control",
      "fh.hl1Desc": "Hold and resume with a customizable hotkey.",
      "fh.hl2Title": "Automatic Release",
      "fh.hl2Desc": "Releases automatically on Alt+Tab, minimize, or game exit.",
      "fh.hl3Title": "Independent Recovery",
      "fh.hl3Desc": "Independent watchdog and Emergency Restore (<code>Ctrl+Alt+R</code>).",
      "fh.scopeNote": "Disabled by default. Available only for <strong>Play Together (Steam)</strong> in standard windowed mode with a valid title bar.",
      "fh.cardTitle": "Frame Hold",
      "fh.colHotkey": "HOTKEY",
      "fh.colStatus": "STATUS",
      "fh.colRestore": "EMERGENCY RESTORE",
      "fh.statusReady": "Ready",
      "fh.statusHolding": "Holding",
      "fh.holdPill": "II Holding",
      "fh.demoCaption": "Interactive Feature Preview — conceptual local hold/resume demo, not live game footage.",
      "monitor.eyebrow": "VALORANT <span>·</span> MONITOR PICKER",
      "monitor.titleSans": "Your game.",
      "monitor.titleSerif": "Your display.",
      "monitor.desc": "Automatically detect the Valorant display or select it manually, then choose the resolution and refresh rate for that display.",
      "monitor.one": "Gaming Display",
      "monitor.two": "Secondary Display",
      "monitor.target": "Selected · Target Resolution:",
      "monitor.caption": "Interface simulation. The other display stays unchanged in this demo; independent mode changes require a supported display configuration.",
      "showcase.title": "One tool. Three possibilities.",
      "showcase.custom": "Custom Game",
      "showcase.hint": "Click center preview to zoom · Press ← → to switch tabs",
      "showcase.altPlaytogether": "PT ViewScale v1.4.0 — Play Together viewport, Frame Hold and Mini Mode",
      "showcase.altValorant": "PT ViewScale v1.4.0 — Valorant Monitor Picker and target display mode",
      "showcase.altCustom": "PT ViewScale v1.4.0 — Custom Game window selector and preview",
      "hotkeys.toggle": "Quick toggle",
      "hotkeys.frameHold": "Frame Hold",
      "hotkeys.restore": "Instant restore",
      "spec.ultra": "Ultrawide Borderless",
      "spec.stretch": "True Stretched",
      "spec.custom": "Custom Profiles",
      "spec.oss": "Open source · Native API",
      "spec.rollback": "Auto Display Rollback",
      "spec.free": "Free & Portable",
      "spec.frameHold": "Frame Hold · One-key Control",
      "spec.autoVal": "Auto",
      "spec.watchdog": "Independent Watchdog & Auto-Release",
      "spec.adaptive": "Adaptive Startup Layout",
      "spec.monitor": "Monitor Picker",
      "spec.workspace": "Responsive Settings",
      "verify.shaTitle": "In-browser SHA-256 verifier",
      "verify.dropTitle": "Click or drop your downloaded ZIP file here",
      "verify.dropSub": "Computed locally via Web Crypto API — never uploaded. SHA-256 only verifies integrity against the reference hash, not software safety.",
      "verify.trust": "Official download sources only: <strong>pt-viewscale.vercel.app</strong> &amp; <strong>GitHub</strong> · Inspect Win32 code: <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/ViewportSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">ViewportSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/FrameHoldSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">FrameHoldSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/DisplayModeSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">DisplayModeSession.cs</a>",
      "verify.copy": "Copy",
      "verify.copied": "Copied",
      "verify.hashing": "Computing SHA-256 locally...",
      "verify.match": "✓ Matches the published release reference hash",
      "verify.mismatch": "✕ Checksum does not match the published ZIP",
      "verify.noRef": "Computed local SHA-256 — compare manually against SHA256SUMS.txt",
      "verify.unavailable": "Web Crypto API is unavailable in this browser context.",
      "toast.smartscreen": "If Windows SmartScreen appears → click <strong>More info</strong> → <strong>Run anyway</strong>",
      "toast.verify": "Verify SHA-256",
      "float.free": "Free",
      "qs.title": "Get started in 3 steps.",
      "qs.tag": "3 STEPS",
      "qs.s1Title": "Download &amp; extract",
      "qs.s1Desc": "Download the portable ZIP archive and extract it to any folder.",
      "qs.s2Title": "Open your game",
      "qs.s2Desc": "Launch Play Together, Valorant, or another game, then run <code>PTViewScale.exe</code>.",
      "qs.s3Title": "Choose your mode",
      "qs.s3Desc": "Pick an aspect ratio, Mini Mode, Frame Hold, or your target display.",
      "qs.hotkeysTitle": "Default hotkeys",
      "qs.hotkeysNote": "These are default hotkeys and can be customized in Settings.",
      "compat.title": "Compatibility &amp; Recovery",
      "compat.win": "<strong>Windows x64:</strong> Built for Windows 11 x64; the default ZIP runs portable with no extra runtime required.",
      "compat.windowed": "<strong>Windowed mode:</strong> Mini Mode and Frame Hold require Play Together (Steam) in windowed mode with a valid title bar.",
      "compat.recovery": "<strong>Safe recovery:</strong> Includes Emergency Restore (<code>Ctrl+Alt+R</code>), 15-second display rollback, and an exit watchdog.",
      "compat.limits": "<strong>Known limits:</strong> Windows 10 and physical multi-monitor setups are not yet fully verified; no absolute anti-cheat guarantee is claimed.",
      "finalCta.sub": "Free. Open source. Portable.",
      "finalCta.github": "View on GitHub ↗",
      "footer.desc": "Open-source viewport scaling, window pinning, and display selection utility for Windows x64.",
      "footer.colProduct": "PRODUCT",
      "footer.colResources": "RESOURCES",
      "footer.colOss": "OPEN SOURCE",
      "footer.quickStart": "Quick Start",
      "footer.changelog": "Changelog",
      "footer.repo": "Repository",
      "footer.releases": "Releases",
      "footer.issues": "Report an issue",
      "faq.title": "Frequently Asked Questions",
      "faq.groupStart": "GETTING STARTED",
      "faq.groupSafety": "SAFETY &amp; RECOVERY",
      "faq.q0": "How to use in 3 steps?",
      "faq.a0": "<strong>Viewport:</strong> 1. Extract ZIP · 2. Open your game &amp; run <code>PTViewScale.exe</code> · 3. Pick a ratio or press <code>Ctrl+Alt+Z</code>.<br /><strong>Frame Hold:</strong> 1. Open Play Together Steam in windowed mode · 2. Enable <strong>Frame Hold</strong> · 3. Press <code>`</code> to hold or resume.",
      "faq.qFhWhat": "What is Frame Hold? Does it pause the game server?",
      "faq.aFhWhat": "Frame Hold lets you hold and resume the local Play Together (Steam) window view with a single hotkey. It does <strong>not</strong> pause the game server and never modifies game memory or files.",
      "faq.qFhAvail": "How do I enable Frame Hold? Why can it show Unavailable?",
      "faq.aFhAvail": "Frame Hold is <strong>off by default</strong> — toggle it on in the Play Together tab's Frame Hold card or in <strong>Settings → Hotkeys</strong>. It shows <em>Unavailable</em> when Play Together Steam is not running, or when the game is in Fullscreen / Borderless mode without a standard title bar.",
      "faq.qFhKeys": "Can I change the hotkey? What happens on Alt+Tab or Emergency Restore?",
      "faq.aFhKeys": "You can customize the hotkey anytime in <strong>Settings → Hotkeys</strong> (default is <code>`</code> below <code>Esc</code>). Switching apps (<code>Alt+Tab</code>), minimizing, or closing the game triggers <strong>Automatic Release</strong>. <code>Ctrl+Alt+R</code> always restores immediately, backed by an independent watchdog.",
      "faq.qMini": "What is Mini Mode?",
      "faq.aMini": "It resizes the original Play Together window and can pin it above other apps.",
      "faq.qInput": "Can I interact directly with the small game window?",
      "faq.aInput": "Yes. Click the game window to focus it, then use your mouse and keyboard as usual.",
      "faq.qWindow": "Does Mini Mode require windowed mode?",
      "faq.aWindow": "Yes. Switch Play Together to a supported windowed mode before enabling Mini Mode.",
      "faq.qRestore": "How do I restore the game window?",
      "faq.aRestore": "Click Restore in the Mini Mode card, press Ctrl+Alt+M again (default), or use Ctrl+Alt+R for Emergency Restore.",
      "faq.qWide": "Can I use Mini Mode together with Wide View?",
      "faq.aWide": "Only one can run at a time. Restore the current mode before switching.",
      "faq.qSelect": "How do I select a Valorant monitor?",
      "faq.aSelect": "In the Valorant tab, use auto-detection or pick a display manually, then choose its resolution and refresh rate.",
      "faq.qSecondary": "Will the secondary display remain unchanged?",
      "faq.aSecondary": "The app targets the selected display. Independent changes depend on a supported configuration; physical multi-monitor behavior has not been fully verified.",
      "faq.qIdentify": "What is Monitor Identify?",
      "faq.aIdentify": "It shows a number on each display so you can match it to the arrangement and picker.",
      "faq.q1": "Why does Windows SmartScreen warn on launch?",
      "faq.a1": "This open-source build has no commercial code-signing certificate. Only proceed (<strong>More info</strong> → <strong>Run anyway</strong>) if you downloaded directly from official GitHub Releases, verified the SHA-256 against <code>SHA256SUMS.txt</code>, and trust the source code.",
      "faq.q2": "How does it behave with Anti-cheat?",
      "faq.a2": "Uses standard Windows APIs only (<code>SetWindowPos</code>, <code>ChangeDisplaySettingsEx</code>) — no DLL injection, memory access, or game file edits. Enforcement policies always rest with each publisher."
    }
  };

  const COMPARE_PRESETS = {
    pt32: { ratio: "32:9", pill: "32:9 · 2560×720", heightPct: 50, stretched: false },
    pt64: { ratio: "64:9", pill: "64:9 · 2560×360", heightPct: 25, stretched: false },
    pt163: { ratio: "16:3", pill: "16:3 · 2560×480", heightPct: 33.333, stretched: false },
    val43: { ratio: null, pill: "4:3 → 16:9 · 1600×1200", heightPct: 100, stretched: true }
  };

  const SHOT_ALT_KEYS = {
    playtogether: "showcase.altPlaytogether",
    valorant: "showcase.altValorant",
    custom: "showcase.altCustom"
  };

  let currentLang = resolveInitialLang();
  let currentRelease = { ...FALLBACK_RELEASE };
  let isFrameHolding = false;
  let activeComparePreset = "pt32";
  let lastHashState = null;
  let syncLightboxRef = null;

  function resolveInitialLang() {
    try {
      const saved = localStorage.getItem("ptv_lang");
      if (saved === "vi" || saved === "en") return saved;
    } catch (_) {}
    return (navigator.language || "").toLowerCase().startsWith("vi") ? "vi" : "en";
  }

  function formatMebibytes(bytes) {
    return `${(bytes / (1024 * 1024)).toFixed(1)} MiB`;
  }

  function syncCompareLabel() {
    const afterLabel = document.getElementById("after-label");
    const preset = COMPARE_PRESETS[activeComparePreset];
    if (!afterLabel || !preset) return;
    afterLabel.textContent = preset.ratio
      ? `${I18N[currentLang]["compare.afterPrefix"]}${preset.ratio}`
      : I18N[currentLang]["compare.val43After"];
  }

  function syncShowcaseMedia(lang) {
    const suffix = lang === "vi" ? "-vi" : "";
    const dict = I18N[lang];
    document.querySelectorAll("source[data-shot]").forEach((source) => {
      source.setAttribute("srcset", `./assets/app-${source.dataset.shot}${suffix}.webp`);
    });
    document.querySelectorAll("img[data-shot]").forEach((img) => {
      const shot = img.dataset.shot;
      img.setAttribute("src", `./assets/app-${shot}${suffix}.png`);
      if (SHOT_ALT_KEYS[shot] && dict[SHOT_ALT_KEYS[shot]]) {
        img.setAttribute("alt", dict[SHOT_ALT_KEYS[shot]]);
      }
    });
    if (syncLightboxRef) syncLightboxRef();
  }

  function renderHashResult() {
    const out = document.getElementById("hash-result");
    if (!out || !lastHashState) return;
    out.hidden = false;
    if (lastHashState.error) {
      out.className = "hash-result is-mismatch";
      out.textContent = I18N[currentLang]["verify.unavailable"];
      return;
    }
    const { matched, hasRef, fileName, hex } = lastHashState;
    out.className = `hash-result ${matched ? "is-match" : (hasRef ? "is-mismatch" : "")}`;
    out.innerHTML = "";
    const title = document.createElement("strong");
    title.textContent = hasRef
      ? (matched ? I18N[currentLang]["verify.match"] : I18N[currentLang]["verify.mismatch"])
      : I18N[currentLang]["verify.noRef"];
    const code = document.createElement("code");
    code.className = "mono";
    code.textContent = `${fileName}: ${hex}`;
    out.append(title, code);
  }

  function applyLanguage(lang) {
    currentLang = lang;
    document.documentElement.lang = lang;
    try { localStorage.setItem("ptv_lang", lang); } catch (_) {}

    const faqDetails = [...document.querySelectorAll("#faq details")];
    const openStates = faqDetails.map((d) => d.open);

    const dict = I18N[lang];
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      const key = el.getAttribute("data-i18n");
      if (dict[key]) el.innerHTML = dict[key];
    });
    document.querySelectorAll("[data-i18n-aria]").forEach((el) => {
      const key = el.getAttribute("data-i18n-aria");
      if (dict[key]) el.setAttribute("aria-label", dict[key]);
    });

    faqDetails.forEach((d, i) => { d.open = openStates[i]; });

    document.querySelectorAll(".lang-btn").forEach((btn) => {
      const active = btn.getAttribute("data-lang") === lang;
      btn.classList.toggle("is-active", active);
      btn.setAttribute("aria-pressed", String(active));
    });

    syncCompareLabel();
    syncShowcaseMedia(lang);
    renderDownloadsCount();
    syncFrameHoldPreview();
    renderHashResult();
  }

  function syncFrameHoldPreview() {
    const win = document.getElementById("fh-demo-window");
    const btn = document.getElementById("fh-demo-toggle");
    const status = document.getElementById("fh-demo-status");
    const statusText = document.getElementById("fh-demo-status-text");
    if (!win || !btn) return;

    win.classList.toggle("is-holding", isFrameHolding);
    win.setAttribute("aria-pressed", String(isFrameHolding));
    btn.classList.toggle("is-holding", isFrameHolding);
    btn.setAttribute("aria-pressed", String(isFrameHolding));

    if (status) {
      status.classList.toggle("is-holding", isFrameHolding);
      status.classList.toggle("is-ready", !isFrameHolding);
    }
    if (statusText) {
      statusText.textContent = I18N[currentLang][isFrameHolding ? "fh.statusHolding" : "fh.statusReady"];
    }
  }

  function wireFrameHoldPreview() {
    const win = document.getElementById("fh-demo-window");
    const btn = document.getElementById("fh-demo-toggle");
    if (!win || !btn) return;

    const toggle = () => {
      isFrameHolding = !isFrameHolding;
      syncFrameHoldPreview();
    };

    btn.addEventListener("click", toggle);
    win.addEventListener("click", toggle);
    win.addEventListener("keydown", (e) => {
      if (e.key === "Enter" || e.key === " ") {
        e.preventDefault();
        toggle();
      }
    });

    document.addEventListener("keydown", (e) => {
      if (e.key !== "`" || e.ctrlKey || e.altKey || e.metaKey) return;
      const t = e.target;
      if (t && (t.tagName === "INPUT" || t.tagName === "TEXTAREA" || t.tagName === "SELECT" || t.isContentEditable)) return;
      e.preventDefault();
      toggle();
    });

    syncFrameHoldPreview();
  }

  function renderDownloadsCount() {
    const sep = document.getElementById("downloads-sep");
    const el = document.getElementById("release-downloads");
    if (!sep || !el) return;
    // ponytail: hide early download counts until >= 100 downloads
    if (currentRelease.downloads >= 100) {
      sep.hidden = false;
      el.hidden = false;
      el.textContent = `${currentRelease.downloads.toLocaleString()} ${I18N[currentLang]["hero.downloadsSuffix"]}`;
    } else {
      sep.hidden = true;
      el.hidden = true;
    }
  }

  function applyReleaseInfo(info) {
    currentRelease = info;
    document.querySelectorAll("[data-release-version]").forEach((el) => { el.textContent = info.version; });
    document.querySelectorAll("[data-release-size]").forEach((el) => { el.textContent = formatMebibytes(info.sizeBytes); });
    document.querySelectorAll("[data-download-link]").forEach((el) => { el.setAttribute("href", info.downloadUrl); });
    document.querySelectorAll("[data-sums-link]").forEach((el) => { el.setAttribute("href", info.sumsUrl); });

    const shaEl = document.getElementById("sha256-value");
    if (shaEl && info.sha256) shaEl.textContent = info.sha256;

    renderDownloadsCount();
  }

  async function hydrateRelease() {
    applyReleaseInfo(FALLBACK_RELEASE);
    try {
      const res = await fetch(`https://api.github.com/repos/${REPO}/releases/tags/${FALLBACK_RELEASE.version}`, {
        headers: { Accept: "application/vnd.github+json" }
      });
      if (!res.ok) return;
      const data = await res.json();
      const assets = Array.isArray(data.assets) ? data.assets : [];
      const zip = assets.find((a) => a.name === FALLBACK_RELEASE.file);
      if (!zip) return;

      const sums = assets.find((a) => /SHA256SUMS/i.test(a.name || ""));
      const version = data.tag_name || FALLBACK_RELEASE.version;
      const sha = typeof zip.digest === "string" && zip.digest.startsWith("sha256:")
        ? zip.digest.slice(7)
        : (version === FALLBACK_RELEASE.version ? FALLBACK_RELEASE.sha256 : "See SHA256SUMS.txt");

      applyReleaseInfo({
        version,
        file: zip.name || FALLBACK_RELEASE.file,
        sizeBytes: typeof zip.size === "number" ? zip.size : FALLBACK_RELEASE.sizeBytes,
        date: typeof data.published_at === "string" ? data.published_at.slice(0, 10) : FALLBACK_RELEASE.date,
        downloads: typeof zip.download_count === "number" ? zip.download_count : 0,
        downloadUrl: zip.browser_download_url || FALLBACK_RELEASE.downloadUrl,
        sumsUrl: sums && sums.browser_download_url ? sums.browser_download_url : FALLBACK_RELEASE.sumsUrl,
        sha256: sha
      });
    } catch (_) {}
  }

  function wireCompareSlider() {
    const stage = document.getElementById("compare-stage");
    const range = document.getElementById("compare-range");
    const viewport = document.getElementById("after-viewport");
    const afterLabel = document.getElementById("after-label");
    const pillAfter = document.getElementById("pill-after");
    if (!stage || !range || !viewport) return;

    range.addEventListener("input", () => {
      stage.style.setProperty("--split", `${range.value}%`);
    });

    document.querySelectorAll(".preset-tab").forEach((tab) => {
      tab.addEventListener("click", () => {
        const key = tab.getAttribute("data-preset");
        const preset = COMPARE_PRESETS[key];
        if (!preset) return;
        activeComparePreset = key;
        viewport.style.height = `${preset.heightPct}%`;
        stage.classList.toggle("is-stretched", preset.stretched);
        syncCompareLabel();
        if (pillAfter) pillAfter.textContent = preset.pill;

        document.querySelectorAll(".preset-tab").forEach((t) => {
          const active = t === tab;
          t.classList.toggle("is-active", active);
          t.setAttribute("aria-selected", String(active));
        });
      });
    });
  }

  function wireWorkspacePreviews() {
    const miniStage = document.getElementById("mini-stage");
    const pinned = document.getElementById("mini-pinned");
    const sizes = document.querySelectorAll("[data-mini-size]");
    sizes.forEach((button) => button.addEventListener("click", () => {
      miniStage.dataset.size = button.dataset.miniSize;
      pinned.hidden = button.dataset.miniSize === "normal";
      sizes.forEach((size) => size.setAttribute("aria-pressed", String(size === button)));
    }));

    const target = document.getElementById("monitor-target");
    const displays = document.querySelectorAll("[data-monitor]");
    displays.forEach((button) => button.addEventListener("click", () => {
      target.textContent = button.dataset.monitor;
      displays.forEach((display) => {
        const selected = display === button;
        display.setAttribute("aria-pressed", String(selected));
        display.querySelector("small").textContent = selected ? display.dataset.monitor : display.dataset.native;
      });
    }));
  }

  function wireFannedShowcase() {
    const section = document.getElementById("showcase");
    const stage = document.getElementById("fanned-stage");
    const cards = [...document.querySelectorAll(".fan-card")];
    const tabs = [...document.querySelectorAll(".showcase-tab")];
    const dialog = document.getElementById("lightbox");
    const lbImg = document.getElementById("lightbox-img");
    const lbTitle = document.getElementById("lightbox-title");
    if (!cards.length) return;

    let activeIdx = 0;
    const syncLightbox = () => {
      if (!dialog || !lbImg) return;
      const img = cards[activeIdx].querySelector("img");
      if (!img) return;
      lbImg.src = img.currentSrc || img.src;
      lbImg.alt = img.alt;
      if (lbTitle && tabs[activeIdx]) lbTitle.textContent = tabs[activeIdx].textContent.trim();
    };
    syncLightboxRef = () => {
      if (dialog && dialog.open) syncLightbox();
    };

    const setActive = (idx) => {
      const n = cards.length;
      activeIdx = ((idx % n) + n) % n;
      const prev = (activeIdx - 1 + n) % n;
      const next = (activeIdx + 1) % n;
      cards.forEach((c, i) => {
        c.classList.toggle("is-focused", i === activeIdx);
        c.classList.toggle("is-prev", i === prev);
        c.classList.toggle("is-next", i === next);
      });
      tabs.forEach((t, i) => {
        const active = i === activeIdx;
        t.classList.toggle("is-active", active);
        t.setAttribute("aria-selected", String(active));
      });
      if (dialog && dialog.open) syncLightbox();
    };

    cards.forEach((card, i) => {
      card.addEventListener("click", () => {
        if (i === activeIdx && dialog && typeof dialog.showModal === "function") {
          syncLightbox();
          dialog.showModal();
        } else {
          setActive(i);
        }
      });
    });
    tabs.forEach((tab, i) => tab.addEventListener("click", () => setActive(i)));

    // Keyboard navigation (← / →) inside showcase or open lightbox
    document.addEventListener("keydown", (e) => {
      if (e.key !== "ArrowLeft" && e.key !== "ArrowRight") return;
      const inShowcase = section && section.contains(document.activeElement);
      const inDialog = dialog && dialog.open;
      if (!inShowcase && !inDialog) return;
      e.preventDefault();
      setActive(activeIdx + (e.key === "ArrowRight" ? 1 : -1));
    });

    // Touch swipe on mobile
    if (stage) {
      let startX = 0;
      stage.addEventListener("touchstart", (e) => { startX = e.touches[0].clientX; }, { passive: true });
      stage.addEventListener("touchend", (e) => {
        const dx = e.changedTouches[0].clientX - startX;
        if (Math.abs(dx) > 40) setActive(activeIdx + (dx < 0 ? 1 : -1));
      }, { passive: true });
    }

    // Lightbox controls & backdrop close
    if (dialog) {
      document.getElementById("lightbox-prev")?.addEventListener("click", () => setActive(activeIdx - 1));
      document.getElementById("lightbox-next")?.addEventListener("click", () => setActive(activeIdx + 1));
      document.getElementById("lightbox-close")?.addEventListener("click", () => dialog.close());
      dialog.addEventListener("click", (e) => { if (e.target === dialog) dialog.close(); });
    }

    setActive(0);
  }

  function wireDownloadToast() {
    const toast = document.getElementById("dl-toast");
    const closeBtn = document.getElementById("dl-toast-close");
    const verifyLink = document.getElementById("dl-toast-verify");
    if (!toast) return;
    let timer = null;
    const hide = () => {
      toast.hidden = true;
      if (timer) { clearTimeout(timer); timer = null; }
    };
    document.querySelectorAll("[data-download-link]").forEach((link) => {
      link.addEventListener("click", () => {
        toast.hidden = false;
        if (timer) clearTimeout(timer);
        timer = setTimeout(hide, 12000);
      });
    });
    closeBtn?.addEventListener("click", hide);
    verifyLink?.addEventListener("click", hide);
  }

  function wireFloatingBar() {
    const heroTarget = document.querySelector("#hero-section .hero-cta") || document.getElementById("hero-section");
    const finalCta = document.getElementById("final-cta");
    const lightbox = document.getElementById("lightbox");
    const bar = document.getElementById("float-bar");
    if (!heroTarget || !bar || !("IntersectionObserver" in window)) return;

    let heroVisible = true;
    let finalCtaVisible = false;

    const syncBar = () => {
      const lightboxOpen = Boolean(lightbox && lightbox.open);
      const pastHero = !heroVisible;
      const showBar = pastHero && !finalCtaVisible && !lightboxOpen;
      document.body.classList.toggle("is-scrolled", pastHero);
      document.body.classList.toggle("float-bar-hidden", !showBar);
      bar.setAttribute("aria-hidden", String(!showBar));
      bar.inert = !showBar;
    };

    const io = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.target === heroTarget) heroVisible = entry.isIntersecting;
          if (entry.target === finalCta) finalCtaVisible = entry.isIntersecting;
        });
        syncBar();
      },
      { threshold: 0.05 }
    );

    io.observe(heroTarget);
    if (finalCta) io.observe(finalCta);

    if (lightbox) {
      lightbox.addEventListener("close", syncBar);
      if ("MutationObserver" in window) {
        new MutationObserver(syncBar).observe(lightbox, { attributes: true, attributeFilter: ["open"] });
      }
    }
  }

  async function verifyLocalFile(file) {
    const out = document.getElementById("hash-result");
    if (!file || !out) return;
    out.hidden = false;
    out.className = "hash-result";
    out.textContent = I18N[currentLang]["verify.hashing"];

    try {
      const buf = await file.arrayBuffer();
      const digest = await crypto.subtle.digest("SHA-256", buf);
      const hex = [...new Uint8Array(digest)].map((b) => b.toString(16).padStart(2, "0")).join("");
      const expected = (currentRelease.sha256 || "").trim().toLowerCase();
      const hasRef = /^[0-9a-f]{64}$/.test(expected);
      const matched = hasRef && hex === expected;
      lastHashState = { matched, hasRef, fileName: file.name, hex, error: false };
      renderHashResult();
    } catch (_) {
      lastHashState = { error: true };
      renderHashResult();
    }
  }

  function wireHashDropzone() {
    const dropzone = document.getElementById("hash-dropzone");
    const input = document.getElementById("hash-file-input");
    if (!dropzone || !input) return;

    input.addEventListener("change", () => {
      if (input.files && input.files[0]) verifyLocalFile(input.files[0]);
    });

    ["dragenter", "dragover"].forEach((ev) => {
      dropzone.addEventListener(ev, (e) => {
        e.preventDefault();
        dropzone.classList.add("is-dragover");
      });
    });

    ["dragleave", "drop"].forEach((ev) => {
      dropzone.addEventListener(ev, (e) => {
        e.preventDefault();
        dropzone.classList.remove("is-dragover");
      });
    });

    dropzone.addEventListener("drop", (e) => {
      const file = e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files[0];
      if (file) verifyLocalFile(file);
    });
  }

  function wireCopyButtons() {
    document.querySelectorAll("[data-copy-target]").forEach((btn) => {
      btn.addEventListener("click", async () => {
        const target = document.getElementById(btn.getAttribute("data-copy-target"));
        if (!target) return;
        try {
          await navigator.clipboard.writeText(target.textContent.trim());
          btn.textContent = I18N[currentLang]["verify.copied"];
          setTimeout(() => { btn.textContent = I18N[currentLang]["verify.copy"]; }, 1600);
        } catch (_) {}
      });
    });
  }

  function wireReveal() {
    const nodes = document.querySelectorAll(".reveal");
    if (!("IntersectionObserver" in window)) {
      nodes.forEach((n) => n.classList.add("is-visible"));
      return;
    }
    const io = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            entry.target.classList.add("is-visible");
            io.unobserve(entry.target);
          }
        });
      },
      { threshold: 0.08 }
    );
    nodes.forEach((n) => io.observe(n));
  }

  document.querySelectorAll(".lang-btn").forEach((btn) => {
    btn.addEventListener("click", () => applyLanguage(btn.getAttribute("data-lang")));
  });

  wireCompareSlider();
  wireWorkspacePreviews();
  wireFrameHoldPreview();
  wireFannedShowcase();
  wireDownloadToast();
  wireFloatingBar();
  wireHashDropzone();
  wireCopyButtons();
  wireReveal();
  applyLanguage(currentLang);
  hydrateRelease();
})();
