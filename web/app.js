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
      "nav.skip": "Bỏ qua tới nội dung",
      "nav.compare": "So sánh",
      "nav.features": "Tính năng",
      "nav.app": "Giao diện",
      "nav.specs": "Thông số",
      "nav.verify": "Xác minh",
      "nav.download": "Tải xuống",
      "hero.badge": "MỚI TRONG v1.4.0 — THE WORKSPACE UPDATE",
      "hero.subtitle": "Mở rộng khung hình. Ghim cửa sổ game. Chọn màn hình chơi.",
      "mini.title": "Thu nhỏ cửa sổ. Tương tác trực tiếp.",
      "mini.desc": "Thu nhỏ và ghim chính cửa sổ Play Together bên trên ứng dụng khác. Dùng chuột và bàn phím trực tiếp khi cửa sổ game có tiêu điểm.",
      "mini.hotkey": "Bật hoặc khôi phục cửa sổ gốc",
      "mini.otherApp": "Ứng dụng khác",
      "mini.pinned": "Đã ghim",
      "mini.small": "Nhỏ",
      "mini.medium": "Vừa",
      "mini.large": "Lớn",
      "mini.restore": "Khôi phục",
      "mini.caption": "Interactive Feature Preview — minh họa cửa sổ thường, ghim và khôi phục.",
      "monitor.title": "Chơi đúng màn hình bạn chọn.",
      "monitor.desc": "Tự nhận diện màn hình đang chạy Valorant hoặc chọn thủ công, rồi chọn độ phân giải và tần số quét cho màn hình đó.",
      "monitor.one": "Màn hình chơi game",
      "monitor.two": "Màn hình phụ",
      "monitor.target": "Chế độ mục tiêu:",
      "monitor.caption": "Mô phỏng giao diện. Màn hình còn lại giữ nguyên trong minh họa; áp dụng độc lập chỉ khả dụng với cấu hình màn hình được hỗ trợ.",
      "spec.workspace": "Cài đặt linh hoạt",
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
      "hero.download": "Tải xuống cho Windows",
      "hero.downloadsSuffix": "lượt tải",
      "hero.runtime": "yêu cầu .NET 10 Desktop Runtime",
      "compare.caption": "Kéo thanh trượt để so sánh. Minh họa bố cục, không phải kết quả render game thực tế.",
      "fh.slogan": "Giữ khung hình. Tiếp tục chỉ với một phím.",
      "fh.keyPrompt": "Nhấn phím <code>`</code> (dưới Esc) để giữ hoặc tiếp tục.",
      "fh.clickHint": "Bấm vào phím, cửa sổ bên phải hoặc nhấn ` trên bàn phím",
      "fh.hl1Title": "One-key Control",
      "fh.hl1Desc": "Giữ và tiếp tục bằng phím tắt tùy chỉnh.",
      "fh.hl2Title": "Automatic Release",
      "fh.hl2Desc": "Tự nhả khi chuyển ứng dụng, thu nhỏ hoặc đóng game.",
      "fh.hl3Title": "Independent Recovery",
      "fh.hl3Desc": "Watchdog độc lập và Khôi phục khẩn cấp (<code>Ctrl+Alt+R</code>).",
      "fh.scopeNote": "Mặc định tắt. Chỉ khả dụng trên <strong>Play Together (Steam)</strong> ở chế độ cửa sổ có thanh tiêu đề hợp lệ.",
      "fh.cardTitle": "Frame Hold",
      "fh.colHotkey": "PHÍM TẮT",
      "fh.colStatus": "TRẠNG THÁI",
      "fh.colRestore": "KHÔI PHỤC KHẨN CẤP",
      "fh.statusReady": "Sẵn sàng",
      "fh.statusHolding": "Đang giữ",
      "fh.demoCaption": "Interactive Feature Preview — minh họa cơ chế giữ/nhả cục bộ, không ghi hình từ game thực tế.",
      "showcase.title": "One tool. Three possibilities.",
      "showcase.custom": "Game khác",
      "showcase.hint": "Bấm ảnh giữa để phóng to · Dùng phím ← → để chuyển tab",
      "hotkeys.toggle": "Bật/Tắt nhanh",
      "hotkeys.frameHold": "Giữ khung hình",
      "hotkeys.restore": "Khôi phục gốc",
      "spec.ultra": "Ultrawide Borderless",
      "spec.stretch": "True Stretched",
      "spec.custom": "Custom Profiles",
      "spec.oss": "Open source · Native API",
      "spec.rollback": "Tự hoàn tác màn hình",
      "spec.free": "Miễn phí & Portable",
      "spec.frameHold": "Frame Hold · Một phím giữ/nhả",
      "spec.watchdog": "Watchdog độc lập & Tự nhả an toàn",
      "spec.adaptive": "Tự căn bố cục theo DPI & màn hình",
      "verify.shaTitle": "Xác minh SHA-256 trên trình duyệt",
      "verify.dropTitle": "Chọn hoặc kéo thả tệp ZIP vừa tải để kiểm tra",
      "verify.dropSub": "Tính bằng Web Crypto API ngay trên máy bạn — không upload lên server. SHA-256 chỉ xác minh tệp khớp với mã băm tham chiếu, không tự chứng minh phần mềm an toàn.",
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
      "faq.title": "Hướng dẫn nhanh & FAQ",
      "faq.q0": "Cách dùng nhanh trong 3 bước?",
      "faq.a0": "<strong>Viewport:</strong> 1. Giải nén ZIP · 2. Mở game &amp; chạy <code>PTViewScale.exe</code> · 3. Chọn tỷ lệ hoặc nhấn <code>Ctrl+Alt+Z</code>.<br /><strong>Frame Hold:</strong> 1. Mở Play Together Steam ở chế độ cửa sổ · 2. Bật <strong>Frame Hold</strong> · 3. Nhấn <code>`</code> để giữ hoặc tiếp tục khung hình.",
      "faq.qFhWhat": "Frame Hold là gì? Có tạm dừng máy chủ game không?",
      "faq.aFhWhat": "Frame Hold giúp bạn giữ và tiếp tục khung hình cục bộ của cửa sổ Play Together (Steam) chỉ với một phím tắt. Tính năng này <strong>không</strong> tạm dừng máy chủ game và không can thiệp dữ liệu hay bộ nhớ game.",
      "faq.qFhAvail": "Cách bật Frame Hold? Vì sao có lúc hiển thị Không khả dụng?",
      "faq.aFhAvail": "Frame Hold mặc định <strong>tắt</strong> — bật công tắc ngay trong thẻ Frame Hold ở tab Play Together hoặc trong <strong>Cài đặt → Phím tắt</strong>. Trạng thái sẽ là <em>Không khả dụng</em> nếu Play Together Steam chưa mở, hoặc game đang ở chế độ Fullscreen / Borderless không có thanh tiêu đề hợp lệ.",
      "faq.qFhKeys": "Có đổi phím tắt được không? Khi Alt+Tab hoặc cần khôi phục khẩn cấp thì sao?",
      "faq.aFhKeys": "Bạn có thể đổi phím tắt bất kỳ lúc nào trong <strong>Cài đặt → Phím tắt</strong> (mặc định là phím <code>`</code> dưới <code>Esc</code>). Khi bạn <code>Alt+Tab</code>, thu nhỏ hoặc đóng game, Frame Hold sẽ <strong>tự động nhả</strong>. Luôn có thể nhấn <code>Ctrl+Alt+R</code> để khôi phục khẩn cấp, kèm Watchdog độc lập tự nhả nếu app thoát đột ngột.",
      "faq.q1": "Tại sao Windows SmartScreen hiện cảnh báo?",
      "faq.a1": "Ứng dụng mã nguồn mở chưa có chứng chỉ ký số thương mại. Chỉ tiếp tục (<strong>More info</strong> → <strong>Run anyway</strong>) nếu bạn tải trực tiếp từ GitHub Releases chính thức, đã đối chiếu SHA-256 khớp với <code>SHA256SUMS.txt</code> và tin tưởng mã nguồn.",
      "faq.q2": "Cơ chế hoạt động với Anti-cheat?",
      "faq.a2": "Chỉ dùng Windows API chuẩn (<code>SetWindowPos</code>, <code>ChangeDisplaySettingsEx</code>) — không inject DLL, không đọc bộ nhớ hay sửa tệp game. Quyết định kiểm duyệt vẫn thuộc về nhà phát hành từng game."
    },
    en: {
      "nav.skip": "Skip to main content",
      "nav.compare": "Compare",
      "nav.features": "Features",
      "nav.app": "Interface",
      "nav.specs": "Specs",
      "nav.verify": "Verify",
      "nav.download": "Download",
      "hero.badge": "NEW IN v1.4.0 — THE WORKSPACE UPDATE",
      "hero.subtitle": "Expand your viewport. Pin your game. Choose your display.",
      "mini.title": "Mini Mode. Real game. Full interaction.",
      "mini.desc": "Resize the original Play Together window and pin it above another app. Use your mouse and keyboard directly when the game window has focus.",
      "mini.hotkey": "Toggle Mini Mode or restore the original window",
      "mini.otherApp": "Another app",
      "mini.pinned": "Pinned",
      "mini.small": "Small",
      "mini.medium": "Medium",
      "mini.large": "Large",
      "mini.restore": "Restore",
      "mini.caption": "Interactive Feature Preview — switch from the normal window to Mini Mode and back.",
      "monitor.title": "Your game. Your display.",
      "monitor.desc": "Automatically detect the Valorant display or select it manually, then choose the resolution and refresh rate for that display.",
      "monitor.one": "Gaming Display",
      "monitor.two": "Secondary Display",
      "monitor.target": "Target mode:",
      "monitor.caption": "Interface simulation. The other display stays unchanged in this demo; independent mode changes require a supported display configuration.",
      "spec.workspace": "Responsive Settings",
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
      "hero.download": "Download for Windows",
      "hero.downloadsSuffix": "downloads",
      "hero.runtime": "requires .NET 10 Desktop Runtime",
      "compare.caption": "Drag to compare. Conceptual framing illustration — not an exact in-engine game render.",
      "fh.slogan": "Hold your view. Resume with a single key.",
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
      "fh.demoCaption": "Interactive Feature Preview — conceptual local hold/resume demo, not live game footage.",
      "showcase.title": "One tool. Three possibilities.",
      "showcase.custom": "Custom Game",
      "showcase.hint": "Click center preview to zoom · Press ← → to switch tabs",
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
      "spec.watchdog": "Independent Watchdog & Auto-Release",
      "spec.adaptive": "Adaptive Startup Layout",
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
      "faq.title": "Quick Start & FAQ",
      "faq.q0": "How to use in 3 steps?",
      "faq.a0": "<strong>Viewport:</strong> 1. Extract ZIP · 2. Open your game &amp; run <code>PTViewScale.exe</code> · 3. Pick a ratio or press <code>Ctrl+Alt+Z</code>.<br /><strong>Frame Hold:</strong> 1. Open Play Together Steam in windowed mode · 2. Enable <strong>Frame Hold</strong> · 3. Press <code>`</code> to hold or resume.",
      "faq.qFhWhat": "What is Frame Hold? Does it pause the game server?",
      "faq.aFhWhat": "Frame Hold lets you hold and resume the local Play Together (Steam) window view with a single hotkey. It does <strong>not</strong> pause the game server and never modifies game memory or files.",
      "faq.qFhAvail": "How do I enable Frame Hold? Why can it show Unavailable?",
      "faq.aFhAvail": "Frame Hold is <strong>off by default</strong> — toggle it on in the Play Together tab's Frame Hold card or in <strong>Settings → Hotkeys</strong>. It shows <em>Unavailable</em> when Play Together Steam is not running, or when the game is in Fullscreen / Borderless mode without a standard title bar.",
      "faq.qFhKeys": "Can I change the hotkey? What happens on Alt+Tab or Emergency Restore?",
      "faq.aFhKeys": "You can customize the hotkey anytime in <strong>Settings → Hotkeys</strong> (default is <code>`</code> below <code>Esc</code>). Switching apps (<code>Alt+Tab</code>), minimizing, or closing the game triggers <strong>Automatic Release</strong>. <code>Ctrl+Alt+R</code> always restores immediately, backed by an independent watchdog.",
      "faq.q1": "Why does Windows SmartScreen warn on launch?",
      "faq.a1": "This open-source build has no commercial code-signing certificate. Only proceed (<strong>More info</strong> → <strong>Run anyway</strong>) if you downloaded directly from official GitHub Releases, verified the SHA-256 against <code>SHA256SUMS.txt</code>, and trust the source code.",
      "faq.q2": "How does it behave with Anti-cheat?",
      "faq.a2": "Uses standard Windows APIs only (<code>SetWindowPos</code>, <code>ChangeDisplaySettingsEx</code>) — no DLL injection, memory access, or game file edits. Enforcement policies always rest with each publisher."
    }
  };

  const COMPARE_PRESETS = {
    pt32: { label: "AFTER · 32:9", pill: "32:9 · 2560×720", heightPct: 50, stretched: false },
    pt64: { label: "AFTER · 64:9", pill: "64:9 · 2560×360", heightPct: 25, stretched: false },
    pt163: { label: "AFTER · 16:3", pill: "16:3 · 2560×480", heightPct: 33.333, stretched: false },
    val43: { label: "AFTER · 4:3 STRETCHED", pill: "4:3 → 16:9 · 1600×1200", heightPct: 100, stretched: true }
  };

  let currentLang = resolveInitialLang();
  let currentRelease = { ...FALLBACK_RELEASE };
  let isFrameHolding = false;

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

  function applyLanguage(lang) {
    currentLang = lang;
    document.documentElement.lang = lang;
    try { localStorage.setItem("ptv_lang", lang); } catch (_) {}

    const dict = I18N[lang];
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      const key = el.getAttribute("data-i18n");
      if (dict[key]) el.innerHTML = dict[key];
    });

    document.querySelectorAll(".lang-btn").forEach((btn) => {
      const active = btn.getAttribute("data-lang") === lang;
      btn.classList.toggle("is-active", active);
      btn.setAttribute("aria-pressed", String(active));
    });

    renderDownloadsCount();
    syncFrameHoldPreview();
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
        const preset = COMPARE_PRESETS[tab.getAttribute("data-preset")];
        if (!preset) return;
        viewport.style.height = `${preset.heightPct}%`;
        stage.classList.toggle("is-stretched", preset.stretched);
        if (afterLabel) afterLabel.textContent = preset.label;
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
    const hero = document.getElementById("hero-section");
    const bar = document.getElementById("float-bar");
    if (!hero || !bar || !("IntersectionObserver" in window)) return;
    const io = new IntersectionObserver(
      (entries) => {
        const pastHero = !entries[0].isIntersecting;
        document.body.classList.toggle("is-scrolled", pastHero);
        bar.setAttribute("aria-hidden", String(!pastHero));
        bar.inert = !pastHero;
      },
      { threshold: 0.1 }
    );
    io.observe(hero);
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

      out.className = `hash-result ${matched ? "is-match" : (hasRef ? "is-mismatch" : "")}`;
      out.innerHTML = "";
      const title = document.createElement("strong");
      title.textContent = hasRef
        ? (matched ? I18N[currentLang]["verify.match"] : I18N[currentLang]["verify.mismatch"])
        : I18N[currentLang]["verify.noRef"];
      const code = document.createElement("code");
      code.className = "mono";
      code.textContent = `${file.name}: ${hex}`;
      out.append(title, code);
    } catch (_) {
      out.className = "hash-result is-mismatch";
      out.textContent = I18N[currentLang]["verify.unavailable"];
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
