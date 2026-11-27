(() => {
  "use strict";

  const REPO = "biuham/PT-ViewScale";
  const FALLBACK_RELEASE = {
    version: "v1.1.0",
    file: "PTViewScale-v1.1.0-win-x64.zip",
    sizeBytes: 69401510,
    date: "2026-11-27",
    downloadUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.1.0/PTViewScale-v1.1.0-win-x64.zip",
    sumsUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.1.0/SHA256SUMS.txt",
    sha256: "775ae9e0d4ca762ce6e80111d85e1a9801ead1336219498b734f27b9b4cfd710"
  };

  const I18N = {
    vi: {
      "nav.preview": "Khung hình",
      "nav.features": "Tính năng",
      "nav.verify": "Xác minh",
      "nav.download": "Tải xuống",
      "hero.badge": "Windows 10/11 x64 · Portable",
      "hero.title": "Your screen.<br />Your rules.",
      "hero.subtitle": "Tiện ích Windows gọn nhẹ giúp tùy chỉnh khung hình siêu rộng cho Play Together, True Stretched cho Valorant và mọi tựa game khác — chỉ dùng Windows API chuẩn.",
      "hero.download": "Tải xuống cho Windows",
      "hero.shaLink": "SHA-256 & SmartScreen",
      "preview.eyebrow": "INTERACTIVE VIEWPORT PREVIEW",
      "preview.title": "Xem trước tỷ lệ khung hình trực tiếp",
      "metric.target": "Ứng dụng",
      "metric.method": "Cơ chế Windows API",
      "metric.resolution": "Khung hình mục tiêu",
      "metric.recovery": "Khôi phục an toàn",
      "features.eyebrow": "CAPABILITIES",
      "features.title": "Một công cụ gọn nhẹ cho mọi nhu cầu khung hình.",
      "feat1.title": "Play Together Ultrawide",
      "feat1.desc": "Chuyển nhanh giữa 64:9, 32:9, 16:3 hoặc lưu tối đa 5 profile riêng đồng bộ trực tiếp lên khay hệ thống (System Tray) và phím tắt tùy chỉnh.",
      "feat2.title": "Valorant True Stretched",
      "feat2.desc": "Quét đa màn hình, kiểm thử độ phân giải bằng CDS_TEST, tự hoàn tác sau 15 giây nếu không xác nhận, tích hợp GPU Scaling Assistant cho NVIDIA/AMD/Intel.",
      "feat3.title": "Custom Game Profiles",
      "feat3.desc": "Áp dụng chế độ Borderless Viewport hoặc Display Switch cho bất kỳ cửa sổ game Windows nào, kèm cảnh báo quyền Admin/UIPI theo thời gian thực.",
      "g1.title": "100% Native Windows API",
      "g1.desc": "Không DLL injection, không đọc bộ nhớ, không chỉnh sửa tệp game.",
      "g2.title": "Auto-Restore Watchdog",
      "g2.desc": "Tự động khôi phục độ phân giải gốc khi thoát game hoặc gặp sự cố đột ngột.",
      "g3.title": "~0% Idle Overhead",
      "g3.desc": "Bản Portable 1 tệp duy nhất, không cài đặt, không chạy nền khi đã đóng.",
      "verify.eyebrow": "SECURITY & VERIFICATION",
      "verify.title": "Minh bạch mã nguồn và xác minh tệp tải về.",
      "verify.shaTitle": "Kiểm tra mã băm SHA-256",
      "verify.psLabel": "Xác minh nhanh bằng PowerShell:",
      "verify.copy": "Sao chép",
      "verify.copied": "Đã chép",
      "verify.smartTitle": "Lưu ý về Windows SmartScreen",
      "verify.unsigned": "Unsigned Open Source",
      "verify.smartDesc": "PT ViewScale là phần mềm mã nguồn mở miễn phí, chưa đăng ký chứng chỉ ký số thương mại (Code Signing Certificate). Vì vậy Windows Defender SmartScreen có thể hiển thị cảnh báo ở lần mở đầu tiên.",
      "verify.step1": "Đối chiếu mã SHA-256 ở cột bên trái với tệp bạn vừa tải về.",
      "verify.step2": "Trên hộp thoại SmartScreen, chọn <strong>More info</strong> (Thông tin thêm) → <strong>Run anyway</strong> (Vẫn chạy).",
      "verify.step3": "Bạn có thể tự kiểm tra toàn bộ mã nguồn C# hoặc tự build từ repo GitHub."
    },
    en: {
      "nav.preview": "Preview",
      "nav.features": "Features",
      "nav.verify": "Verify",
      "nav.download": "Download",
      "hero.badge": "Windows 10/11 x64 · Portable",
      "hero.title": "Your screen.<br />Your rules.",
      "hero.subtitle": "A lightweight portable Windows utility for Play Together ultrawide viewports, Valorant True Stretched display switching, and custom game aspect ratios — built strictly on native Windows APIs.",
      "hero.download": "Download for Windows",
      "hero.shaLink": "SHA-256 & SmartScreen",
      "preview.eyebrow": "INTERACTIVE VIEWPORT PREVIEW",
      "preview.title": "Live aspect ratio preview",
      "metric.target": "Target",
      "metric.method": "Windows API",
      "metric.resolution": "Target Frame",
      "metric.recovery": "Safety Recovery",
      "features.eyebrow": "CAPABILITIES",
      "features.title": "One focused utility for every display workflow.",
      "feat1.title": "Play Together Ultrawide",
      "feat1.desc": "Switch instantly between 64:9, 32:9, 16:3, or save up to 5 custom profiles synced directly to the System Tray and customizable hotkeys.",
      "feat2.title": "Valorant True Stretched",
      "feat2.desc": "Multi-monitor display scanning, CDS_TEST mode validation, 15-second auto-revert confirmation, and built-in GPU Scaling Assistant for NVIDIA/AMD/Intel.",
      "feat3.title": "Custom Game Profiles",
      "feat3.desc": "Apply Borderless Viewport or Display Mode switching to any Windows game window, with live Admin/UIPI privilege warnings.",
      "g1.title": "100% Native Windows API",
      "g1.desc": "No DLL injection, no memory reads, and zero modifications to game files.",
      "g2.title": "Auto-Restore Watchdog",
      "g2.desc": "Automatically restores native resolution and window styles on exit or unexpected crash.",
      "g3.title": "~0% Idle Overhead",
      "g3.desc": "Single portable executable — no installer, no background service once closed.",
      "verify.eyebrow": "SECURITY & VERIFICATION",
      "verify.title": "Open source transparency and file verification.",
      "verify.shaTitle": "Verify SHA-256 checksum",
      "verify.psLabel": "Quick verification in PowerShell:",
      "verify.copy": "Copy",
      "verify.copied": "Copied",
      "verify.smartTitle": "Windows SmartScreen notice",
      "verify.unsigned": "Unsigned Open Source",
      "verify.smartDesc": "PT ViewScale is free open-source software without a commercial EV code-signing certificate. Windows Defender SmartScreen may show a warning on first launch.",
      "verify.step1": "Compare the SHA-256 checksum on the left against your downloaded zip.",
      "verify.step2": "In the SmartScreen dialog, click <strong>More info</strong> → <strong>Run anyway</strong>.",
      "verify.step3": "You can audit the complete C# source code or build it yourself from GitHub."
    }
  };

  const PRESETS = {
    native: {
      ratio: "16:9",
      res: "2560 × 1440 px",
      metricRes: "2560 × 1440",
      widthPct: 100,
      heightPct: 100,
      full: true,
      stretched: false,
      modeBadge: { vi: "MÀN HÌNH GỐC", en: "NATIVE PANEL" },
      note: { vi: "Khung hình tiêu chuẩn không cắt viền", en: "Standard uncropped fullscreen reference" },
      target: { vi: "Màn hình gốc", en: "Native Display" },
      api: "Default Desktop",
      recovery: { vi: "Trạng thái mặc định", en: "Baseline State" }
    },
    pt64: {
      ratio: "64:9",
      res: "2560 × 360 px",
      metricRes: "2560 × 360",
      widthPct: 100,
      heightPct: 25,
      full: false,
      stretched: false,
      modeBadge: { vi: "BORDERLESS VIEWPORT", en: "BORDERLESS VIEWPORT" },
      note: { vi: "Play Together · Siêu rộng tối đa (mê cung / câu cá)", en: "Play Together · Extreme ultrawide borderless" },
      target: { vi: "Play Together", en: "Play Together" },
      api: "SetWindowPos",
      recovery: { vi: "Watchdog tự khôi phục", en: "Auto-Restore Watchdog" }
    },
    pt32: {
      ratio: "32:9",
      res: "2560 × 720 px",
      metricRes: "2560 × 720",
      widthPct: 100,
      heightPct: 50,
      full: false,
      stretched: false,
      modeBadge: { vi: "BORDERLESS VIEWPORT", en: "BORDERLESS VIEWPORT" },
      note: { vi: "Play Together · Rộng cân bằng, dễ quan sát", en: "Play Together · Balanced ultrawide view" },
      target: { vi: "Play Together", en: "Play Together" },
      api: "SetWindowPos",
      recovery: { vi: "Watchdog tự khôi phục", en: "Auto-Restore Watchdog" }
    },
    pt163: {
      ratio: "16:3",
      res: "2560 × 480 px",
      metricRes: "2560 × 480",
      widthPct: 100,
      heightPct: 33.333,
      full: false,
      stretched: false,
      modeBadge: { vi: "BORDERLESS VIEWPORT", en: "BORDERLESS VIEWPORT" },
      note: { vi: "Play Together · Tỷ lệ toàn cảnh 3 màn hình", en: "Play Together · Panoramic triple-width ratio" },
      target: { vi: "Play Together", en: "Play Together" },
      api: "SetWindowPos",
      recovery: { vi: "Watchdog tự khôi phục", en: "Auto-Restore Watchdog" }
    },
    val43: {
      ratio: "4:3 → 16:9",
      res: "1600 × 1200 · Full-Panel",
      metricRes: "1600 × 1200 (4:3)",
      widthPct: 100,
      heightPct: 100,
      full: true,
      stretched: true,
      modeBadge: { vi: "TRUE STRETCHED · DISPLAY SWITCH", en: "TRUE STRETCHED · DISPLAY SWITCH" },
      note: { vi: "Valorant · Kéo giãn toàn màn hình qua GPU Scaling", en: "Valorant · Full-panel horizontal GPU stretch" },
      target: { vi: "Valorant", en: "Valorant" },
      api: "ChangeDisplaySettingsEx",
      recovery: { vi: "Hoàn tác sau 15s + Watchdog", en: "15s Confirm + Watchdog" }
    },
    custom21: {
      ratio: "21:9",
      res: "2560 × 1080 px",
      metricRes: "2560 × 1080",
      widthPct: 100,
      heightPct: 75,
      full: false,
      stretched: false,
      modeBadge: { vi: "CUSTOM PROFILE", en: "CUSTOM PROFILE" },
      note: { vi: "Bất kỳ game Windows nào · Borderless hoặc Display Mode", en: "Any Windows game · Borderless or Display Mode" },
      target: { vi: "Custom Game", en: "Custom Game" },
      api: "SetWindowPos / DisplayEx",
      recovery: { vi: "Watchdog + Kiểm tra UIPI", en: "Watchdog + UIPI Check" }
    }
  };

  let currentLang = resolveInitialLang();
  let currentPreset = "pt64";

  function resolveInitialLang() {
    try {
      const saved = localStorage.getItem("ptv_lang");
      if (saved === "vi" || saved === "en") return saved;
    } catch (_) {
      // Ignore storage errors in restricted environments.
    }
    return (navigator.language || "").toLowerCase().startsWith("vi") ? "vi" : "en";
  }

  function formatMegabytes(bytes) {
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  function applyLanguage(lang) {
    currentLang = lang;
    document.documentElement.lang = lang;
    try {
      localStorage.setItem("ptv_lang", lang);
    } catch (_) {}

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
    document.getElementById("metric-recovery").textContent = preset.recovery[currentLang];

    document.querySelectorAll(".preset-tab").forEach((tab) => {
      const active = tab.getAttribute("data-preset") === key;
      tab.classList.toggle("is-active", active);
      tab.setAttribute("aria-selected", String(active));
    });
  }

  function applyReleaseInfo(info) {
    document.querySelectorAll("[data-release-version]").forEach((el) => {
      el.textContent = info.version;
    });
    document.querySelectorAll("[data-release-size]").forEach((el) => {
      el.textContent = formatMegabytes(info.sizeBytes);
    });
    document.querySelectorAll("[data-release-file]").forEach((el) => {
      el.textContent = info.file;
    });
    document.querySelectorAll("[data-release-date]").forEach((el) => {
      el.textContent = info.date;
    });
    document.querySelectorAll("[data-download-link]").forEach((el) => {
      el.setAttribute("href", info.downloadUrl);
    });
    document.querySelectorAll("[data-sums-link]").forEach((el) => {
      el.setAttribute("href", info.sumsUrl);
    });

    const shaEl = document.getElementById("sha256-value");
    if (shaEl && info.sha256) shaEl.textContent = info.sha256;

    const psEl = document.getElementById("ps-cmd");
    if (psEl) psEl.textContent = `Get-FileHash .\\${info.file} -Algorithm SHA256`;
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
        downloadUrl: zip.browser_download_url || FALLBACK_RELEASE.downloadUrl,
        sumsUrl: sums && sums.browser_download_url ? sums.browser_download_url : FALLBACK_RELEASE.sumsUrl,
        sha256: sha
      });
    } catch (_) {
      // Keep fallback release info when offline or rate-limited.
    }
  }

  function wireCopyButtons() {
    document.querySelectorAll("[data-copy-target]").forEach((btn) => {
      btn.addEventListener("click", async () => {
        const target = document.getElementById(btn.getAttribute("data-copy-target"));
        if (!target) return;
        try {
          await navigator.clipboard.writeText(target.textContent.trim());
          btn.textContent = I18N[currentLang]["verify.copied"];
          setTimeout(() => {
            btn.textContent = I18N[currentLang]["verify.copy"];
          }, 1600);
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

  wireCopyButtons();
  wireReveal();
  applyLanguage(currentLang);
  hydrateLatestRelease();
})();
