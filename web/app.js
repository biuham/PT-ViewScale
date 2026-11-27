(() => {
  "use strict";

  const REPO = "biuham/PT-ViewScale";
  const FALLBACK_RELEASE = {
    version: "v1.1.0",
    file: "PTViewScale-v1.1.0-win-x64.zip",
    sizeBytes: 69401510,
    date: "2026-11-27",
    downloads: 0,
    downloadUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.1.0/PTViewScale-v1.1.0-win-x64.zip",
    sumsUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.1.0/SHA256SUMS.txt",
    sha256: "775ae9e0d4ca762ce6e80111d85e1a9801ead1336219498b734f27b9b4cfd710"
  };

  const APP_SHOTS = {
    playtogether: { src: "./assets/app-playtogether.png", w: 442, h: 757 },
    valorant: { src: "./assets/app-valorant.png", w: 442, h: 800 },
    custom: { src: "./assets/app-custom.png", w: 442, h: 778 }
  };

  const I18N = {
    vi: {
      "nav.preview": "Khung hình",
      "nav.app": "Giao diện",
      "nav.features": "Tính năng",
      "nav.guide": "Hướng dẫn",
      "nav.verify": "Xác minh",
      "nav.download": "Tải xuống",
      "hero.badge": "Open source · Windows 10/11 x64",
      "hero.title1": "Your screen.",
      "hero.title2": "Your rules.",
      "hero.subtitle": "Mở rộng khung hình Play Together, bật True Stretched cho Valorant và tùy chỉnh tỷ lệ cho mọi tựa game Windows — gọn nhẹ, không cài đặt.",
      "hero.download": "Tải xuống cho Windows",
      "hero.shaLink": "Xác minh SHA-256",
      "hero.downloadsSuffix": "lượt tải",
      "preview.eyebrow": "INTERACTIVE EXPERIENCE",
      "preview.title": "Trải nghiệm sự khác biệt khung hình",
      "preview.visual": "Visual Mode",
      "preview.technical": "Technical Mode",
      "preview.disclaimer": "Minh họa trực quan nguyên lý cắt khung & kéo giãn — không mô phỏng chính xác engine render hay thay đổi FOV bên trong từng game.",
      "metric.target": "Chế độ",
      "metric.resolution": "Khung hình mục tiêu",
      "metric.desktop": "Màn hình gốc",
      "metric.method": "Cơ chế hoạt động",
      "showcase.eyebrow": "REAL APPLICATION",
      "showcase.title": "Giao diện thực tế — gọn gàng, bật là chạy.",
      "appTab.pt.title": "Tab 1 · Play Together",
      "appTab.pt.desc": "Chọn nhanh 64:9, 16:3, 32:9 hoặc lưu tối đa 5 profile riêng đồng bộ lên System Tray.",
      "appTab.val.title": "Tab 2 · Valorant",
      "appTab.val.desc": "Quét đa màn hình, chọn độ phân giải 4:3/5:4 với tần số quét cao nhất, tự hoàn tác khi thoát game.",
      "appTab.custom.title": "Tab 3 · Game khác",
      "appTab.custom.desc": "Quét cửa sổ game đang mở, cảnh báo quyền Admin/UIPI trực tiếp và chọn Borderless hoặc đổi độ phân giải.",
      "hotkeys.eyebrow": "GLOBAL HOTKEYS",
      "hotkeys.toggle": "Bật / Tắt nhanh theo tab đang chọn",
      "hotkeys.restore": "Khôi phục ngay lập tức về màn hình gốc",
      "features.eyebrow": "CAPABILITIES",
      "features.title": "Một công cụ. Nhiều cách trải nghiệm.",
      "feat1.title": "Play Together Ultrawide",
      "feat1.desc": "Mở rộng tầm nhìn với các tỷ lệ 32:9, 16:3 và 64:9 ở chế độ không viền, giữ nguyên độ phân giải gốc của màn hình và lưu tối đa 5 profile yêu thích.",
      "feat2.title": "Valorant True Stretched",
      "feat2.desc": "Chuyển độ phân giải an toàn kèm đếm ngược 15 giây xác nhận và trợ lý cấu hình GPU Scaling cho NVIDIA, AMD, Intel.",
      "feat3.title": "Custom Game Profiles",
      "feat3.desc": "Tự thiết lập kích thước theo nhu cầu cho bất kỳ cửa sổ game Windows nào, với cảnh báo quyền Admin/UIPI theo thời gian thực.",
      "g1.title": "Native Windows API",
      "g1.desc": "Chỉ sử dụng API cửa sổ & hiển thị tiêu chuẩn của Windows — không inject DLL, không đọc bộ nhớ hay chỉnh sửa tệp game.",
      "g2.title": "Automatic Recovery",
      "g2.desc": "Tiến trình Watchdog độc lập tự động khôi phục độ phân giải và khung cửa sổ gốc khi bạn thoát game hoặc gặp sự cố đột ngột.",
      "guide.eyebrow": "QUICK START",
      "guide.title": "Bắt đầu trong 3 bước đơn giản.",
      "guide.s1.title": "Tải & giải nén",
      "guide.s1.desc": "Tải tệp ZIP bản Portable và giải nén ra một thư mục bất kỳ. Không cần cài đặt hay cấp quyền hệ thống.",
      "guide.s2.title": "Mở game & chọn tỷ lệ",
      "guide.s2.desc": "Chạy PTViewScale.exe, chọn tab tương ứng (Play Together, Valorant hoặc Game khác) và chọn tỷ lệ mong muốn.",
      "guide.s3.title": "Bật nhanh bằng phím tắt",
      "guide.s3.desc": "Bấm nút Áp dụng hoặc nhấn Ctrl+Alt+Z để bật/tắt ngay trong game. Mọi thiết lập tự khôi phục khi bạn thoát.",
      "verify.eyebrow": "TRUST & VERIFICATION",
      "verify.title": "Xác minh tệp tải về ngay trên trình duyệt.",
      "verify.shaTitle": "Kiểm tra SHA-256 cục bộ",
      "verify.dropTitle": "Chọn hoặc kéo thả tệp ZIP vừa tải để kiểm tra",
      "verify.dropSub": "Tính bằng Web Crypto API ngay trên máy bạn — tệp không rời khỏi trình duyệt.",
      "verify.officialHash": "Mã SHA-256 chính thức:",
      "verify.psLabel": "Hoặc xác minh bằng PowerShell:",
      "verify.copy": "Sao chép",
      "verify.copied": "Đã chép",
      "verify.hashing": "Đang tính mã băm SHA-256 cục bộ...",
      "verify.match": "✓ Khớp hoàn toàn với bản phát hành chính thức",
      "verify.mismatch": "✕ Mã băm không khớp với bản phát hành mới nhất",
      "faq.title": "Câu hỏi thường gặp & Cập nhật",
      "faq.q1": "Tại sao Windows SmartScreen hiện cảnh báo khi mở lần đầu?",
      "faq.a1": "PT ViewScale là phần mềm mã nguồn mở miễn phí, chưa đăng ký chứng chỉ ký số thương mại (EV Code Signing). Bạn hãy kiểm tra khớp mã SHA-256 ở cột bên trái, sau đó trên hộp thoại SmartScreen chọn <strong>More info</strong> → <strong>Run anyway</strong>.",
      "faq.q2": "Cơ chế hoạt động với game và Anti-cheat như thế nào?",
      "faq.a2": "Phần mềm chỉ gọi các Windows Display & Window API tiêu chuẩn (<code>SetWindowPos</code>, <code>ChangeDisplaySettingsEx</code>) — không inject DLL, không đọc/ghi bộ nhớ và không sửa tệp game. Tuy vậy, quyết định kiểm duyệt luôn thuộc về nhà phát hành từng game nên không công cụ bên thứ ba nào có thể cam kết tuyệt đối.",
      "faq.q3": "Có gì mới trong phiên bản mới nhất?",
      "faq.c1": "Hỗ trợ Custom Profiles (tối đa 5 profile/tab) đồng bộ lên System Tray.",
      "faq.c2": "Thêm tab Game khác với cảnh báo Admin/UIPI theo thời gian thực.",
      "faq.c3": "Tích hợp GPU Scaling Assistant, Kiểm tra cập nhật và Xuất báo cáo chẩn đoán."
    },
    en: {
      "nav.preview": "Preview",
      "nav.app": "Interface",
      "nav.features": "Features",
      "nav.guide": "Quick Start",
      "nav.verify": "Verify",
      "nav.download": "Download",
      "hero.badge": "Open source · Windows 10/11 x64",
      "hero.title1": "Your screen.",
      "hero.title2": "Your rules.",
      "hero.subtitle": "Expand Play Together viewports, switch Valorant True Stretched safely, and customize aspect ratios for any Windows game — portable, zero install.",
      "hero.download": "Download for Windows",
      "hero.shaLink": "Verify SHA-256",
      "hero.downloadsSuffix": "downloads",
      "preview.eyebrow": "INTERACTIVE EXPERIENCE",
      "preview.title": "Experience the viewport difference",
      "preview.visual": "Visual Mode",
      "preview.technical": "Technical Mode",
      "preview.disclaimer": "Conceptual illustration of viewport framing and panel stretching — does not simulate exact in-engine rendering or FOV math.",
      "metric.target": "Mode",
      "metric.resolution": "Target Viewport",
      "metric.desktop": "Desktop Resolution",
      "metric.method": "Windows Mechanism",
      "showcase.eyebrow": "REAL APPLICATION",
      "showcase.title": "The actual Windows app — clean, instant, ready.",
      "appTab.pt.title": "Tab 1 · Play Together",
      "appTab.pt.desc": "Switch between 64:9, 16:3, 32:9 or save up to 5 custom profiles synced directly to the System Tray.",
      "appTab.val.title": "Tab 2 · Valorant",
      "appTab.val.desc": "Scan multiple monitors, pick 4:3/5:4 modes at peak refresh rate, and auto-restore when Valorant closes.",
      "appTab.custom.title": "Tab 3 · Custom Game",
      "appTab.custom.desc": "Scan running game windows, detect Admin/UIPI privileges live, and apply Borderless or Display Mode.",
      "hotkeys.eyebrow": "GLOBAL HOTKEYS",
      "hotkeys.toggle": "Toggle active tab preset in-game",
      "hotkeys.restore": "Instant restore to native display",
      "features.eyebrow": "CAPABILITIES",
      "features.title": "One utility. Multiple display workflows.",
      "feat1.title": "Play Together Ultrawide",
      "feat1.desc": "Expand your view with 32:9, 16:3, and 64:9 borderless presets while keeping your monitor's native resolution and up to 5 saved profiles.",
      "feat2.title": "Valorant True Stretched",
      "feat2.desc": "Safe resolution switching with a 15-second confirmation timer and built-in GPU Scaling Assistant for NVIDIA, AMD, and Intel.",
      "feat3.title": "Custom Game Profiles",
      "feat3.desc": "Configure exact dimensions for any Windows game window, backed by real-time Admin/UIPI elevation warnings.",
      "g1.title": "Native Windows API",
      "g1.desc": "Built exclusively on standard Windows window and display APIs — no DLL injection, memory reads, or game file edits.",
      "g2.title": "Automatic Recovery",
      "g2.desc": "An independent watchdog process automatically restores your native resolution and window styles on exit or crash.",
      "guide.eyebrow": "QUICK START",
      "guide.title": "Up and running in 3 simple steps.",
      "guide.s1.title": "Download & extract",
      "guide.s1.desc": "Grab the portable ZIP archive and extract it anywhere. No installer or background system service required.",
      "guide.s2.title": "Open game & pick ratio",
      "guide.s2.desc": "Launch PTViewScale.exe, pick Play Together, Valorant, or Custom Game, and choose your target ratio.",
      "guide.s3.title": "Toggle with hotkeys",
      "guide.s3.desc": "Click Apply or press Ctrl+Alt+Z anytime in-game. Everything restores automatically when you exit.",
      "verify.eyebrow": "TRUST & VERIFICATION",
      "verify.title": "Verify your download directly in the browser.",
      "verify.shaTitle": "Local SHA-256 verifier",
      "verify.dropTitle": "Click or drop your downloaded ZIP file here",
      "verify.dropSub": "Computed locally via Web Crypto API — your file never leaves your computer.",
      "verify.officialHash": "Official SHA-256 checksum:",
      "verify.psLabel": "Or verify with PowerShell:",
      "verify.copy": "Copy",
      "verify.copied": "Copied",
      "verify.hashing": "Computing SHA-256 locally...",
      "verify.match": "✓ Exact match with official GitHub release",
      "verify.mismatch": "✕ Checksum does not match latest release",
      "faq.title": "FAQ & Latest Changelog",
      "faq.q1": "Why does Windows SmartScreen warn on first launch?",
      "faq.a1": "PT ViewScale is free open-source software without a commercial EV code-signing certificate. Verify the SHA-256 hash on the left, then click <strong>More info</strong> → <strong>Run anyway</strong> in SmartScreen.",
      "faq.q2": "How does it work with games and Anti-cheat?",
      "faq.a2": "It relies solely on standard Windows Display and Window APIs (<code>SetWindowPos</code>, <code>ChangeDisplaySettingsEx</code>) — no DLL injection, memory access, or game file edits. Enforcement policies always rest with each publisher, so no third-party utility can offer an absolute guarantee.",
      "faq.q3": "What's new in the latest release?",
      "faq.c1": "Custom Profiles (up to 5 per tab) synced directly to the System Tray.",
      "faq.c2": "New Custom Game tab with live Admin/UIPI privilege warnings.",
      "faq.c3": "Built-in GPU Scaling Assistant, Update Checker, and sanitized Diagnostic Export."
    }
  };

  const PRESETS = {
    native: {
      ratio: "16:9", res: "2560 × 1440 px", metricRes: "2560 × 1440",
      widthPct: 100, heightPct: 100, full: true, stretched: false,
      modeBadge: { vi: "MÀN HÌNH GỐC", en: "NATIVE PANEL" },
      note: { vi: "Khung hình tiêu chuẩn không cắt viền", en: "Standard uncropped fullscreen reference" },
      target: { vi: "Màn hình gốc", en: "Native Display" },
      api: "Default Desktop"
    },
    pt32: {
      ratio: "32:9", res: "2560 × 720 px", metricRes: "2560 × 720",
      widthPct: 100, heightPct: 50, full: false, stretched: false,
      modeBadge: { vi: "BORDERLESS VIEWPORT", en: "BORDERLESS VIEWPORT" },
      note: { vi: "Play Together · Rộng cân bằng, dễ quan sát", en: "Play Together · Balanced ultrawide view" },
      target: { vi: "Play Together", en: "Play Together" },
      api: "SetWindowPos"
    },
    pt163: {
      ratio: "16:3", res: "2560 × 480 px", metricRes: "2560 × 480",
      widthPct: 100, heightPct: 33.333, full: false, stretched: false,
      modeBadge: { vi: "BORDERLESS VIEWPORT", en: "BORDERLESS VIEWPORT" },
      note: { vi: "Play Together · Tỷ lệ toàn cảnh 3 màn hình", en: "Play Together · Panoramic triple-width ratio" },
      target: { vi: "Play Together", en: "Play Together" },
      api: "SetWindowPos"
    },
    pt64: {
      ratio: "64:9", res: "2560 × 360 px", metricRes: "2560 × 360",
      widthPct: 100, heightPct: 25, full: false, stretched: false,
      modeBadge: { vi: "BORDERLESS VIEWPORT", en: "BORDERLESS VIEWPORT" },
      note: { vi: "Play Together · Siêu rộng tối đa (mê cung / câu cá)", en: "Play Together · Extreme ultrawide borderless" },
      target: { vi: "Play Together", en: "Play Together" },
      api: "SetWindowPos"
    },
    val43: {
      ratio: "4:3 → 16:9", res: "1600 × 1200 · Full-Panel", metricRes: "1600 × 1200 (4:3)",
      widthPct: 100, heightPct: 100, full: true, stretched: true,
      modeBadge: { vi: "TRUE STRETCHED · DISPLAY SWITCH", en: "TRUE STRETCHED · DISPLAY SWITCH" },
      note: { vi: "Valorant · Kéo giãn ngang qua GPU Scaling", en: "Valorant · Full-panel horizontal GPU stretch" },
      target: { vi: "Valorant", en: "Valorant" },
      api: "ChangeDisplaySettingsEx"
    },
    custom21: {
      ratio: "21:9", res: "2560 × 1080 px", metricRes: "2560 × 1080",
      widthPct: 100, heightPct: 75, full: false, stretched: false,
      modeBadge: { vi: "CUSTOM PROFILE", en: "CUSTOM PROFILE" },
      note: { vi: "Bất kỳ game Windows nào · Borderless hoặc Display", en: "Any Windows game · Borderless or Display Mode" },
      target: { vi: "Custom Game", en: "Custom Game" },
      api: "SetWindowPos / DisplayEx"
    }
  };

  let currentLang = resolveInitialLang();
  let currentPreset = "pt32";
  let currentRelease = { ...FALLBACK_RELEASE };

  function resolveInitialLang() {
    try {
      const saved = localStorage.getItem("ptv_lang");
      if (saved === "vi" || saved === "en") return saved;
    } catch (_) {}
    return (navigator.language || "").toLowerCase().startsWith("vi") ? "vi" : "en";
  }

  function formatMegabytes(bytes) {
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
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
    renderPreset(currentPreset);
  }

  function renderPreset(key) {
    const preset = PRESETS[key];
    if (!preset) return;
    currentPreset = key;

    const screen = document.getElementById("monitor-screen");
    const frame = document.getElementById("viewport-frame");
    frame.style.width = `${preset.widthPct}%`;
    frame.style.height = `${preset.heightPct}%`;
    screen.classList.toggle("is-full", preset.full);
    frame.classList.toggle("is-stretched", preset.stretched);

    document.getElementById("preview-mode-badge").textContent = preset.modeBadge[currentLang];
    document.getElementById("hud-ratio").textContent = preset.ratio;
    document.getElementById("hud-res").textContent = preset.res;
    document.getElementById("hud-note").textContent = preset.note[currentLang];
    document.getElementById("metric-target").textContent = preset.target[currentLang];
    document.getElementById("metric-api").textContent = preset.api;
    document.getElementById("metric-res").textContent = preset.metricRes;

    document.querySelectorAll(".preset-tab").forEach((tab) => {
      const active = tab.getAttribute("data-preset") === key;
      tab.classList.toggle("is-active", active);
      tab.setAttribute("aria-selected", String(active));
    });
  }

  function renderDownloadsCount() {
    const sep = document.getElementById("downloads-sep");
    const el = document.getElementById("release-downloads");
    if (!sep || !el) return;
    // ponytail: hide early single/double-digit download counts; auto-reveal once downloads >= 100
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
    document.querySelectorAll("[data-release-size]").forEach((el) => { el.textContent = formatMegabytes(info.sizeBytes); });
    document.querySelectorAll("[data-release-date]").forEach((el) => { el.textContent = info.date; });
    document.querySelectorAll("[data-download-link]").forEach((el) => { el.setAttribute("href", info.downloadUrl); });
    document.querySelectorAll("[data-sums-link]").forEach((el) => { el.setAttribute("href", info.sumsUrl); });

    const shaEl = document.getElementById("sha256-value");
    if (shaEl && info.sha256) shaEl.textContent = info.sha256;

    const psEl = document.getElementById("ps-cmd");
    if (psEl) psEl.textContent = `Get-FileHash .\\${info.file} -Algorithm SHA256`;

    renderDownloadsCount();
  }

  async function hydrateLatestRelease() {
    applyReleaseInfo(FALLBACK_RELEASE);
    try {
      const res = await fetch(`https://api.github.com/repos/${REPO}/releases/latest`, {
        headers: { Accept: "application/vnd.github+json" }
      });
      if (!res.ok) return;
      const data = await res.json();
      const assets = Array.isArray(data.assets) ? data.assets : [];
      const zip = assets.find((a) => /\.zip$/i.test(a.name || ""));
      if (!zip) return;

      const sums = assets.find((a) => /SHA256SUMS/i.test(a.name || ""));
      const sha = typeof zip.digest === "string" && zip.digest.startsWith("sha256:")
        ? zip.digest.slice(7)
        : FALLBACK_RELEASE.sha256;

      applyReleaseInfo({
        version: data.tag_name || FALLBACK_RELEASE.version,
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
      const matched = hex === expected;

      out.className = `hash-result ${matched ? "is-match" : "is-mismatch"}`;
      out.innerHTML = "";
      const title = document.createElement("strong");
      title.textContent = matched ? I18N[currentLang]["verify.match"] : I18N[currentLang]["verify.mismatch"];
      const code = document.createElement("code");
      code.className = "mono";
      code.textContent = `${file.name}: ${hex}`;
      out.append(title, code);
    } catch (_) {
      out.className = "hash-result is-mismatch";
      out.textContent = "Web Crypto API unavailable in this browser context.";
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

  function wireShowcaseTabs() {
    const img = document.getElementById("app-screenshot");
    document.querySelectorAll(".app-tab").forEach((tab) => {
      tab.addEventListener("click", () => {
        const key = tab.getAttribute("data-app-tab");
        const shot = APP_SHOTS[key];
        if (!shot || !img) return;
        img.src = shot.src;
        img.width = shot.w;
        img.height = shot.h;
        document.querySelectorAll(".app-tab").forEach((t) => {
          const active = t === tab;
          t.classList.toggle("is-active", active);
          t.setAttribute("aria-selected", String(active));
        });
      });
    });
  }

  function wireViewMode() {
    const screen = document.getElementById("monitor-screen");
    document.querySelectorAll("[data-view-mode]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const mode = btn.getAttribute("data-view-mode");
        screen.classList.toggle("mode-visual", mode === "visual");
        document.querySelectorAll("[data-view-mode]").forEach((b) => {
          const active = b === btn;
          b.classList.toggle("is-active", active);
          b.setAttribute("aria-pressed", String(active));
        });
      });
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

  document.querySelectorAll(".preset-tab").forEach((tab) => {
    tab.addEventListener("click", () => renderPreset(tab.getAttribute("data-preset")));
  });

  wireViewMode();
  wireShowcaseTabs();
  wireHashDropzone();
  wireCopyButtons();
  wireReveal();
  applyLanguage(currentLang);
  hydrateLatestRelease();
})();
