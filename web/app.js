(() => {
  "use strict";

  const REPO = "biuham/PT-ViewScale";
  const FALLBACK_RELEASE = {
    version: "v1.2.0",
    file: "PTViewScale-v1.2.0-win-x64.zip",
    sizeBytes: 69430579,
    date: "2026-11-29",
    downloads: 0,
    downloadUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.2.0/PTViewScale-v1.2.0-win-x64.zip",
    sumsUrl: "https://github.com/biuham/PT-ViewScale/releases/download/v1.2.0/SHA256SUMS.txt",
    sha256: "6774f6d21171c11236dc7bded99408227c9dba519343b200055371a360a08970"
  };

  const I18N = {
    vi: {
      "nav.skip": "Bỏ qua tới nội dung",
      "nav.compare": "So sánh",
      "nav.app": "Giao diện",
      "nav.specs": "Thông số",
      "nav.verify": "Xác minh",
      "nav.download": "Tải xuống",
      "hero.subtitle": "Mở rộng khung hình. Thay đổi tỷ lệ. Chơi theo cách của bạn.",
      "hero.download": "Tải xuống cho Windows",
      "hero.downloadsSuffix": "lượt tải",
      "compare.caption": "Kéo thanh trượt để so sánh. Minh họa bố cục, không phải kết quả render game thực tế.",
      "showcase.title": "One tool. Three possibilities.",
      "showcase.custom": "Game khác",
      "showcase.hint": "Bấm ảnh giữa để phóng to · Dùng phím ← → để chuyển tab",
      "hotkeys.toggle": "Bật/Tắt nhanh",
      "hotkeys.restore": "Khôi phục gốc",
      "spec.ultra": "Ultrawide Borderless",
      "spec.stretch": "True Stretched",
      "spec.custom": "Custom Profiles",
      "spec.oss": "Open source · Native API",
      "spec.rollback": "Tự hoàn tác màn hình",
      "spec.free": "Miễn phí & Portable",
      "verify.shaTitle": "Xác minh SHA-256 trên trình duyệt",
      "verify.dropTitle": "Chọn hoặc kéo thả tệp ZIP vừa tải để kiểm tra",
      "verify.dropSub": "Tính bằng Web Crypto API ngay trên máy bạn — không upload lên server. SHA-256 chỉ xác minh tệp khớp với mã băm tham chiếu, không tự chứng minh phần mềm an toàn.",
      "verify.trust": "Nguồn tải chính thức duy nhất: <strong>pt-viewscale.vercel.app</strong> &amp; <strong>GitHub</strong> · Soi mã Win32: <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/ViewportSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">ViewportSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/DisplayModeService.cs\" target=\"_blank\" rel=\"noopener noreferrer\">DisplayModeService.cs</a>",
      "verify.copy": "Sao chép",
      "verify.copied": "Đã chép",
      "verify.hashing": "Đang tính mã băm SHA-256 cục bộ...",
      "verify.match": "✓ Khớp với mã băm tham chiếu của bản phát hành",
      "verify.mismatch": "✕ Mã băm không khớp với bản phát hành mới nhất",
      "verify.noRef": "Đã tính SHA-256 cục bộ — hãy đối chiếu thủ công với SHA256SUMS.txt",
      "verify.unavailable": "Trình duyệt không hỗ trợ Web Crypto API trong ngữ cảnh này.",
      "toast.smartscreen": "Nếu Windows SmartScreen hiện lên → chọn <strong>More info</strong> → <strong>Run anyway</strong>",
      "toast.verify": "Xác minh SHA-256",
      "faq.title": "Hướng dẫn nhanh & FAQ",
      "faq.q0": "Cách dùng trong 3 bước?",
      "faq.a0": "<strong>1.</strong> Tải và giải nén ZIP · <strong>2.</strong> Mở game &amp; chạy <code>PTViewScale.exe</code> · <strong>3.</strong> Chọn tỷ lệ hoặc nhấn <code>Ctrl+Alt+Z</code>.",
      "faq.q1": "Tại sao Windows SmartScreen hiện cảnh báo?",
      "faq.a1": "Ứng dụng mã nguồn mở chưa có chứng chỉ ký số thương mại. Chỉ tiếp tục (<strong>More info</strong> → <strong>Run anyway</strong>) nếu bạn tải trực tiếp từ GitHub Releases chính thức, đã đối chiếu SHA-256 khớp với <code>SHA256SUMS.txt</code> và tin tưởng mã nguồn.",
      "faq.q2": "Cơ chế hoạt động với Anti-cheat?",
      "faq.a2": "Chỉ dùng Windows API chuẩn (<code>SetWindowPos</code>, <code>ChangeDisplaySettingsEx</code>) — không inject DLL, không đọc bộ nhớ hay sửa tệp game. Quyết định kiểm duyệt vẫn thuộc về nhà phát hành từng game."
    },
    en: {
      "nav.skip": "Skip to main content",
      "nav.compare": "Compare",
      "nav.app": "Interface",
      "nav.specs": "Specs",
      "nav.verify": "Verify",
      "nav.download": "Download",
      "hero.subtitle": "Expand your viewport. Switch ratios. Play on your own terms.",
      "hero.download": "Download for Windows",
      "hero.downloadsSuffix": "downloads",
      "compare.caption": "Drag to compare. Conceptual framing illustration — not an exact in-engine game render.",
      "showcase.title": "One tool. Three possibilities.",
      "showcase.custom": "Custom Game",
      "showcase.hint": "Click center preview to zoom · Press ← → to switch tabs",
      "hotkeys.toggle": "Quick toggle",
      "hotkeys.restore": "Instant restore",
      "spec.ultra": "Ultrawide Borderless",
      "spec.stretch": "True Stretched",
      "spec.custom": "Custom Profiles",
      "spec.oss": "Open source · Native API",
      "spec.rollback": "Auto display rollback",
      "spec.free": "Free & Portable",
      "verify.shaTitle": "In-browser SHA-256 verifier",
      "verify.dropTitle": "Click or drop your downloaded ZIP file here",
      "verify.dropSub": "Computed locally via Web Crypto API — never uploaded. SHA-256 only verifies integrity against the reference hash, not software safety.",
      "verify.trust": "Official download sources only: <strong>pt-viewscale.vercel.app</strong> &amp; <strong>GitHub</strong> · Inspect Win32 code: <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/ViewportSession.cs\" target=\"_blank\" rel=\"noopener noreferrer\">ViewportSession.cs</a> · <a href=\"https://github.com/biuham/PT-ViewScale/blob/main/src/PTViewScale/DisplayModeService.cs\" target=\"_blank\" rel=\"noopener noreferrer\">DisplayModeService.cs</a>",
      "verify.copy": "Copy",
      "verify.copied": "Copied",
      "verify.hashing": "Computing SHA-256 locally...",
      "verify.match": "✓ Matches the published release reference hash",
      "verify.mismatch": "✕ Checksum does not match latest release",
      "verify.noRef": "Computed local SHA-256 — compare manually against SHA256SUMS.txt",
      "verify.unavailable": "Web Crypto API is unavailable in this browser context.",
      "toast.smartscreen": "If Windows SmartScreen appears → click <strong>More info</strong> → <strong>Run anyway</strong>",
      "toast.verify": "Verify SHA-256",
      "faq.title": "Quick Start & FAQ",
      "faq.q0": "How to use in 3 steps?",
      "faq.a0": "<strong>1.</strong> Download &amp; extract the ZIP · <strong>2.</strong> Open your game &amp; run <code>PTViewScale.exe</code> · <strong>3.</strong> Pick a ratio or press <code>Ctrl+Alt+Z</code>.",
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
    document.querySelectorAll("[data-release-size]").forEach((el) => { el.textContent = formatMegabytes(info.sizeBytes); });
    document.querySelectorAll("[data-download-link]").forEach((el) => { el.setAttribute("href", info.downloadUrl); });
    document.querySelectorAll("[data-sums-link]").forEach((el) => { el.setAttribute("href", info.sumsUrl); });

    const shaEl = document.getElementById("sha256-value");
    if (shaEl && info.sha256) shaEl.textContent = info.sha256;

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
      const zip = assets.find((a) => /-win-x64\.zip$/i.test(a.name || ""))
        || assets.find((a) => /\.zip$/i.test(a.name || ""));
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

  function wireFannedShowcase() {
    const section = document.getElementById("showcase");
    const stage = document.getElementById("fanned-stage");
    const cards = [...document.querySelectorAll(".fan-card")];
    const tabs = [...document.querySelectorAll(".showcase-tab")];
    const dialog = document.getElementById("lightbox");
    const lbImg = document.getElementById("lightbox-img");
    const lbTitle = document.getElementById("lightbox-title");
    if (!cards.length) return;

    let activeIdx = 1;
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

    setActive(1);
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
  wireFannedShowcase();
  wireDownloadToast();
  wireFloatingBar();
  wireHashDropzone();
  wireCopyButtons();
  wireReveal();
  applyLanguage(currentLang);
  hydrateLatestRelease();
})();
