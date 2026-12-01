(() => {
  const strings = {
    // Each entry is Vietnamese, then English.
    editor: ["Ghi chú dự án", "Project Notes"],
    files: ["Tệp dự án", "Project Files"],
    notes: ["Ghi chú công việc", "Work Notes"],
    focusGame: ["Tương tác với cửa sổ Play Together", "Interact with the Play Together window"],
    miniControls: ["Kích thước cửa sổ Mini Mode", "Mini Mode window sizes"],
    small: ["Nhỏ", "Small"],
    medium: ["Vừa", "Medium"],
    large: ["Lớn", "Large"],
    restore: ["Khôi phục", "Restore"],
    normal: ["CỬA SỔ BÌNH THƯỜNG", "NORMAL WINDOW"],
    pinned: ["ĐÃ GHIM", "PINNED"],
    miniCaption: ["Mô phỏng tương tác. Chọn kích thước rồi bấm cửa sổ Play Together để minh họa trạng thái lấy tiêu điểm.", "Interactive preview. Pick a size, then click the Play Together window to see how it takes focus."],
    frameToggle: ["Giữ khung hình", "Hold frame"],
    frameHeld: ["ĐANG GIỮ KHUNG HÌNH", "FRAME HELD"],
    ready: ["Sẵn sàng", "Ready"],
    holding: ["Đang giữ khung hình", "Holding"],
    emergency: ["Khôi phục khẩn cấp", "Emergency restore"],
    playMotion: ["Phát chuyển động", "Play animation"],
    stopMotion: ["Dừng chuyển động", "Stop animation"],
    frameCaption: ["Mô phỏng giữ và tiếp tục khung hình tại chỗ. Đây là cảnh minh họa, không phải cảnh quay trong game.", "Interactive hold and resume preview. This landscape is an illustration, not game footage."],
    displayControls: ["Chọn màn hình", "Choose a display"],
    gaming: ["Màn hình chơi game", "Gaming Display"],
    secondary: ["Màn hình phụ", "Secondary Display"],
    selected: ["ĐANG CHỌN", "SELECTED"],
    applied: ["ĐÃ ÁP DỤNG", "APPLIED"],
    selectedDisplay: ["Màn hình đang chọn", "Selected Display"],
    currentMode: ["Độ phân giải hiện tại", "Current Resolution"],
    targetMode: ["Độ phân giải mục tiêu", "Target Resolution"],
    refresh: ["Tần số quét", "Refresh Rate"],
    unchangedDisplay: ["Màn hình không đổi", "Unchanged Display"],
    unchanged: ["KHÔNG ĐỔI", "UNCHANGED"],
    activeDisplay: ["Phiên đã áp dụng", "Applied Session"],
    none: ["Không có", "None"],
    monitorActions: ["Thao tác chế độ màn hình", "Display mode actions"],
    apply: ["Áp dụng", "Apply"],
    monitorCaption: ["Mô phỏng kéo giãn 4:3. Chỉ một màn hình thay đổi mỗi lần; áp dụng trên màn hình thật tùy cấu hình được hỗ trợ.", "Conceptual 4:3 stretch. One display changes at a time; real mode changes require a supported display configuration."]
  };

  const get = (id) => document.getElementById(id);
  const text = (key) => strings[key][document.documentElement.lang === "en" ? 1 : 0];
  const landscape = get("sc-landscape");
  document.querySelectorAll("[data-scene]").forEach((viewport) => {
    viewport.prepend(landscape.content.cloneNode(true));
  });

  const frame = get("fh-preview");
  const frameWindow = get("fh-demo-window");
  const keycap = get("fh-demo-toggle");
  const overlay = frame.querySelector(".sc-hold-overlay");
  const motionButton = get("fh-motion-opt-in");
  const desktop = get("mini-stage");
  const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
  const motionStages = [frame, desktop];
  const inView = new Set();
  let holding = false;
  let playWithReducedMotion = false;

  function updateMotion() {
    const visible = (stage) => !document.hidden && inView.has(stage);
    frame.classList.toggle("sc-running", visible(frame) && !holding && (!reducedMotion.matches || playWithReducedMotion));
    desktop.classList.toggle("sc-running", visible(desktop) && !reducedMotion.matches);
  }

  if ("IntersectionObserver" in window) {
    const observer = new IntersectionObserver((entries) => {
      entries.forEach(({ target, isIntersecting }) => {
        if (isIntersecting) inView.add(target);
        else inView.delete(target);
      });
      updateMotion();
    });
    motionStages.forEach((stage) => observer.observe(stage));
  } else {
    motionStages.forEach((stage) => inView.add(stage));
  }

  function renderFrameText() {
    get("fh-demo-status-text").textContent = text(holding ? "holding" : "ready");
    motionButton.textContent = text(playWithReducedMotion ? "stopMotion" : "playMotion");
  }

  function setHolding(next) {
    holding = next;
    frame.toggleAttribute("data-holding", holding);
    overlay.hidden = !holding;
    keycap.classList.toggle("is-holding", holding);
    [keycap, frameWindow].forEach((button) => button.setAttribute("aria-pressed", String(holding)));
    updateMotion();
    renderFrameText();
  }

  function updateMotionPreference() {
    playWithReducedMotion = false;
    motionButton.hidden = !reducedMotion.matches;
    updateMotion();
    renderFrameText();
  }

  document.addEventListener("visibilitychange", updateMotion);
  reducedMotion.addEventListener("change", updateMotionPreference);
  motionButton.addEventListener("click", () => {
    playWithReducedMotion = !playWithReducedMotion;
    if (playWithReducedMotion) setHolding(false);
    else {
      updateMotion();
      renderFrameText();
    }
  });
  [keycap, frameWindow].forEach((button) => {
    button.addEventListener("click", () => setHolding(!holding));
    button.addEventListener("keydown", (event) => {
      if (event.repeat && event.key === "Enter") event.preventDefault();
    });
  });
  document.addEventListener("keydown", (event) => {
    if (event.defaultPrevented || event.repeat || event.isComposing) return;
    const target = event.target;
    if (target instanceof HTMLElement && (target.matches("input, textarea, select") || target.isContentEditable)) return;

    if (event.key === "`" && !event.ctrlKey && !event.altKey && !event.metaKey) {
      event.preventDefault();
      setHolding(!holding);
    } else if (event.ctrlKey && event.altKey && !event.metaKey && !event.shiftKey && event.key.toLowerCase() === "r") {
      event.preventDefault();
      setHolding(false);
    }
  });

  const gameWindow = desktop.querySelector(".sc-mini-window");
  const miniSizes = [...document.querySelectorAll("[data-mini-size]")];
  let miniSize = "normal";

  function renderMiniText() {
    get("mini-status").textContent = text(miniSize === "normal" ? "normal" : "pinned");
    const activeSize = miniSizes.find((button) => button.dataset.miniSize === miniSize);
    get("mini-dimensions").textContent = activeSize.querySelector("small")?.textContent || "";
  }

  miniSizes.forEach((button) => button.addEventListener("click", () => {
    miniSize = button.dataset.miniSize;
    desktop.dataset.size = miniSize;
    miniSizes.forEach((size) => size.setAttribute("aria-pressed", String(size === button)));
    renderMiniText();
  }));
  gameWindow.addEventListener("click", () => gameWindow.focus({ preventScroll: true }));

  const monitors = [...document.querySelectorAll("[data-monitor]")];
  const nativeMode = "1920 × 1080";
  const displays = {
    "01": { name: "gaming", target: "1440 × 1080", rate: "144 Hz" },
    "02": { name: "secondary", target: "1280 × 960", rate: "60 Hz" }
  };
  const apply = get("sc-monitor-apply");
  const restore = get("sc-monitor-restore");
  let selected = "01";
  let applied = null;

  function renderMonitorText() {
    const display = displays[selected];
    const unchanged = (applied || selected) === "01" ? "02" : "01";
    const displayName = (id) => `${id} · ${text(displays[id].name)}`;
    get("sc-display").textContent = displayName(selected);
    get("sc-current").textContent = selected === applied ? display.target : nativeMode;
    get("sc-target").textContent = display.target;
    get("sc-refresh").textContent = display.rate;
    get("sc-unchanged").textContent = `${unchanged} · ${text("unchanged")}`;
    get("sc-active").textContent = applied ? displayName(applied) : text("none");
  }

  function renderMonitors() {
    monitors.forEach((button) => {
      const id = button.dataset.monitor;
      const display = displays[id];
      const active = id === applied;
      button.setAttribute("aria-pressed", String(id === selected));
      button.toggleAttribute("data-applied", active);
      button.querySelector(".sc-selected").hidden = id !== selected;
      button.querySelector(".sc-applied").hidden = !active;
      button.querySelector(".sc-monitor-mode").textContent = `${active ? display.target : nativeMode} · ${display.rate}`;
    });
    // Restore the active output before applying another simulated mode.
    apply.disabled = applied !== null;
    restore.disabled = applied === null;
    renderMonitorText();
  }

  monitors.forEach((button) => button.addEventListener("click", () => {
    selected = button.dataset.monitor;
    renderMonitors();
  }));
  apply.addEventListener("click", () => {
    applied = selected;
    renderMonitors();
    restore.focus();
  });
  restore.addEventListener("click", () => {
    applied = null;
    renderMonitors();
    apply.focus();
  });

  function translate() {
    document.querySelectorAll("[data-sc-text]").forEach((node) => {
      node.textContent = text(node.dataset.scText);
    });
    document.querySelectorAll("[data-sc-aria]").forEach((node) => {
      node.setAttribute("aria-label", text(node.dataset.scAria));
    });
    renderFrameText();
    renderMiniText();
    renderMonitorText();
  }

  document.addEventListener("ptv:langchange", translate);
  updateMotionPreference();
  translate();
})();
