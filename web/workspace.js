(() => {
  const SMART_SNAP_RELEASED = false;
  const SMART_SNAP_ENABLED = SMART_SNAP_RELEASED || new URLSearchParams(location.search).get("preview") === "smart-snap";

  // Vietnamese first, then English. Labels update in place so controls and artwork keep their state.
  const copy = {
    eyebrow: ["KHÁM PHÁ TRẢI NGHIỆM", "EXPLORE THE EXPERIENCE"],
    title: ["Một công cụ.", "One tool."],
    titleAccent: ["Nhiều khả năng.", "More possibilities."],
    intro: ["Chọn game và khám phá không gian chơi của bạn.", "Choose your game. Explore your workspace."],
    games: ["Chọn game", "Choose a game"],
    features: ["Tính năng Play Together", "Play Together features"],
    playtogether: ["Play Together", "Play Together"],
    valorant: ["Valorant", "Valorant"],
    custom: ["Game khác", "Custom Game"],
    "wide-view": ["Wide View", "Wide View"],
    "mini-mode": ["Mini Mode", "Mini Mode"],
    "frame-hold": ["Frame Hold", "Frame Hold"],
    wideTitle: ["Mở rộng khung hình.", "Expand your view."],
    wideIntro: ["Đổi tỷ lệ của cửa sổ Play Together mà không đổi độ phân giải desktop.", "Change the shape of the Play Together window while keeping your desktop resolution unchanged."],
    widePresets: ["Tỷ lệ có sẵn", "Ratio presets"],
    widePresetsNote: ["Chọn 64:9, 16:3 hoặc 32:9.", "Choose 64:9, 16:3, or 32:9."],
    customDimensions: ["Kích thước tùy chỉnh", "Custom dimensions"],
    wideCustomNote: ["Nhập chiều rộng và chiều cao cửa sổ theo ý bạn.", "Set your own window width and height."],
    compare: ["Mở so sánh khung hình", "Open viewport comparison"],
    wideCaption: ["Mô phỏng tỷ lệ cửa sổ, không dự đoán phần cảnh game hiển thị.", "Window ratio preview only; it does not predict how much of the game is visible."],
    miniTitle: ["Thu nhỏ cửa sổ.", "Small window."],
    miniAccent: ["Tương tác trực tiếp.", "Full interaction."],
    miniIntro: ["Thu nhỏ và ghim chính cửa sổ Play Together trên các ứng dụng khác.", "Shrink the actual Play Together window and keep it above other apps."],
    miniInput: ["Chuột và bàn phím", "Mouse and keyboard"],
    miniInputNote: ["Điều khiển game trực tiếp khi cửa sổ có tiêu điểm.", "Play directly when the game window has focus."],
    miniWindow: ["Một cửa sổ duy nhất", "One game window"],
    miniWindowNote: ["Không phải hình thu nhỏ trực tiếp, luồng phát hay cửa sổ thứ hai.", "No live thumbnail, streaming, or second window."],
    miniHotkey: ["Bật Mini Mode hoặc khôi phục cửa sổ", "Toggle Mini Mode or restore the window"],
    editor: ["Ghi chú dự án", "Project Notes"],
    files: ["Tệp dự án", "Project Files"],
    notes: ["Ghi chú công việc", "Work Notes"],
    focusGame: ["Lấy tiêu điểm cửa sổ Play Together", "Focus the Play Together window"],
    miniControls: ["Kích thước cửa sổ Mini Mode", "Mini Mode window sizes"],
    small: ["Nhỏ", "Small"], medium: ["Vừa", "Medium"], large: ["Lớn", "Large"],
    restore: ["Khôi phục", "Restore"], apply: ["Áp dụng", "Apply"],
    normal: ["Cửa sổ bình thường", "Normal window"], pinned: ["Đã ghim", "Pinned"],
    miniCaption: ["Mô phỏng tương tác. Chọn kích thước, rồi bấm cửa sổ Play Together để lấy tiêu điểm.", "Interactive preview. Pick a size, then click the Play Together window to give it focus."],
    position: ["Vị trí", "Position"],
    topLeft: ["Góc trên trái", "Top Left"], topRight: ["Góc trên phải", "Top Right"],
    center: ["Chính giữa", "Center"], bottomLeft: ["Góc dưới trái", "Bottom Left"],
    bottomRight: ["Góc dưới phải", "Bottom Right"], last: ["Vị trí cuối cùng", "Last Position"],
    magnetic: ["Tự căn sát mép", "Magnetic Snap"],
    frameTitle: ["Giữ khung hình.", "Hold your view."],
    frameAccent: ["Tiếp tục khi muốn.", "Resume anytime."],
    frameIntro: ["Dành cho bản Steam ở chế độ cửa sổ. Tính năng mặc định tắt và chỉ giữ hình ảnh tại máy; máy chủ vẫn chạy.", "For Steam in windowed mode. Off by default; it holds the local view while the server keeps running."],
    frameControl: ["Điều khiển bằng một phím", "One-key control"],
    frameControlNote: ["Bấm phím ` để giữ hoặc tiếp tục hiển thị.", "Press ` to hold or resume the view."],
    frameRelease: ["Tự động nhả", "Automatic release"],
    frameReleaseNote: ["Tự nhả khi chuyển sang ứng dụng khác, thu nhỏ hoặc đóng game.", "Releases automatically when you switch away, minimize, or close the game."],
    frameRecovery: ["Khôi phục độc lập", "Independent recovery"],
    frameRecoveryNote: ["Cơ chế giám sát độc lập sẽ nhả nếu PT ViewScale thoát đột ngột.", "An independent watchdog releases the hold if PT ViewScale exits unexpectedly."],
    emergency: ["Khôi phục khẩn cấp", "Emergency restore"],
    hold: ["Giữ khung hình", "Hold frame"], resume: ["Tiếp tục", "Resume"],
    ready: ["Sẵn sàng", "Ready"], holding: ["Đang giữ", "Holding"],
    playMotion: ["Bật chuyển động", "Play animation"], stopMotion: ["Tắt chuyển động", "Stop animation"],
    frameCaption: ["Cảnh minh họa tương tác, không phải cảnh quay trong game.", "Interactive illustration, not game footage."],
    valTitle: ["Game của bạn.", "Your game."], valAccent: ["Màn hình bạn chọn.", "Your display."],
    valIntro: ["Chọn màn hình cho Valorant và mô phỏng True Stretched trên màn hình đó.", "Choose a display for Valorant and preview True Stretched on that display."],
    displays: ["Chọn màn hình", "Choose a display"],
    displayNote: ["Chọn màn hình chơi game; màn hình còn lại giữ nguyên.", "Pick your gaming display; the other display stays unchanged."],
    monitor: ["Màn hình", "Monitor"],
    valMode: ["Độ phân giải và tần số quét", "Resolution and refresh rate"],
    valModeNote: ["Chọn chế độ mục tiêu cho màn hình chơi game.", "Set the target mode for your gaming display."],
    valRestore: ["Khôi phục chế độ gốc", "Restore original display mode"],
    valRestoreNote: ["Nếu không xác nhận trong 15 giây, chế độ hiển thị sẽ tự khôi phục.", "The display mode rolls back unless you confirm within 15 seconds."],
    gpu: ["GPU Scaling", "GPU Scaling"],
    gpuNote: ["Kéo giãn toàn màn hình tùy cấu hình GPU và màn hình được hỗ trợ.", "Full-screen stretch depends on your GPU scaling settings and supported display configuration."],
    gaming: ["Màn hình chơi game", "Gaming Display"], secondary: ["Màn hình phụ", "Secondary Display"],
    selected: ["Đang chọn", "Selected"], applied: ["Đã áp dụng", "Applied"],
    current: ["Hiện tại", "Current"], target: ["Mục tiêu", "Target"],
    resolution: ["Độ phân giải", "Resolution"], refresh: ["Tần số quét", "Refresh"],
    unchanged: ["Không đổi", "Unchanged"], session: ["Phiên đã áp dụng", "Applied Session"],
    none: ["Không có", "None"], keep: ["Giữ chế độ mới", "Keep changes"],
    confirm: ["Xác nhận trong 15 giây để giữ chế độ mô phỏng.", "Confirm within 15 seconds to keep the simulated mode."],
    rolledBack: ["Đã tự khôi phục chế độ gốc.", "Original mode restored automatically."],
    monitorCaption: ["Mô phỏng thay đổi một màn hình mỗi lần. Không thay đổi màn hình thật.", "One display changes at a time in this preview. No real display settings are changed."],
    customTitle: ["Cửa sổ của bạn.", "Your window."],
    customAccent: ["Kích thước bạn chọn.", "Your dimensions."],
    customIntro: ["Chọn một ứng dụng đang mở và đặt kích thước cửa sổ phù hợp với desktop của bạn.", "Select an open app and set a window size that fits your desktop setup."],
    windowSelector: ["Chọn cửa sổ", "Window Selector"],
    windowSelectorNote: ["Chọn cửa sổ ứng dụng đang mở mà bạn muốn điều chỉnh.", "Pick the open app window you want to resize."],
    dimensionsNote: ["Nhập chiều rộng × chiều cao theo pixel.", "Enter a width × height in pixels."],
    borderless: ["Cửa sổ không viền", "Borderless Window"],
    borderlessNote: ["Bỏ viền ở ứng dụng tương thích.", "Remove the frame on compatible apps."],
    displayMode: ["Độ phân giải và tần số quét", "Display Resolution & Refresh Rate"],
    displayModeNote: ["Chọn chế độ hiển thị được màn hình hỗ trợ trong ứng dụng.", "Choose a supported display mode in the app."],
    customRestoreNote: ["Đưa cửa sổ về kích thước ban đầu.", "Return the window to its original dimensions."],
    width: ["Rộng", "Width"], height: ["Cao", "Height"],
    customControls: ["Kích thước đặt trước", "Dimension presets"],
    sampleWindow: ["Ứng dụng mẫu", "Sample App"],
    customCaption: ["Mô phỏng kích thước và viền của một cửa sổ mẫu. Không thay đổi cửa sổ thật.", "Resize a sample window and preview its frame. No real window is changed."]
  };

  const games = ["playtogether", "valorant", "custom"];
  const features = ["wide-view", "mini-mode", "frame-hold"];
  const icons = ["M3 8h14v9H3z M6 5h14v9", "M3 4l8 10 8-10 M11 14h8l-4 5h-4", "M3 4h16v15H3z M3 8h16 M7 12h4v4H7z"];
  const miniSizes = { small: "480 × 270", medium: "640 × 360", large: "960 × 540", normal: "" };
  const positions = { topLeft: [0, 0], topRight: [100, 0], center: [50, 50], bottomLeft: [0, 100], bottomRight: [100, 100] };
  const ratios = { "64:9": [64, 9], "16:3": [16, 3], "32:9": [32, 9], customDimensions: [1920, 800] };
  const dimensions = [[1920, 800], [2560, 1080], [1600, 900]];
  const nativeWindow = [1280, 720];
  const displayNames = { "01": "gaming", "02": "secondary" };
  const nativeMode = "1920 × 1080";
  const nativeRefresh = { "01": "144", "02": "60" };
  const resolutions = ["1440 × 1080", "1280 × 960", "1280 × 1024"];
  const sizeText = ([width, height]) => `${width} × ${height}`;
  const label = (key) => `<span data-ws-text="${key}"></span>`;
  const action = (key, attrs) => `<button type="button" class="ws-button" ${attrs}>${label(key)}</button>`;
  const caption = (key) => `<p class="ws-caption" data-ws-text="${key}"></p>`;
  const combo = (key) => `<kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>${key}</kbd>`;
  const chrome = (name) => `<span class="sc-titlebar"><span class="sc-game-title">${name}</span><span class="sc-window-controls" aria-hidden="true">− □ ×</span></span>`;
  const taskbar = '<div class="sc-taskbar" aria-hidden="true"><span class="sc-win-icon"></span><span></span><span></span><span></span></div>';
  const art = (mode = "still", content = "") => `<span class="sc-viewport" data-scene="${mode}">${content}</span>`;
  const tabs = (items, group) => `<div class="ws-tabs ws-${group}" role="tablist" data-ws-aria="${group}">
    ${items.map((key, i) => `<button type="button" role="tab" id="ws-tab-${key}" aria-controls="ws-panel-${key}" data-${group}="${key}">
      ${group === "games" ? `<svg viewBox="0 0 22 22" fill="none" stroke="currentColor" stroke-width="1.4" aria-hidden="true"><path d="${icons[i]}"/></svg>` : ""}${label(key)}</button>`).join("")}
    </div>`;
  const panel = (key, content) => `<div class="ws-panel" id="ws-panel-${key}" role="tabpanel" aria-labelledby="ws-tab-${key}">${content}</div>`;
  const detail = (title, intro, points, accent = "", hotkey = "") => `<div class="ws-detail">
    <h3>${label(title)}${accent ? `<em data-ws-text="${accent}"></em>` : ""}</h3>
    <p data-ws-text="${intro}"></p>
    <dl>${points.map(([term, description]) => `<div><dt data-ws-text="${term}"></dt><dd data-ws-text="${description}"></dd></div>`).join("")}</dl>
    ${hotkey}</div>`;
  const preview = (content) => `<div class="ws-preview">${content}</div>`;
  const numberFields = (area, [width, height]) => `<div class="ws-fields">
    <label>${label("width")}<input type="number" id="ws-${area}-width" min="320" max="7680" step="1" required value="${width}"></label>
    <label>${label("height")}<input type="number" id="ws-${area}-height" min="180" max="4320" step="1" required value="${height}"></label>
    </div>`;
  const select = (key, options) => `<label>${label(key)}<select id="ws-val-${key}">${options.map((option) => `<option>${option}</option>`).join("")}</select></label>`;

  function init() {
    const root = document.querySelector("[data-workspace-root]");
    if (!root || window.PTVWorkspace) return;
    const landscape = document.getElementById("sc-landscape");
    const reduced = matchMedia("(prefers-reduced-motion: reduce)");
    const state = {
      game: "playtogether", feature: "mini-mode", lang: "",
      mini: { size: "normal", position: positions.center, last: positions.bottomRight, magnetic: true },
      frame: { holding: false, optIn: false },
      wide: { ratio: "64:9", custom: [...ratios.customDimensions] },
      valorant: { selected: "01", resolution: resolutions[0], refresh: "144", applied: null },
      custom: { current: [...nativeWindow], target: [...dimensions[0]], borderless: false }
    };

    const smartSnap = SMART_SNAP_ENABLED ? `<div class="ws-snap">
      ${action("position", 'id="ws-position" aria-expanded="false" aria-controls="ws-snap-panel"')}
      <div id="ws-snap-panel" class="ws-snap-panel" role="group" aria-labelledby="ws-position" hidden>
        ${[...Object.keys(positions), "last"].map((key) => action(key, `data-position="${key}"`)).join("")}
        <label class="ws-switch"><input type="checkbox" id="ws-magnetic" checked>${label("magnetic")}</label>
      </div></div>` : "";
    const wide = detail("wideTitle", "wideIntro", [["widePresets", "widePresetsNote"], ["customDimensions", "wideCustomNote"]]) + preview(`
      <div class="ws-ratio-stage"><div id="ws-ratio-view">${art()}</div><span id="ws-ratio-mark" class="mono" role="status"></span></div>
      <div class="ws-actions" role="group" data-ws-aria="widePresets">
        ${Object.keys(ratios).map((ratio) => ratio === "customDimensions" ? action(ratio, `data-ratio="${ratio}"`) : `<button type="button" class="ws-button" data-ratio="${ratio}">${ratio}</button>`).join("")}
      </div>
      <div id="ws-wide-fields" hidden>${numberFields("wide", state.wide.custom)}</div>
      <a href="#compare" class="ws-compare">${label("compare")} <span aria-hidden="true">↗</span></a>${caption("wideCaption")}`);

    const mini = detail("miniTitle", "miniIntro", [["miniInput", "miniInputNote"], ["miniWindow", "miniWindowNote"]], "miniAccent", `<p class="ws-hotkey">${combo("M")} ${label("miniHotkey")}</p>`) + preview(`
      <div class="sc-desktop ws-mini-stage" id="mini-stage" data-size="normal" data-motion>
        <div class="sc-editor" aria-hidden="true">
          ${chrome(label("editor"))}
          <div class="sc-editor-body"><div class="sc-sidebar"><b data-ws-text="files"></b><span></span><span></span><span></span></div>
            <div class="sc-document"><b data-ws-text="notes"></b><span></span><span></span><span></span><div class="sc-editor-code"><span></span><span></span><span></span></div></div>
          </div>
        </div>${taskbar}
        <button type="button" class="sc-mini-window" data-ws-aria="focusGame">
          ${chrome("Play Together")}${art("motion", '<span class="sc-pointer" aria-hidden="true"></span>')}
        </button>
      </div>
      <div class="sc-mini-readout" role="status"><span class="sc-badge" id="mini-status"></span><span class="mono" id="mini-dimensions"></span></div>
      <div class="ws-actions ws-mini-actions" role="group" data-ws-aria="miniControls">
        ${Object.keys(miniSizes).filter((size) => size !== "normal").map((size) => `<button type="button" class="ws-button" data-mini-size="${size}">${label(size)}<small>${miniSizes[size]}</small></button>`).join("")}
        ${smartSnap}${action("restore", 'data-mini-size="normal"')}
      </div>${caption("miniCaption")}`);

    const frame = detail("frameTitle", "frameIntro", [["frameControl", "frameControlNote"], ["frameRelease", "frameReleaseNote"], ["frameRecovery", "frameRecoveryNote"]], "frameAccent", `<p class="ws-hotkey">${combo("R")} ${label("emergency")}</p>`) + preview(`
      <div id="fh-preview" data-motion>
        <button type="button" class="sc-frame-window" id="fh-demo-window">
          ${chrome("Play Together")}${art("motion", `<span class="sc-hold-overlay" hidden aria-hidden="true"><span class="sc-badge">Ⅱ ${label("holding")}</span></span>`)}
        </button>
        <div class="sc-frame-readout"><div class="ws-actions">
          <button type="button" class="ws-button" id="fh-demo-toggle"><kbd class="fh-keycap-face">&#96;</kbd> <span></span></button>
          <button type="button" class="ws-button" id="fh-motion-opt-in" hidden></button>
        </div><span class="sc-badge" id="fh-demo-status-text" role="status"></span></div>
      </div>${caption("frameCaption")}`);

    const valorant = detail("valTitle", "valIntro", [["displays", "displayNote"], ["valMode", "valModeNote"], ["valRestore", "valRestoreNote"], ["gpu", "gpuNote"]], "valAccent") + preview(`
      <div class="sc-displays" role="group" data-ws-aria="displays">
        ${Object.entries(displayNames).map(([id, name]) => `<button type="button" class="sc-monitor" data-monitor="${id}">
          <span class="sc-bezel">${art()}</span><span class="sc-stand" aria-hidden="true"></span>
          <span class="sc-monitor-name"><span class="mono">${label("monitor")} ${id}</span> ${label(name)}</span><span class="sc-monitor-mode mono"></span>
          <span class="sc-monitor-badges"><span class="sc-badge sc-selected" data-ws-text="selected"></span><span class="sc-badge sc-applied" data-ws-text="applied"></span></span>
        </button>`).join("")}
      </div>
      <div class="ws-fields">${select("resolution", resolutions)}${select("refresh", ["144", "165", "240"].map((rate) => `${rate} Hz`))}</div>
      <div class="ws-actions">${action("apply", 'id="sc-monitor-apply"')}${action("restore", 'id="sc-monitor-restore"')}${action("keep", 'id="ws-val-keep" hidden')}</div>
      <p id="ws-val-status" role="status"></p>
      <dl class="sc-monitor-readout" aria-live="polite">
        ${["selected", "current", "target", "refresh", "unchanged", "session"].map((key) => `<div><dt data-ws-text="${key}"></dt><dd class="mono" id="ws-val-read-${key}"></dd></div>`).join("")}
      </dl>${caption("monitorCaption")}`);

    const custom = detail("customTitle", "customIntro", [["windowSelector", "windowSelectorNote"], ["customDimensions", "dimensionsNote"], ["borderless", "borderlessNote"], ["displayMode", "displayModeNote"], ["restore", "customRestoreNote"]], "customAccent") + preview(`
      <div class="sc-desktop ws-custom-stage" aria-hidden="true">
        <div id="ws-custom-outline"></div>
        <div id="ws-custom-window">${chrome(label("sampleWindow"))}<div class="ws-sample-body"><span></span><div><i></i><i></i><i></i></div></div></div>
        ${taskbar}
      </div>
      <div class="ws-custom-readout" role="status"><span>${label("current")} <b class="mono" id="ws-custom-current"></b></span><span>${label("target")} <b class="mono" id="ws-custom-target"></b></span></div>
      <div class="ws-actions" role="group" data-ws-aria="customControls">
        ${dimensions.map((size, i) => `<button type="button" class="ws-button mono" data-custom-preset="${i}">${sizeText(size)}</button>`).join("")}
      </div>
      <form id="ws-custom-form">
        ${numberFields("custom", state.custom.target)}
        <label class="ws-switch"><input type="checkbox" id="ws-custom-borderless">${label("borderless")}</label>
        <div class="ws-actions"><button type="submit" class="ws-button">${label("apply")}</button>${action("restore", 'id="ws-custom-restore"')}</div>
      </form>${caption("customCaption")}`);

    root.setAttribute("aria-labelledby", "ws-heading");
    root.innerHTML = `<header class="ws-header">
        <p class="ws-eyebrow" data-ws-text="eyebrow"></p>
        <h2 id="ws-heading">${label("title")} <em data-ws-text="titleAccent"></em></h2>
        <p class="ws-intro" data-ws-text="intro"></p>
      </header>
      <div class="ws-shell">${tabs(games, "games")}
        <div class="ws-stack ws-game-stack">
          ${panel("playtogether", tabs(features, "features") + `<div class="ws-stack">${panel("wide-view", wide)}${panel("mini-mode", mini)}${panel("frame-hold", frame)}</div>`)}
          ${panel("valorant", valorant)}${panel("custom", custom)}
        </div>
      </div>`;

    const find = (selector) => root.querySelector(selector);
    const all = (selector) => [...root.querySelectorAll(selector)];
    const id = (name) => document.getElementById(name);
    const text = (key) => copy[key][state.lang === "en" ? 1 : 0];
    const pressed = (node, value) => node.setAttribute("aria-pressed", String(value));
    const miniStage = id("mini-stage");
    const gameWindow = find(".sc-mini-window");
    const frameStage = id("fh-preview");
    const frameWindow = id("fh-demo-window");
    const frameKey = id("fh-demo-toggle");
    const motionButton = id("fh-motion-opt-in");
    const positionButton = id("ws-position");
    const snap = id("ws-snap-panel");
    const keepButton = id("ws-val-keep");
    let rollbackTimer;
    let rolledBack = false;

    if (landscape) all("[data-scene]").forEach((viewport) => viewport.prepend(landscape.content.cloneNode(true)));

    const inView = new Set();
    const motionStages = [miniStage, frameStage];
    function active(feature) {
      return state.game === "playtogether" && state.feature === feature;
    }

    function updateMotion() {
      const visible = (stage) => !document.hidden && inView.has(stage);
      miniStage.classList.toggle("sc-running", active("mini-mode") && visible(miniStage) && !reduced.matches);
      frameStage.classList.toggle("sc-running", active("frame-hold") && visible(frameStage) && !state.frame.holding && (!reduced.matches || state.frame.optIn));
    }

    function updateTabs() {
      for (const [items, selected] of [[games, state.game], [features, state.feature]]) {
        for (const key of items) {
          const chosen = key === selected;
          const tab = id(`ws-tab-${key}`);
          const section = id(`ws-panel-${key}`);
          tab.setAttribute("aria-selected", String(chosen));
          tab.tabIndex = chosen ? 0 : -1;
          section.inert = !chosen;
          section.setAttribute("aria-hidden", String(!chosen));
        }
      }
      if (!active("mini-mode")) closeSnap(false);
      updateMotion();
    }

    function setGame(game) {
      if (!games.includes(game) || state.game === game) return;
      state.game = game;
      updateTabs();
    }

    function setFeature(feature) {
      if (!features.includes(feature) || active(feature)) return;
      state.game = "playtogether";
      state.feature = feature;
      updateTabs();
    }

    function openFromHash(hash = location.hash) {
      switch (hash) {
        case "#mini-mode": setFeature("mini-mode"); break;
        case "#frame-hold": setFeature("frame-hold"); break;
        case "#monitor-picker": setGame("valorant"); break;
        case "#features": break;
        default: return false;
      }
      root.scrollIntoView({ behavior: reduced.matches ? "instant" : "smooth", block: "start" });
      return true;
    }

    function renderMini() {
      const { size, position } = state.mini;
      miniStage.dataset.size = size;
      miniStage.style.setProperty("--mini-x", position[0]);
      miniStage.style.setProperty("--mini-y", position[1]);
      all("[data-mini-size]").forEach((button) => pressed(button, button.dataset.miniSize === size));
      id("mini-status").textContent = text(size === "normal" ? "normal" : "pinned");
      id("mini-dimensions").textContent = miniSizes[size];
      if (snap) all("[data-position]:not([data-position='last'])").forEach((button) => {
        const [x, y] = positions[button.dataset.position];
        pressed(button, x === position[0] && y === position[1]);
      });
    }

    function moveMini(position) {
      state.mini.position = position;
      state.mini.last = position;
      renderMini();
    }

    function closeSnap(returnFocus = true) {
      if (!snap || snap.hidden) return;
      snap.hidden = true;
      positionButton.setAttribute("aria-expanded", "false");
      if (returnFocus) positionButton.focus({ preventScroll: true });
    }

    function renderFrame() {
      const { holding, optIn } = state.frame;
      frameStage.toggleAttribute("data-holding", holding);
      find(".sc-hold-overlay").hidden = !holding;
      pressed(frameWindow, holding);
      pressed(frameKey, holding);
      frameKey.classList.toggle("is-holding", holding);
      frameWindow.setAttribute("aria-label", text(holding ? "resume" : "hold"));
      frameKey.querySelector("span").textContent = text(holding ? "resume" : "hold");
      id("fh-demo-status-text").textContent = text(holding ? "holding" : "ready");
      motionButton.textContent = text(optIn ? "stopMotion" : "playMotion");
      motionButton.hidden = !reduced.matches;
      pressed(motionButton, optIn);
    }

    function setHolding(holding) {
      state.frame.holding = holding;
      renderFrame();
      updateMotion();
    }

    function renderWide() {
      const { ratio, custom: customSize } = state.wide;
      const isCustom = ratio === "customDimensions";
      const [width, height] = isCustom ? customSize : ratios[ratio];
      id("ws-ratio-view").style.setProperty("--ratio", width / height);
      id("ws-ratio-mark").textContent = isCustom ? sizeText(customSize) : ratio;
      id("ws-wide-fields").hidden = !isCustom;
      all("[data-ratio]").forEach((button) => pressed(button, button.dataset.ratio === ratio));
    }

    function renderValorant() {
      const { selected, resolution, refresh, applied } = state.valorant;
      const displayName = (code) => `${code} · ${text(displayNames[code])}`;
      const current = (code) => applied?.monitor === code ? [applied.resolution, applied.refresh] : [nativeMode, nativeRefresh[code]];
      all("[data-monitor]").forEach((button) => {
        const code = button.dataset.monitor;
        const selectedDisplay = code === selected;
        const activeSession = code === applied?.monitor;
        const [mode, rate] = current(code);
        pressed(button, selectedDisplay);
        button.toggleAttribute("data-applied", activeSession);
        button.querySelector(".sc-selected").hidden = !selectedDisplay;
        button.querySelector(".sc-applied").hidden = !activeSession;
        button.querySelector(".sc-monitor-mode").textContent = `${mode} · ${rate} Hz`;
        const [width, height] = mode.split(" × ").map(Number);
        button.style.setProperty("--display-stretch", (16 / 9) / (width / height));
      });
      const [currentResolution, currentRefresh] = current(selected);
      const unchanged = (applied?.monitor ?? selected) === "01" ? "02" : "01";
      const readout = {
        selected: displayName(selected), current: `${currentResolution} · ${currentRefresh} Hz`,
        target: resolution, refresh: `${refresh} Hz`, unchanged: displayName(unchanged),
        session: applied ? `${displayName(applied.monitor)} · ${applied.resolution} · ${applied.refresh} Hz` : text("none")
      };
      Object.entries(readout).forEach(([key, value]) => { id(`ws-val-read-${key}`).textContent = value; });
      id("sc-monitor-apply").disabled = !!applied;
      id("sc-monitor-restore").disabled = !applied;
      keepButton.hidden = !applied?.pending;
      id("ws-val-status").textContent = applied?.pending ? text("confirm") : rolledBack ? text("rolledBack") : "";
    }

    function restoreMonitor(expired) {
      clearTimeout(rollbackTimer);
      const moveFocus = [keepButton, id("sc-monitor-restore")].includes(document.activeElement);
      state.valorant.applied = null;
      rolledBack = expired;
      renderValorant();
      if (moveFocus) id("sc-monitor-apply").focus({ preventScroll: true });
    }

    function drawCustomWindow(node, [width, height], scale) {
      node.style.setProperty("--window-width", `${100 * width * scale / 2560}%`);
      node.style.setProperty("--window-height", `${100 * height * scale * 1.54 / 2560}%`);
    }

    function renderCustom() {
      const { current, target, borderless } = state.custom;
      const scale = Math.min(.86, 2180 / Math.max(current[0], target[0]), 1170 / Math.max(current[1], target[1]));
      drawCustomWindow(id("ws-custom-window"), current, scale);
      drawCustomWindow(id("ws-custom-outline"), target, scale);
      id("ws-custom-window").toggleAttribute("data-borderless", borderless);
      id("ws-custom-current").textContent = sizeText(current);
      id("ws-custom-target").textContent = sizeText(target);
      all("[data-custom-preset]").forEach((button) => pressed(button, sizeText(dimensions[button.dataset.customPreset]) === sizeText(target)));
    }

    function applyLang(lang) {
      if (!["vi", "en"].includes(lang) || lang === state.lang) return;
      state.lang = lang;
      root.lang = lang;
      all("[data-ws-text]").forEach((node) => { node.textContent = text(node.dataset.wsText); });
      all("[data-ws-aria]").forEach((node) => node.setAttribute("aria-label", text(node.dataset.wsAria)));
      renderMini();
      renderFrame();
      renderValorant();
    }

    function fieldPair(area) {
      return [id(`ws-${area}-width`), id(`ws-${area}-height`)];
    }

    root.addEventListener("keydown", (event) => {
      const tab = event.target.closest('[role="tab"]');
      if (!tab || !["ArrowLeft", "ArrowRight", "Home", "End"].includes(event.key)) return;
      const peers = [...tab.parentElement.querySelectorAll('[role="tab"]')];
      const index = peers.indexOf(tab);
      const next = { Home: 0, End: peers.length - 1, ArrowLeft: (index + peers.length - 1) % peers.length, ArrowRight: (index + 1) % peers.length }[event.key];
      event.preventDefault();
      peers[next].click();
      peers[next].focus({ preventScroll: true });
    });

    root.addEventListener("click", (event) => {
      const button = event.target.closest("button");
      if (!button) return;
      const { games: game, features: feature, miniSize, position, ratio, monitor, customPreset } = button.dataset;
      if (game) setGame(game);
      if (feature) setFeature(feature);
      if (ratio) {
        state.wide.ratio = ratio;
        renderWide();
      }
      if (miniSize) {
        if (miniSize === "normal") state.mini.position = positions.center;
        else if (state.mini.size === "normal") state.mini.position = state.mini.last;
        state.mini.size = miniSize;
        renderMini();
      }
      if (position) {
        moveMini(position === "last" ? state.mini.last : positions[position]);
        closeSnap();
      }
      if (monitor) {
        state.valorant.selected = monitor;
        renderValorant();
      }
      if (customPreset !== undefined) {
        state.custom.target = [...dimensions[customPreset]];
        fieldPair("custom").forEach((input, index) => { input.value = state.custom.target[index]; });
        renderCustom();
      }
    });

    gameWindow.addEventListener("click", () => gameWindow.focus({ preventScroll: true }));
    [frameWindow, frameKey].forEach((button) => {
      button.addEventListener("click", () => setHolding(!state.frame.holding));
      button.addEventListener("keydown", (event) => {
        if (event.repeat && event.key === "Enter") event.preventDefault();
      });
    });
    motionButton.addEventListener("click", () => {
      state.frame.optIn = !state.frame.optIn;
      renderFrame();
      updateMotion();
    });

    if (snap) {
      positionButton.addEventListener("click", () => {
        if (!snap.hidden) return closeSnap();
        snap.hidden = false;
        positionButton.setAttribute("aria-expanded", "true");
        snap.querySelector("button").focus({ preventScroll: true });
      });
      document.addEventListener("click", (event) => {
        if (!snap.parentElement.contains(event.target)) closeSnap();
      });
      id("ws-magnetic").addEventListener("change", (event) => { state.mini.magnetic = event.target.checked; });

      // The titlebar can be dragged; the Position buttons offer the same destinations by keyboard.
      const titlebar = gameWindow.querySelector(".sc-titlebar");
      let drag;
      titlebar.addEventListener("pointerdown", (event) => {
        if (event.button !== 0 || !event.isPrimary || state.mini.size === "normal") return;
        const box = miniStage.getBoundingClientRect();
        const windowBox = gameWindow.getBoundingClientRect();
        drag = {
          pointer: event.pointerId, from: [event.clientX, event.clientY], position: state.mini.position,
          room: [box.width * .94 - windowBox.width, box.height * .83 - windowBox.height]
        };
        titlebar.setPointerCapture(event.pointerId);
        miniStage.toggleAttribute("data-dragging", true);
      });
      titlebar.addEventListener("pointermove", (event) => {
        if (drag?.pointer !== event.pointerId) return;
        const point = [event.clientX, event.clientY];
        moveMini(drag.position.map((value, axis) => {
          const next = Math.max(0, Math.min(100, value + 100 * (point[axis] - drag.from[axis]) / Math.max(1, drag.room[axis])));
          if (state.mini.magnetic && next < 8) return 0;
          if (state.mini.magnetic && next > 92) return 100;
          return next;
        }));
      });
      titlebar.addEventListener("lostpointercapture", () => {
        drag = null;
        miniStage.removeAttribute("data-dragging");
      });
    }

    document.addEventListener("keydown", (event) => {
      if (event.defaultPrevented || event.isComposing) return;
      if (event.key === "Escape" && snap && !snap.hidden) {
        event.preventDefault();
        closeSnap();
        return;
      }
      const target = event.target;
      const editing = target instanceof HTMLElement && (target.matches("input, select, textarea") || target.isContentEditable);
      if (!active("frame-hold") || !inView.has(frameStage) || document.hidden || event.repeat || editing) return;
      if (event.key === "`" && !event.ctrlKey && !event.altKey && !event.metaKey && !event.shiftKey) {
        event.preventDefault();
        setHolding(!state.frame.holding);
      } else if (event.ctrlKey && event.altKey && !event.metaKey && !event.shiftKey && event.key.toLowerCase() === "r") {
        event.preventDefault();
        setHolding(false);
      }
    });

    for (const [area, key, render] of [["wide", "custom", renderWide], ["custom", "target", renderCustom]]) {
      const inputs = fieldPair(area);
      inputs.forEach((input) => input.addEventListener("input", () => {
        if (inputs.every((field) => field.validity.valid)) {
          state[area][key] = inputs.map((field) => field.valueAsNumber);
          render();
        }
      }));
    }

    id("ws-val-resolution").addEventListener("change", (event) => {
      state.valorant.resolution = event.target.value;
      renderValorant();
    });
    id("ws-val-refresh").addEventListener("change", (event) => {
      state.valorant.refresh = event.target.value.split(" ")[0];
      renderValorant();
    });
    id("sc-monitor-apply").addEventListener("click", () => {
      const { selected, resolution, refresh } = state.valorant;
      state.valorant.applied = { monitor: selected, resolution, refresh, pending: true };
      rolledBack = false;
      rollbackTimer = setTimeout(() => restoreMonitor(true), 15_000);
      renderValorant();
      keepButton.focus({ preventScroll: true });
    });
    id("sc-monitor-restore").addEventListener("click", () => restoreMonitor(false));
    keepButton.addEventListener("click", () => {
      clearTimeout(rollbackTimer);
      state.valorant.applied.pending = false;
      renderValorant();
      id("sc-monitor-restore").focus({ preventScroll: true });
    });

    id("ws-custom-form").addEventListener("submit", (event) => {
      event.preventDefault();
      state.custom.target = fieldPair("custom").map((field) => field.valueAsNumber);
      state.custom.current = [...state.custom.target];
      state.custom.borderless = id("ws-custom-borderless").checked;
      renderCustom();
    });
    id("ws-custom-restore").addEventListener("click", () => {
      state.custom.current = [...nativeWindow];
      state.custom.borderless = false;
      id("ws-custom-borderless").checked = false;
      renderCustom();
    });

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

    window.PTVWorkspace = { setGame, setFeature, applyLang, openFromHash, getState: () => structuredClone(state) };
    document.addEventListener("ptv:langchange", (event) => applyLang(event.detail?.lang));
    document.addEventListener("visibilitychange", updateMotion);
    window.addEventListener("hashchange", () => openFromHash());
    reduced.addEventListener("change", () => {
      state.frame.optIn = false;
      renderFrame();
      updateMotion();
    });
    applyLang(document.documentElement.lang === "en" ? "en" : "vi");
    updateTabs();
    renderWide();
    renderCustom();
    openFromHash();
  }

  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init, { once: true });
  else init();
})();
