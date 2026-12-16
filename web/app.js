(() => {
  "use strict";

  const REPO = "biuham/PT-ViewScale";
  const FALLBACK_RELEASE = {
    version: "v1.6.2",
    file: "PTViewScale-v1.6.2-win-x64.zip",
    sizeBytes: 76289580,
    date: "2026-12-16",
    downloads: 0,
    downloadUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.6.2/PTViewScale-v1.6.2-win-x64.zip",
    sumsUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.6.2/SHA256SUMS.txt",
    sha256: "042e3d5244bc62a3d98436bfe564ff32833eb0bae51bad33d9e1ff3602573838"
  };

  const I18N = {
    vi: {
      "aria.nav": "Điều hướng chính",
      "aria.lang": "Ngôn ngữ",
      "aria.comparePresets": "Tỷ lệ so sánh",
      "aria.compareRange": "So sánh tỷ lệ khung hình trước và sau",
      "aria.heroPreviewPresets": "Tỷ lệ khung hình xem trước",
      "aria.featureStrip": "Tính năng chính",
      "aria.showcaseTabs": "Các tab của PT ViewScale",
      "aria.focusPt": "Xem tab Play Together",
      "aria.focusVal": "Xem tab Valorant",
      "aria.focusCustom": "Xem tab Game khác",
      "aria.focusInspector": "Xem cửa sổ Game Window Inspector",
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
      "hero.badge": "v1.6.2 — TỐI ƯU KHI CHỜ & SỬA LỖI LỆNH NHANH",
      "hero.eyebrow": "MỞ RỘNG TẦM NHÌN",
      "hero.title1": "Màn hình của bạn.",
      "hero.title2": "Luật chơi của bạn.",
      "hero.tagline": "Kiểm soát nhiều hơn. Tự do hơn.",
      "hero.subtitle": "Mở rộng khung hình. Ghim cửa sổ game. Chọn màn hình chơi.",
      "hero.download": "Tải xuống cho Windows",
      "hero.meta": "Mã nguồn mở · Portable · Windows x64",
      "hero.changelog": "Nhật ký thay đổi ↗",
      "hero.downloadsSuffix": "lượt tải",
      "hero.net10Zip": "ZIP .NET 10 ↗",
      "hero.runtime": "Yêu cầu .NET 10 Desktop Runtime",
      "hero.cardEngine": "KHUNG HÌNH",
      "hero.cardEngineSub": "Siêu rộng không viền",
      "hero.cardHotkey": "ĐIỀU KHIỂN NHANH",
      "hero.cardHotkeySub": "Bật/Tắt Wide View",
      "hero.cardHotkeyMeta": "Chuyển khung không viền tức thì",
      "hero.cardRecovery": "KHÔI PHỤC AN TOÀN",
      "hero.cardRec1": "Tự hoàn tác màn hình 15 giây",
      "hero.cardRec2": "Watchdog độc lập",
      "hero.cardRec3": "Khôi phục khẩn cấp · Ctrl+Alt+R",
      "hero.cardWorkspace": "KHÔNG GIAN LÀM VIỆC",
      "hero.cardWorkspaceMeta": "Điều khiển khung hình & màn hình theo từng game",
      "hero.previewNative": "Màn hình gốc",
      "hero.previewTarget": "Khung mục tiêu",
      "hero.previewHeight": "Chiều cao khung",
      "hero.previewDisplay": "Độ phân giải màn",
      "hero.previewDisplayVal": "2560 × 1440 (Gốc)",
      "hero.previewCaption": "Minh họa hình học khung cửa sổ — thể hiện tỷ lệ khung hình, không phải góc nhìn FOV trong game.",
      "strip.wideView": "Wide View",
      "strip.miniMode": "Mini Mode",
      "strip.frameHold": "Frame Hold",
      "strip.focusMode": "Focus Mode",
      "strip.inspector": "Window Inspector",
      "compare.before": "TRƯỚC · 16:9",
      "compare.afterPrefix": "SAU · ",
      "compare.val43": "4:3 Kéo giãn",
      "compare.val43After": "SAU · 4:3 KÉO GIÃN",
      "compare.modeBorderless": "Khung cửa sổ không viền",
      "compare.modeStretched": "Chế độ hiển thị kéo giãn thực",
      "compare.caption": "Kéo thanh trượt để so sánh. Minh họa bố cục, không phải kết quả render game thực tế.",
      "showcase.lead": "Khám phá giao diện PT ViewScale thực tế.",
      "showcase.title": "Thiết kế để làm chủ.",
      "showcase.custom": "Game khác",
      "showcase.inspector": "Kiểm tra cửa sổ",
      "showcase.inspectorSummary": "Game Window Inspector: Hình học cửa sổ · Màn hình &amp; DPI · Trạng thái con trỏ · Điều kiện tính năng · Xuất chẩn đoán TXT/JSON cục bộ có ẩn thông tin riêng tư.",
      "showcase.hint": "Bấm ảnh giữa để phóng to · Dùng phím ← → để chuyển tab",
      "showcase.altPlaytogether": "PT ViewScale v1.6.1 — Tab Play Together với khung hình, Ambient Dimmer, Frame Hold, Mini Mode và Focus Mode",
      "showcase.altValorant": "PT ViewScale v1.6.1 — Tab Valorant với Chọn màn hình và chế độ hiển thị mục tiêu",
      "showcase.altCustom": "PT ViewScale v1.6.1 — Tab Game khác với danh sách chọn cửa sổ, Focus Mode và xem trước",
      "showcase.altInspector": "PT ViewScale v1.6.1 — Game Window Inspector hiển thị hình học cửa sổ, DPI, trạng thái con trỏ và điều kiện tính năng",
      "hotkeys.toggle": "Bật/Tắt nhanh",
      "hotkeys.frameHold": "Giữ khung hình",
      "hotkeys.focusMode": "Focus Mode",
      "hotkeys.quickCommand": "Lệnh nhanh",
      "hotkeys.restore": "Khôi phục gốc",
      "spec.ultra": "Siêu rộng không viền",
      "spec.stretch": "Kéo giãn thực",
      "spec.rollback": "Tự động hoàn tác hiển thị",
      "spec.oss": "Mã nguồn mở",
      "spec.portable": "Chạy trực tiếp không cần cài",
      "spec.bilingual": "Giao diện song ngữ",
      "verify.shaTitle": "Xác minh SHA-256 trên trình duyệt",
      "verify.dropTitle": "Chọn hoặc kéo thả tệp ZIP vừa tải để kiểm tra",
      "verify.dropSub": "Tính bằng Web Crypto API ngay trên máy bạn — không tải lên máy chủ. SHA-256 chỉ xác minh tệp khớp với mã băm tham chiếu, không tự chứng minh phần mềm an toàn.",
      "verify.trust": "Nguồn tải chính thức duy nhất: <strong>pt-viewscale.vercel.app</strong> &amp; <strong>GitHub</strong> · Soi mã Win32: <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/ViewportSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">ViewportSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/FrameHoldSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">FrameHoldSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/FocusMode/FocusModeSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">FocusModeSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/DisplayModeSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">DisplayModeSession.cs</a>",
      "verify.copy": "Sao chép",
      "verify.copied": "Đã chép",
      "verify.hashing": "Đang tính mã băm SHA-256 cục bộ...",
      "verify.match": "✓ Khớp với mã băm tham chiếu của bản phát hành",
      "verify.mismatch": "✕ Mã băm không khớp với tệp ZIP đã công bố",
      "verify.noRef": "Đã tính SHA-256 cục bộ — hãy đối chiếu thủ công với SHA256SUMS.txt",
      "verify.unavailable": "Trình duyệt không hỗ trợ Web Crypto API trong ngữ cảnh này.",
      "toast.smartscreen": "Nếu Windows SmartScreen hiện lên → chọn <strong>More info</strong> → <strong>Run anyway</strong>",
      "toast.verify": "Xác minh SHA-256",
      "qs.title": "Bắt đầu trong 3 bước.",
      "qs.tag": "3 BƯỚC",
      "qs.s1Title": "Tải xuống &amp; giải nén",
      "qs.s1Desc": "Tải tệp ZIP portable và giải nén vào một thư mục bất kỳ.",
      "qs.s2Title": "Mở game của bạn",
      "qs.s2Desc": "Mở Play Together, Valorant hoặc game khác rồi chạy <code>PTViewScale.exe</code>.",
      "qs.s3Title": "Chọn chế độ phù hợp",
      "qs.s3Desc": "Chọn tỷ lệ khung hình, Ambient Dimmer, Mini Mode, Frame Hold, Focus Mode, Lệnh nhanh (Ctrl+Alt+Space) hoặc màn hình mục tiêu.",
      "qs.hotkeysTitle": "Phím tắt mặc định",
      "qs.hotkeysNote": "Đây là các phím tắt mặc định và có thể tùy chỉnh trong Cài đặt.",
      "compat.title": "Tương thích &amp; Khôi phục",
      "compat.win": "<strong>Windows x64:</strong> Tối ưu cho Windows 11 x64; bản ZIP mặc định chạy portable, không cần cài thêm runtime.",
      "compat.windowed": "<strong>Chế độ cửa sổ:</strong> Mini Mode và Frame Hold yêu cầu Play Together (Steam) ở chế độ cửa sổ có thanh tiêu đề hợp lệ.",
      "compat.recovery": "<strong>Khôi phục an toàn:</strong> Hỗ trợ Khôi phục khẩn cấp (<code>Ctrl+Alt+R</code>), tự hoàn tác màn hình sau 15 giây và Watchdog tự nhả Frame Hold / Focus Mode khi thoát.",
      "compat.limits": "<strong>Giới hạn đã biết:</strong> Windows 10 và cấu hình đa màn hình vật lý chưa được kiểm thử đầy đủ; không đưa ra cam kết tuyệt đối về anti-cheat.",
      "finalCta.title": "Sẵn sàng làm chủ khung hình?",
      "finalCta.sub": "Miễn phí. Mã nguồn mở. Portable.",
      "finalCta.releaseNotes": "Ghi chú phát hành ↗",
      "finalCta.github": "GitHub ↗",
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
      "faq.qFocusWhat": "Focus Mode là gì?",
      "faq.aFocusWhat": "Giữ con trỏ chuột trong vùng hiển thị game hoặc màn hình mục tiêu bằng API Windows chuẩn (<code>ClipCursor</code>), giúp tránh trượt chuột ra ngoài khi chơi ở chế độ cửa sổ.",
      "faq.qFocusToggle": "Cách bật và nhả Focus Mode?",
      "faq.aFocusToggle": "Focus Mode mặc định <strong>tắt</strong>. Chọn chế độ khóa trong tab Play Together hoặc Game khác, nhấn <code>Ctrl+Alt+F</code> để bật/nhả, hoặc nhấn <code>Ctrl+Alt+R</code> để khôi phục khẩn cấp.",
      "faq.qFocusFg": "Vì sao game phải ở tiền cảnh mới khóa được con trỏ?",
      "faq.aFocusFg": "Focus Mode chỉ áp dụng khi cửa sổ game mục tiêu đang được chọn ở tiền cảnh (foreground) và không tự khóa lại nếu bạn chưa bật lại thủ công.",
      "faq.qFocusAltTab": "Khi Alt+Tab hoặc ứng dụng thoát đột ngột thì sao?",
      "faq.aFocusAltTab": "Con trỏ được <strong>tự động nhả ngay</strong> khi bạn <code>Alt+Tab</code>, thu nhỏ hoặc đóng game, kèm Watchdog độc lập tự giải phóng nếu PT ViewScale thoát đột ngột.",
      "faq.qFocusVal": "Focus Mode có hỗ trợ Valorant không?",
      "faq.aFocusVal": "<strong>Không.</strong> Focus Mode chỉ hỗ trợ Play Together và Game khác; tab Valorant chỉ tập trung vào Chọn màn hình và chế độ hiển thị.",
      "faq.qInspWhat": "Game Window Inspector là gì?",
      "faq.aInspWhat": "Cửa sổ chẩn đoán chỉ đọc hiển thị Hình học cửa sổ, Màn hình &amp; DPI, Trạng thái con trỏ, Điều kiện khả dụng của từng tính năng và xuất báo cáo TXT/JSON cục bộ.",
      "faq.qInspMem": "Inspector có đọc bộ nhớ hay can thiệp tiến trình game không?",
      "faq.aInspMem": "<strong>Không.</strong> Inspector chỉ đọc thông tin cửa sổ, màn hình và DPI qua Windows API công khai — không đọc bộ nhớ, không inject DLL và không sửa tệp game.",
      "faq.qInspUpload": "Báo cáo chẩn đoán có tự động tải lên mạng không?",
      "faq.aInspUpload": "<strong>Không.</strong> Tệp TXT/JSON chỉ được lưu cục bộ khi bạn bấm xuất, và tự động ẩn bớt thông tin nhạy cảm trước khi lưu.",
      "faq.groupV16": "AMBIENT DIMMER &amp; LỆNH NHANH",
      "faq.qDimmer": "Ambient Dimmer hoạt động như thế nào?",
      "faq.aDimmer": "Ambient Dimmer (mặc định <strong>tắt</strong>) phủ lớp nền tối Obsidian ngay phía sau cửa sổ game khi bật Wide View hoặc Custom Borderless, hỗ trợ chỉnh độ mờ (<code>10%–95%</code>) và xuyên chuột, tự ẩn khi bạn thu nhỏ game, bật Mini Mode hoặc khôi phục.",
      "faq.qQuickCmd": "Lệnh nhanh (Ctrl+Alt+Space) dùng để làm gì?",
      "faq.aQuickCmd": "Mở thanh tìm kiếm nổi kiểu Spotlight ở bất kỳ đâu để đổi nhanh preset Wide View, preset đã lưu, Mini Mode/Smart Snap, Ambient Dimmer, Focus Mode hoặc Khôi phục khẩn cấp bằng phím <code>1–9</code> hoặc gõ tiếng Việt không dấu; tự động nhả khóa chuột Focus Mode trước khi mở.",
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
      "aria.heroPreviewPresets": "Preview viewport ratio presets",
      "aria.featureStrip": "Core features",
      "aria.showcaseTabs": "PT ViewScale tabs",
      "aria.focusPt": "Focus Play Together tab",
      "aria.focusVal": "Focus Valorant tab",
      "aria.focusCustom": "Focus Custom Game tab",
      "aria.focusInspector": "Focus Game Window Inspector preview",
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
      "hero.badge": "v1.6.2 — IDLE PERFORMANCE & QUICK COMMAND FIX",
      "hero.eyebrow": "EXPAND YOUR VIEW",
      "hero.title1": "Your screen.",
      "hero.title2": "Your rules.",
      "hero.tagline": "More control. More freedom.",
      "hero.subtitle": "Expand your viewport. Pin your game. Choose your display.",
      "hero.download": "Download for Windows",
      "hero.meta": "Open source · Portable · Windows x64",
      "hero.changelog": "Changelog ↗",
      "hero.downloadsSuffix": "downloads",
      "hero.net10Zip": ".NET 10 ZIP ↗",
      "hero.runtime": "Requires .NET 10 Desktop Runtime",
      "hero.cardEngine": "VIEWPORT ENGINE",
      "hero.cardEngineSub": "Ultrawide Borderless",
      "hero.cardHotkey": "QUICK CONTROL",
      "hero.cardHotkeySub": "Toggle Wide View",
      "hero.cardHotkeyMeta": "Instant borderless switch",
      "hero.cardRecovery": "SAFE RECOVERY",
      "hero.cardRec1": "15s Display Rollback",
      "hero.cardRec2": "Independent Watchdog",
      "hero.cardRec3": "Emergency Restore · Ctrl+Alt+R",
      "hero.cardWorkspace": "WORKSPACE",
      "hero.cardWorkspaceMeta": "Per-game viewport & display controls",
      "hero.previewNative": "Native display",
      "hero.previewTarget": "Target frame",
      "hero.previewHeight": "Viewport height",
      "hero.previewDisplay": "Display resolution",
      "hero.previewDisplayVal": "2560 × 1440 (Native)",
      "hero.previewCaption": "Interactive viewport geometry demonstration — window framing ratio, not in-game camera FOV.",
      "strip.wideView": "Wide View",
      "strip.miniMode": "Mini Mode",
      "strip.frameHold": "Frame Hold",
      "strip.focusMode": "Focus Mode",
      "strip.inspector": "Window Inspector",
      "compare.before": "BEFORE · 16:9",
      "compare.afterPrefix": "AFTER · ",
      "compare.val43": "4:3 Stretched",
      "compare.val43After": "AFTER · 4:3 STRETCHED",
      "compare.modeBorderless": "Borderless Viewport",
      "compare.modeStretched": "True Stretched Display Mode",
      "compare.caption": "Drag to compare. Conceptual framing illustration — not an exact in-engine game render.",
      "showcase.lead": "Explore the real PT ViewScale interface.",
      "showcase.title": "Designed for control.",
      "showcase.custom": "Custom Game",
      "showcase.inspector": "Window Inspector",
      "showcase.inspectorSummary": "Game Window Inspector: Window Geometry · Display &amp; DPI · Cursor Status · Feature Eligibility · Local TXT/JSON diagnostics export with privacy redaction.",
      "showcase.hint": "Click center preview to zoom · Press ← → to switch tabs",
      "showcase.altPlaytogether": "PT ViewScale v1.6.1 — Play Together viewport, Ambient Dimmer, Frame Hold, Mini Mode and Focus Mode",
      "showcase.altValorant": "PT ViewScale v1.6.1 — Valorant Monitor Picker and target display mode",
      "showcase.altCustom": "PT ViewScale v1.6.1 — Custom Game window selector, Focus Mode and preview",
      "showcase.altInspector": "PT ViewScale v1.6.1 — Game Window Inspector showing window geometry, DPI, cursor status and feature eligibility",
      "hotkeys.toggle": "Quick toggle",
      "hotkeys.frameHold": "Frame Hold",
      "hotkeys.focusMode": "Focus Mode",
      "hotkeys.quickCommand": "Quick Command",
      "hotkeys.restore": "Instant restore",
      "spec.ultra": "Ultrawide Borderless",
      "spec.stretch": "True Stretched",
      "spec.rollback": "Auto Display Rollback",
      "spec.oss": "Open Source",
      "spec.portable": "Portable",
      "spec.bilingual": "Bilingual Interface",
      "verify.shaTitle": "In-browser SHA-256 verifier",
      "verify.dropTitle": "Click or drop your downloaded ZIP file here",
      "verify.dropSub": "Computed locally via Web Crypto API — never uploaded. SHA-256 only verifies integrity against the reference hash, not software safety.",
      "verify.trust": "Official download sources only: <strong>pt-viewscale.vercel.app</strong> &amp; <strong>GitHub</strong> · Inspect Win32 code: <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/ViewportSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">ViewportSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/FrameHoldSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">FrameHoldSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/FocusMode/FocusModeSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">FocusModeSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/DisplayModeSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">DisplayModeSession.cs</a>",
      "verify.copy": "Copy",
      "verify.copied": "Copied",
      "verify.hashing": "Computing SHA-256 locally...",
      "verify.match": "✓ Matches the published release reference hash",
      "verify.mismatch": "✕ Checksum does not match the published ZIP",
      "verify.noRef": "Computed local SHA-256 — compare manually against SHA256SUMS.txt",
      "verify.unavailable": "Web Crypto API is unavailable in this browser context.",
      "toast.smartscreen": "If Windows SmartScreen appears → click <strong>More info</strong> → <strong>Run anyway</strong>",
      "toast.verify": "Verify SHA-256",
      "qs.title": "Get started in 3 steps.",
      "qs.tag": "3 STEPS",
      "qs.s1Title": "Download &amp; extract",
      "qs.s1Desc": "Download the portable ZIP archive and extract it to any folder.",
      "qs.s2Title": "Open your game",
      "qs.s2Desc": "Launch Play Together, Valorant, or another game, then run <code>PTViewScale.exe</code>.",
      "qs.s3Title": "Choose your mode",
      "qs.s3Desc": "Pick an aspect ratio, Ambient Dimmer, Mini Mode, Frame Hold, Focus Mode, Quick Command (Ctrl+Alt+Space), or your target display.",
      "qs.hotkeysTitle": "Default hotkeys",
      "qs.hotkeysNote": "These are default hotkeys and can be customized in Settings.",
      "compat.title": "Compatibility &amp; Recovery",
      "compat.win": "<strong>Windows x64:</strong> Built for Windows 11 x64; the default ZIP runs portable with no extra runtime required.",
      "compat.windowed": "<strong>Windowed mode:</strong> Mini Mode and Frame Hold require Play Together (Steam) in windowed mode with a valid title bar.",
      "compat.recovery": "<strong>Safe recovery:</strong> Includes Emergency Restore (<code>Ctrl+Alt+R</code>), 15-second display rollback, and an exit watchdog for Frame Hold &amp; Focus Mode.",
      "compat.limits": "<strong>Known limits:</strong> Windows 10 and physical multi-monitor setups are not yet fully verified; no absolute anti-cheat guarantee is claimed.",
      "finalCta.title": "Ready to take control?",
      "finalCta.sub": "Free. Open source. Portable.",
      "finalCta.releaseNotes": "Release notes ↗",
      "finalCta.github": "GitHub ↗",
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
      "faq.qFocusWhat": "What is Focus Mode?",
      "faq.aFocusWhat": "It confines the mouse cursor to the game client area or target monitor using standard Windows APIs (<code>ClipCursor</code>), preventing accidental clicks outside windowed games.",
      "faq.qFocusToggle": "How do I activate and release Focus Mode?",
      "faq.aFocusToggle": "Focus Mode is <strong>off by default</strong>. Choose a confinement mode in Play Together or Custom Game, press <code>Ctrl+Alt+F</code> to toggle, or press <code>Ctrl+Alt+R</code> for Emergency Restore.",
      "faq.qFocusFg": "Why must the game be in the foreground?",
      "faq.aFocusFg": "Focus Mode only confines the cursor while the target game window is active in the foreground, and it never auto-relocks without manual activation.",
      "faq.qFocusAltTab": "What happens on Alt+Tab or unexpected exit?",
      "faq.aFocusAltTab": "Confinement <strong>releases immediately</strong> when you <code>Alt+Tab</code>, minimize, or close the game, backed by an independent watchdog if PT ViewScale exits unexpectedly.",
      "faq.qFocusVal": "Does Focus Mode support Valorant?",
      "faq.aFocusVal": "<strong>No.</strong> Focus Mode is only available for Play Together and Custom Game; the Valorant tab focuses strictly on Monitor Picker and display modes.",
      "faq.qInspWhat": "What is Game Window Inspector?",
      "faq.aInspWhat": "A read-only diagnostic window showing Window Geometry, Display &amp; DPI, Cursor Status, Feature Eligibility, and local TXT/JSON diagnostics export.",
      "faq.qInspMem": "Does Inspector read game memory or inject into processes?",
      "faq.aInspMem": "<strong>No.</strong> Inspector only queries public Windows window, display, and DPI APIs — no memory reading, no DLL injection, and no game file edits.",
      "faq.qInspUpload": "Are diagnostics uploaded automatically?",
      "faq.aInspUpload": "<strong>No.</strong> TXT/JSON reports are saved locally only when you export them, with automatic privacy redaction applied before writing.",
      "faq.groupV16": "AMBIENT DIMMER &amp; QUICK COMMAND",
      "faq.qDimmer": "How does Ambient Dimmer work?",
      "faq.aDimmer": "Ambient Dimmer (<strong>off by default</strong>) places a dark Obsidian backdrop immediately behind your game window during Wide View or Custom Borderless, with adjustable opacity (<code>10%–95%</code>) and click-through, and hides automatically on minimize, Mini Mode, or restore.",
      "faq.qQuickCmd": "What is Quick Command Switcher (Ctrl+Alt+Space)?",
      "faq.aQuickCmd": "A Spotlight-style floating palette accessible anywhere to switch Wide View or saved presets, Mini Mode/Smart Snap, Ambient Dimmer, Focus Mode, or Emergency Restore via <code>1–9</code> keys or fuzzy search; automatically releases Focus Mode cursor confinement before opening.",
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
    custom: "showcase.altCustom",
    inspector: "showcase.altInspector"
  };

  let currentLang = resolveInitialLang();
  let currentRelease = { ...FALLBACK_RELEASE };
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
    const modeChip = document.getElementById("compare-mode-chip");
    const preset = COMPARE_PRESETS[activeComparePreset];
    if (!afterLabel || !preset) return;
    afterLabel.textContent = preset.ratio
      ? `${I18N[currentLang]["compare.afterPrefix"]}${preset.ratio}`
      : I18N[currentLang]["compare.val43After"];
    if (modeChip) {
      modeChip.textContent = preset.stretched
        ? I18N[currentLang]["compare.modeStretched"]
        : I18N[currentLang]["compare.modeBorderless"];
      modeChip.classList.toggle("is-stretched", preset.stretched);
    }
  }

  function syncShowcaseMedia(lang) {
    const suffix = lang === "vi" ? "-vi" : "";
    const dict = I18N[lang];
    document.querySelectorAll("source[data-shot]").forEach((source) => {
      source.setAttribute("srcset", `./assets/app-${source.dataset.shot}${suffix}.webp?v=1.6.1`);
    });
    document.querySelectorAll("img[data-shot]").forEach((img) => {
      const shot = img.dataset.shot;
      img.setAttribute("src", `./assets/app-${shot}${suffix}.png?v=1.6.1`);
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
    renderHashResult();
    window.PTVWorkspace?.applyLang?.(lang);
    document.dispatchEvent(new CustomEvent("ptv:langchange", { detail: { lang } }));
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

    const updateSplit = () => {
      stage.style.setProperty("--split", `${range.value}%`);
    };
    range.addEventListener("input", updateSplit);

    const knob = stage.querySelector(".compare-knob");
    let dragPointer;
    const startDrag = (event) => {
      if (event.button !== 0 || !event.isPrimary) return;
      dragPointer = event.pointerId;
      stage.setAttribute("data-compare-dragging", "");
    };
    const endDrag = () => {
      dragPointer = undefined;
      stage.removeAttribute("data-compare-dragging");
    };
    range.addEventListener("pointerdown", startDrag);
    knob?.addEventListener("pointerdown", (event) => {
      startDrag(event);
      if (dragPointer !== event.pointerId) return;
      range.focus({ preventScroll: true });
      knob.setPointerCapture(event.pointerId);
    });
    knob?.addEventListener("pointermove", (event) => {
      if (dragPointer !== event.pointerId || !knob.hasPointerCapture(event.pointerId)) return;
      const { left, width } = stage.getBoundingClientRect();
      range.value = Math.round(100 * (event.clientX - left) / width);
      updateSplit();
    });
    for (const type of ["pointerup", "pointercancel", "lostpointercapture"]) {
      window.addEventListener(type, (event) => {
        if (event.pointerId === dragPointer) endDrag();
      }, true);
    }
    window.addEventListener("blur", endDrag);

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

    const setActive = (idx, syncHash = false) => {
      const n = cards.length;
      activeIdx = ((idx % n) + n) % n;
      const prev = (activeIdx - 1 + n) % n;
      const next = (activeIdx + 1) % n;
      cards.forEach((c, i) => {
        const focused = i === activeIdx;
        const isPrev = i === prev;
        const isNext = i === next;
        c.classList.toggle("is-focused", focused);
        c.classList.toggle("is-prev", isPrev);
        c.classList.toggle("is-next", isNext);
        c.tabIndex = (focused || isPrev || isNext) ? 0 : -1;
        c.setAttribute("aria-hidden", String(!focused && !isPrev && !isNext));
      });
      tabs.forEach((t, i) => {
        const active = i === activeIdx;
        t.classList.toggle("is-active", active);
        t.setAttribute("aria-selected", String(active));
      });
      if (syncHash) {
        if (activeIdx === 3 && location.hash !== "#window-inspector") {
          history.pushState(null, "", "#window-inspector");
        } else if (activeIdx !== 3 && location.hash === "#window-inspector") {
          history.replaceState(null, "", "#showcase");
        }
      }
      if (dialog && dialog.open) syncLightbox();
    };

    cards.forEach((card, i) => {
      const img = card.querySelector("img");
      if (img) {
        img.addEventListener("error", () => {
          const src = img.getAttribute("src") || "";
          if (src.endsWith(".webp")) {
            img.src = src.replace(/\.webp$/, ".png");
          } else {
            card.classList.add("is-img-error");
          }
        });
        img.addEventListener("load", () => card.classList.remove("is-img-error"));
      }
      card.addEventListener("click", () => {
        if (i === activeIdx && dialog && typeof dialog.showModal === "function") {
          syncLightbox();
          dialog.showModal();
        } else {
          setActive(i, true);
        }
      });
    });
    tabs.forEach((tab, i) => tab.addEventListener("click", () => setActive(i, true)));

    // Keyboard navigation (← / →) inside showcase or open lightbox
    document.addEventListener("keydown", (e) => {
      if (e.key !== "ArrowLeft" && e.key !== "ArrowRight") return;
      const inShowcase = section && section.contains(document.activeElement);
      const inDialog = dialog && dialog.open;
      if (!inShowcase && !inDialog) return;
      e.preventDefault();
      setActive(activeIdx + (e.key === "ArrowRight" ? 1 : -1), true);
    });

    // Touch swipe on mobile
    if (stage) {
      let startX = 0;
      stage.addEventListener("touchstart", (e) => { startX = e.touches[0].clientX; }, { passive: true });
      stage.addEventListener("touchend", (e) => {
        const dx = e.changedTouches[0].clientX - startX;
        if (Math.abs(dx) > 40) setActive(activeIdx + (dx < 0 ? 1 : -1), true);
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
    window.PTVShowcase = { setActive };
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

  function wireSmartNavbar() {
    const navWrap = document.querySelector(".nav-wrap");
    if (!navWrap) return;
    const lightbox = document.getElementById("lightbox");
    const TOP_ZONE = 72;
    const HIDE_AFTER = 96;
    const DOWN_THRESHOLD = 24;
    const UP_THRESHOLD = 16;

    let lastY = Math.max(0, window.scrollY);
    let deltaAcc = 0;
    let lastDir = 0;
    let hidden = false;
    let lockUntil = 0;
    let ticking = false;

    const setHidden = (next) => {
      if (hidden === next) return;
      hidden = next;
      navWrap.classList.toggle("is-nav-hidden", hidden);
      navWrap.setAttribute("aria-hidden", String(hidden));
    };

    const lockReveal = (ms = 750) => {
      lockUntil = performance.now() + ms;
      deltaAcc = 0;
      lastDir = 0;
      setHidden(false);
    };

    const isInteracting = () =>
      navWrap.matches(":hover, :focus-within") || Boolean(lightbox?.open);

    const update = () => {
      ticking = false;
      const y = Math.max(0, window.scrollY);
      const dy = y - lastY;
      lastY = y;

      if (y <= TOP_ZONE || isInteracting() || performance.now() < lockUntil) {
        deltaAcc = 0;
        lastDir = 0;
        setHidden(false);
        return;
      }

      if (Math.abs(dy) < 3) return;
      const dir = dy > 0 ? 1 : -1;
      if (dir !== lastDir) {
        deltaAcc = 0;
        lastDir = dir;
      }
      deltaAcc += Math.abs(dy);

      if (dir === 1 && y > HIDE_AFTER && deltaAcc >= DOWN_THRESHOLD) {
        setHidden(true);
        deltaAcc = 0;
      } else if (dir === -1 && deltaAcc >= UP_THRESHOLD) {
        setHidden(false);
        deltaAcc = 0;
      }
    };

    window.addEventListener("scroll", () => {
      if (ticking) return;
      ticking = true;
      requestAnimationFrame(update);
    }, { passive: true });

    navWrap.addEventListener("focusin", () => lockReveal(400));

    // Keep navbar stable during in-page anchor navigation so scroll handler never fights anchor jumps
    document.addEventListener("click", (event) => {
      const anchor = event.target.closest('a[href^="#"]');
      if (!anchor) return;
      const href = anchor.getAttribute("href");
      if (href && href.length > 1) lockReveal(750);
    });

    window.PTVNav = { lockReveal, isHidden: () => hidden };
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
    const nodes = document.querySelectorAll(".reveal:not(#final-cta)");
    if (!("IntersectionObserver" in window) || window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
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
      { threshold: 0.01, rootMargin: "240px 0px" }
    );
    nodes.forEach((n) => io.observe(n));
  }

  function wireHeroPreview() {
    const root = document.getElementById("hero-preview");
    const frame = document.getElementById("hp-viewport-frame");
    const cornerRatio = document.getElementById("hp-corner-ratio");
    const frameTag = document.getElementById("hp-frame-tag");
    const targetRes = document.getElementById("hp-target-res");
    const heightPct = document.getElementById("hp-height-pct");
    if (!root || !frame) return;

    const presets = {
      "16:9": { res: "2560 × 1440", pct: "100%", h: 100 },
      "32:9": { res: "2560 × 720", pct: "50%", h: 50 },
      "64:9": { res: "2560 × 360", pct: "25%", h: 25 },
      "16:3": { res: "2560 × 480", pct: "33%", h: 33.333 }
    };

    const buttons = [...root.querySelectorAll("[data-hp-ratio]")];
    const apply = (key) => {
      const p = presets[key];
      if (!p) return;
      root.dataset.ratio = key;
      frame.style.height = `${p.h}%`;
      if (cornerRatio) cornerRatio.textContent = key;
      if (frameTag) frameTag.textContent = `${key} · ${p.res}`;
      if (targetRes) targetRes.textContent = p.res;
      if (heightPct) heightPct.textContent = p.pct;
      buttons.forEach((btn) => {
        const active = btn.dataset.hpRatio === key;
        btn.classList.toggle("is-active", active);
        btn.setAttribute("aria-selected", String(active));
      });
    };

    buttons.forEach((btn) => btn.addEventListener("click", () => apply(btn.dataset.hpRatio)));
    apply("32:9");
  }

  function wireHeroMotion() {
    const hero = document.getElementById("hero-section");
    if (!hero) return;
    if ("IntersectionObserver" in window) {
      const io = new IntersectionObserver((entries) => {
        entries.forEach((e) => hero.classList.toggle("is-offscreen", !e.isIntersecting));
      }, { threshold: 0.01 });
      io.observe(hero);
    }
    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    let ticking = false;
    const onScroll = () => {
      if (ticking || hero.classList.contains("is-offscreen")) return;
      ticking = true;
      requestAnimationFrame(() => {
        const y = Math.min(28, Math.max(0, window.scrollY * 0.06));
        hero.style.setProperty("--hero-parallax", `${y.toFixed(1)}px`);
        ticking = false;
      });
    };
    window.addEventListener("scroll", onScroll, { passive: true });
  }

  function wireFeatureStrip() {
    const inspectorLink = document.querySelector('[data-strip-target="window-inspector"]');
    const jumpInspector = (e, { push = false, scroll = true } = {}) => {
      const showcase = document.getElementById("showcase");
      if (!showcase) return;
      if (e) e.preventDefault();
      window.PTVShowcase?.setActive(3, false);
      if (push && location.hash !== "#window-inspector") {
        history.pushState(null, "", "#window-inspector");
      }
      if (scroll) {
        window.PTVNav?.lockReveal(750);
        const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        showcase.scrollIntoView({ behavior: reduced ? "instant" : "smooth", block: "start" });
      }
    };
    inspectorLink?.addEventListener("click", (e) => jumpInspector(e, { push: true, scroll: true }));
    const syncFromLocation = () => {
      if (location.hash === "#window-inspector") jumpInspector(null, { push: false, scroll: true });
    };
    window.addEventListener("hashchange", syncFromLocation);
    window.addEventListener("popstate", () => {
      if (location.hash === "#window-inspector") jumpInspector(null, { push: false, scroll: false });
    });
    if (location.hash === "#window-inspector") jumpInspector(null, { push: false, scroll: true });
  }

  document.querySelectorAll(".lang-btn").forEach((btn) => {
    btn.addEventListener("click", () => applyLanguage(btn.getAttribute("data-lang")));
  });

  wireHeroPreview();
  wireHeroMotion();
  wireCompareSlider();
  wireFannedShowcase();
  wireFeatureStrip();
  wireDownloadToast();
  wireSmartNavbar();
  wireHashDropzone();
  wireCopyButtons();
  wireReveal();
  applyLanguage(currentLang);
  hydrateRelease();
})();
