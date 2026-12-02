(() => {
  const SMART_SNAP_RELEASED = true;
  const SMART_SNAP_ENABLED = SMART_SNAP_RELEASED || new URLSearchParams(location.search).get("preview") === "smart-snap";

  // Vietnamese first, then English. Labels update in place so controls and artwork keep their state.
  const copy = {
    eyebrow: ["KHÁM PHÁ TRẢI NGHIỆM", "EXPLORE THE EXPERIENCE"],
    title: ["Một công cụ.", "One tool."],
    titleAccent: ["Nhiều khả năng.", "More possibilities."],
    introLead: ["Chọn game.", "Choose your game."],
    introStrong: ["Tùy chỉnh theo cách của bạn.", "Explore your workspace."],
    games: ["Chọn game", "Choose a game"],
    features: ["Tính năng Play Together", "Play Together features"],
    featuresTitle: ["TÍNH NĂNG", "FEATURES"],
    interactiveDemo: ["Mô phỏng tương tác", "Interactive demo"],
    playtogether: ["Play Together", "Play Together"],
    valorant: ["Valorant", "Valorant"],
    custom: ["Game khác", "Custom Game"],
    "wide-view": ["Wide View", "Wide View"],
    "mini-mode": ["Mini Mode", "Mini Mode"],
    "frame-hold": ["Frame Hold", "Frame Hold"],
    "focus-mode": ["Focus Mode", "Focus Mode"],
    "wide-viewSub": ["Mở rộng khung hình", "Expand viewport"],
    "mini-modeSub": ["Thu nhỏ & ghim", "Resize & pin"],
    "frame-holdSub": ["Giữ & tiếp tục", "Hold & resume"],
    "focus-modeSub": ["Khóa con trỏ", "Cursor lock"],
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
    assets: ["Tài nguyên game", "Game Assets"], design: ["Thiết kế", "Design"], references: ["Tham khảo", "References"],
    overview: ["Tổng quan", "Overview"], checklist: ["Việc cần làm", "Checklist"],
    notesOutline: ["Lên dàn ý", "Outline the project"], notesAssets: ["Gom tài nguyên", "Collect assets"],
    notesReview: ["Xem lại bố cục", "Review the layout"], notesExport: ["Xuất bản nháp", "Export the draft"],
    start: ["Bắt đầu", "Start"], search: ["Tìm kiếm", "Search"],
    focusGame: ["Lấy tiêu điểm cửa sổ Play Together", "Focus the Play Together window"],
    miniControls: ["Kích thước cửa sổ Mini Mode", "Mini Mode window sizes"],
    small: ["Nhỏ", "Small"], medium: ["Vừa", "Medium"], large: ["Lớn", "Large"],
    restore: ["Khôi phục", "Restore"], apply: ["Áp dụng", "Apply"],
    normal: ["Cửa sổ bình thường", "Normal window"], pinned: ["Đã ghim", "Pinned"],
    miniCaption: ["Mô phỏng tương tác. Chọn kích thước, rồi bấm cửa sổ Play Together để lấy tiêu điểm.", "Interactive preview. Pick a size, then click the Play Together window to give it focus."],
    position: ["Vị trí", "Position"],
    smartSnap: ["Smart Snap", "Smart Snap"],
    close: ["Đóng", "Close"],
    topLeft: ["Góc trên trái", "Top Left"], topRight: ["Góc trên phải", "Top Right"],
    center: ["Chính giữa", "Center"], bottomLeft: ["Góc dưới trái", "Bottom Left"],
    bottomRight: ["Góc dưới phải", "Bottom Right"], last: ["Vị trí cuối cùng", "Last Position"],
    magnetic: ["Tự căn sát mép", "Magnetic Snap"],
    magneticDesc: ["Tự động căn sát mép màn hình khi kéo lại gần.", "Automatically snaps to screen edges when dragged nearby."],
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
    frameHotkey: ["Phím giữ / tiếp tục", "Hotkey (Hold / Resume)"],
    focusTitle: ["Khóa con trỏ.", "Confine cursor."],
    focusAccent: ["Chính xác tuyệt đối.", "Stay in bounds."],
    focusIntro: ["Mặc định tắt và chỉ bật thủ công khi game ở tiền cảnh. Không bao giờ tự khóa lại; tự nhả khi Alt+Tab và có Watchdog khôi phục độc lập.", "Off by default and manually activated only while foregrounded. Never auto-relocks; releases on Alt+Tab with an independent recovery watchdog."],
    focusManual: ["Bật thủ công, mặc định tắt", "Manual, off by default"],
    focusManualNote: ["Chỉ khóa khi bạn bấm bật hoặc nhấn Ctrl+Alt+F; không tự khóa lại.", "Only confines when you toggle it or press Ctrl+Alt+F; never auto-relocks."],
    focusBounds: ["Hai vùng giới hạn", "Two confinement bounds"],
    focusBoundsNote: ["Chọn vùng hiển thị game (client area) hoặc toàn màn hình mục tiêu.", "Choose the game client area or the full target monitor."],
    focusWatchdog: ["Watchdog khôi phục độc lập", "Independent recovery watchdog"],
    focusWatchdogNote: ["Tự nhả khi Alt+Tab, thu nhỏ, đóng game hoặc nhấn Ctrl+Alt+R.", "Releases on Alt+Tab, minimize, game exit, or Ctrl+Alt+R."],
    focusFree: ["Con trỏ tự do", "Free Cursor"],
    focusGame: ["Khóa vào game", "Lock to Game"],
    focusMonitor: ["Khóa vào màn hình", "Lock to Monitor"],
    focusControls: ["Chế độ giới hạn con trỏ", "Cursor confinement modes"],
    focusHotkey: ["Bật / Nhả Focus Mode", "Toggle Focus Mode"],
    focusStatusFree: ["Tự do · Mặc định tắt", "Free · Off by default"],
    focusStatusGame: ["Khóa vùng game (Client)", "Locked to Game (Client)"],
    focusStatusMonitor: ["Khóa toàn màn hình", "Locked to Monitor"],
    focusBoundsFree: ["Không giới hạn · Toàn desktop", "Unconfined · Full desktop"],
    focusBoundsGame: ["Vùng game · 1280 × 720", "Client area · 1280 × 720"],
    focusBoundsMonitor: ["Màn hình 01 · 2560 × 1440", "Monitor 01 · 2560 × 1440"],
    focusCaption: ["Mô phỏng trực quan trên trình duyệt — không dùng Pointer Lock hay giữ chuột thật. Trên Windows, Focus Mode mặc định tắt, bật thủ công và được bảo vệ bởi Watchdog độc lập.", "Visual browser simulation only — never uses Pointer Lock or traps your real cursor. On Windows, Focus Mode is off by default, manual, and protected by an independent watchdog."],
    valTitle: ["Game của bạn.", "Your game."], valAccent: ["Màn hình bạn chọn.", "Your display."],
    valIntro: ["Chọn màn hình cho Valorant và mô phỏng True Stretched trên màn hình đó.", "Choose a display for Valorant and preview True Stretched on that display."],
    displays: ["Chọn màn hình", "Monitor selection"],
    displayNote: ["Chọn màn hình chơi game; màn hình còn lại giữ nguyên.", "Pick your gaming display; the other display stays unchanged."],
    monitor: ["Màn hình", "Monitor"],
    valMode: ["Độ phân giải và tần số quét", "Resolution & refresh rate"],
    valModeNote: ["Chọn chế độ mục tiêu cho màn hình chơi game.", "Set the target mode for your gaming display."],
    valRestore: ["Tự động khôi phục", "Automatic rollback"],
    valRestoreNote: ["Nếu không xác nhận trong 15 giây, chế độ hiển thị sẽ tự khôi phục.", "The display mode rolls back unless you confirm within 15 seconds."],
    gpu: ["GPU Scaling", "GPU Scaling"],
    gpuNote: ["Kéo giãn toàn màn hình tùy cấu hình GPU và màn hình được hỗ trợ.", "Full-screen stretch depends on your GPU scaling settings and supported display configuration."],
    gaming: ["Màn hình chơi game", "Gaming Display"], secondary: ["Màn hình phụ", "Secondary Display"],
    selected: ["Đang chọn", "Selected"], applied: ["Đã áp dụng", "Applied"],
    current: ["Hiện tại", "Current"], target: ["Mục tiêu", "Target"],
    resolution: ["Độ phân giải", "Resolution"], refresh: ["Tần số quét", "Refresh"],
    unchanged: ["Không đổi", "Unchanged"],
    displayConfig: ["Cấu hình màn hình", "Display Configuration"],
    configSummary: ["Tóm tắt cấu hình", "Configuration Summary"],
    rollback: ["Hoàn tác sau 15 giây", "15s rollback"],
    selectedDisplay: ["Màn hình đã chọn", "Selected Display"],
    currentResolution: ["Độ phân giải hiện tại", "Current Resolution"],
    targetResolution: ["Độ phân giải mục tiêu", "Target Resolution"],
    unaffected: ["Màn hình giữ nguyên", "Unaffected Display"],
    keep: ["Giữ chế độ mới", "Keep changes"],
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
    borderlessShort: ["Không viền", "Borderless"],
    borderlessNote: ["Bỏ viền ở ứng dụng tương thích.", "Remove the frame on compatible apps."],
    displayMode: ["Độ phân giải và tần số quét", "Display Resolution & Refresh Rate"],
    displayModeNote: ["Chọn chế độ hiển thị được màn hình hỗ trợ trong ứng dụng.", "Choose a supported display mode in the app."],
    customFocusNote: ["Hỗ trợ Focus Mode để giữ con trỏ trong vùng game hoặc màn hình mục tiêu khi cửa sổ ở tiền cảnh.", "Supports Focus Mode to confine the cursor to the game client area or target monitor while foregrounded."],
    customRestoreNote: ["Đưa cửa sổ về kích thước ban đầu.", "Return the window to its original dimensions."],
    width: ["Rộng", "Width"], height: ["Cao", "Height"],
    widthShort: ["R", "W"], heightShort: ["C", "H"],
    customControls: ["Kích thước đặt trước", "Dimension presets"],
    presets: ["Đặt trước:", "Presets:"],
    sampleWindow: ["Ứng dụng mẫu", "Sample App"],
    customCaption: ["Mô phỏng kích thước và viền của một cửa sổ mẫu. Không thay đổi cửa sổ thật.", "Resize a sample window and preview its frame. No real window is changed."]
  };

  const games = ["playtogether", "valorant", "custom"];
  const features = ["wide-view", "mini-mode", "frame-hold", "focus-mode"];
  const icons = {
    playtogether: "M3 8h14v9H3z M6 5h14v9",
    valorant: "M3 4l8 10 8-10 M11 14h8l-4 5h-4",
    custom: "M3 4h16v15H3z M3 8h16 M7 12h4v4H7z",
    "wide-view": "M2 6h18v10H2z M6 11h10 M8 9l-2 2 2 2m6-4 2 2-2 2",
    "mini-mode": "M3 4h16v14H3z M11 11h5v4h-5z M6 7l3 3M6 10h3V7",
    "frame-hold": "M3 4h16v14H3z M9 8v6m4-6v6",
    "focus-mode": "M4 8V4h4M14 4h4v4M4 14v4h4M14 18h4v-4M11 8v6M8 11h6",
    position: "M3 4h16v13H3z M7 19h8m-4-2v2 M11 7v7m-3-3h6",
    restore: "M4 9a7 7 0 1 1 1 7M4 4v5h5",
    last: "M4 8a7 7 0 1 1 0 7M4 4v4h4m3-1v4l3 2",
    pinned: "M8 3h6l-1 5 3 3v2H6v-2l3-3z M11 13v6",
    "64:9": "M2 9h18v4H2z", "16:3": "M2 8h18v6H2z", "32:9": "M2 7h18v8H2z",
    customDimensions: "M3 6h16v10H3z M8 11h6m-3-3v6",
    display: "M2 4h18v12H2z M7 19h8m-4-3v3",
    speed: "M4 16a8 8 0 1 1 14 0z M11 14l4-5",
    shield: "M11 2l7 3v6c0 4-3 7-7 9-4-2-7-5-7-9V5z M8 11l2 2 4-4",
    chip: "M5 5h12v12H5z M8 8h6v6H8z M8 2v3m6-3v3M8 17v3m6-3v3M2 8h3m-3 6h3m12-6h3m-3 6h3",
    key: "M2 5h18v12H2z M6 9h1m4 0h1m4 0h1M7 13h8",
    borderless: "M8 3H3v5m11-5h5v5M3 14v5h5m11-5v5h-5",
    folder: "M2 6h7l2 2h9v10H2z",
    search: "M15 9a5 5 0 1 1-10 0 5 5 0 0 1 10 0zm-1 4 5 5",
    wifi: "M3 8a13 13 0 0 1 16 0M6 11a8 8 0 0 1 10 0m-7 3a3 3 0 0 1 4 0m-2 3h.01",
    audio: "M3 9h4l4-4v12l-4-4H3z m11-1a4 4 0 0 0 0 6m2-8a7 7 0 0 1 0 10"
  };
  const miniSizes = { small: "480 × 270", medium: "640 × 360", large: "960 × 540", normal: "" };
  const positions = { topLeft: [0, 0], topRight: [100, 0], center: [50, 50], bottomLeft: [0, 100], bottomRight: [100, 100] };
  const ratios = { "64:9": [64, 9], "16:3": [16, 3], "32:9": [32, 9], customDimensions: [1920, 800] };
  const dimensions = [[1920, 800], [2560, 1080], [1600, 900]];
  const desktop = [2560, 1440];
  const nativeWindow = [1280, 720];
  const displayNames = { "01": "gaming", "02": "secondary" };
  const nativeMode = "1920 × 1080";
  const nativeRefresh = { "01": "144", "02": "60" };
  const resolutions = ["1440 × 1080", "1280 × 960", "1280 × 1024"];
  const displayAspect = { [nativeMode]: "16:9", [resolutions[0]]: "4:3", [resolutions[1]]: "4:3", [resolutions[2]]: "5:4" };
  const sizeText = ([width, height]) => `${width} × ${height}`;
  const label = (key) => `<span data-ws-text="${key}"></span>`;
  const icon = (path) => `<svg viewBox="0 0 22 22" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true"><path d="${path}"/></svg>`;
  const action = (key, attrs, graphic = "") => `<button type="button" class="ws-button" ${attrs}>${graphic}${label(key)}</button>`;
  const caption = (key) => `<p class="ws-caption" data-ws-text="${key}"></p>`;
  const combo = (key) => `<kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>${key}</kbd>`;
  const chrome = (name) => `<span class="sc-titlebar"><span class="sc-game-title">${name}</span><span class="sc-window-controls" aria-hidden="true">− □ ×</span></span>`;
  const taskbar = `<div class="sc-taskbar" aria-hidden="true"><i class="sc-win-icon"></i><div class="sc-task-search">${icon(icons.search)}${label("search")}</div><div class="sc-task-apps">${icon(icons.folder)}${icon(icons.display)}${icon(icons.playtogether)}</div><div class="sc-task-tray">${icon(icons.wifi)}${icon(icons.audio)}<time>10:42</time></div></div>`;
  const art = (mode = "still", content = "") => `<span class="sc-viewport" data-scene="${mode}">${content}</span>`;
  const tabs = (items, group) => `<div class="ws-tabs ws-${group}" role="tablist" data-ws-aria="${group}">
    ${items.map((key) => `<button type="button" role="tab" id="ws-tab-${key}" aria-controls="ws-panel-${key}" data-${group}="${key}"${group === "features" ? ' class="ws-feature-tab"' : ""}>
      ${group === "games" ? `${icon(icons[key])}${label(key)}` : `<span class="ws-feature-icon" aria-hidden="true">${icon(icons[key])}</span><span class="ws-feature-copy"><span class="ws-feature-name" data-ws-text="${key}"></span><span class="ws-feature-sub" data-ws-text="${key}Sub"></span></span>`}</button>`).join("")}
    </div>`;
  const panel = (key, content, classes = "") => `<div class="ws-panel${classes}" id="ws-panel-${key}" role="tabpanel" aria-labelledby="ws-tab-${key}">${content}</div>`;
  const panelHead = (title, intro, accent) => `<div class="ws-panel-head">
    <h3>${label(title)}${accent ? ` <em data-ws-text="${accent}"></em>` : ""}</h3>
    <p class="ws-panel-desc" data-ws-text="${intro}"></p></div>`;
  const meta = (points, note) => `<div class="ws-meta-footer">
    <dl class="ws-points">${points.map(([term, description]) => `<div><dt data-ws-text="${term}"></dt><dd data-ws-text="${description}"></dd></div>`).join("")}</dl>${caption(note)}</div>`;
  const cards = (points) => `<dl class="ws-cards">${points.map(([term, description, graphic]) => `<div><dt>${icon(icons[graphic])}${label(term)}</dt><dd data-ws-text="${description}"></dd></div>`).join("")}</dl>`;
  const toolbar = (status, actions, attrs = 'class="ws-actions"') => `<div class="ws-toolbar"><div class="ws-status-cluster">${status}</div><div ${attrs}>${actions}</div></div>`;
  const canvas = (content) => `<div class="ws-canvas">${content}</div>`;
  const toggle = (id, checked = false) => `<span class="ws-toggle-switch"><input type="checkbox" id="${id}"${checked ? " checked" : ""}><span class="ws-toggle-track" aria-hidden="true"></span></span>`;
  const numberFields = (area, [width, height]) => `<div class="ws-fields">
    <label>${label(area === "custom" ? "widthShort" : "width")}<input type="number" id="ws-${area}-width" data-ws-aria="width" min="320" max="7680" step="1" required value="${width}"></label>
    <label>${label(area === "custom" ? "heightShort" : "height")}<input type="number" id="ws-${area}-height" data-ws-aria="height" min="180" max="4320" step="1" required value="${height}"></label>
    </div>`;
  const select = (key, options) => `<label>${label(key)}<select id="ws-val-${key}">${options.map((option) => `<option>${option}</option>`).join("")}</select></label>`;

  function init() {
    const root = document.querySelector("[data-workspace-root]");
    if (!root || window.PTVWorkspace) return;
    const landscape = document.getElementById("sc-landscape");
    const reduced = matchMedia("(prefers-reduced-motion: reduce)");
    const compact = matchMedia("(max-width: 860px)");
    const state = {
      game: "playtogether", feature: "mini-mode", lang: "",
      mini: { size: "medium", position: positions.bottomRight, last: positions.bottomRight, magnetic: true },
      frame: { holding: false, optIn: false },
      focus: { mode: "free", lastLocked: "game" },
      wide: { ratio: "64:9", custom: [...ratios.customDimensions] },
      valorant: { selected: "01", resolution: resolutions[0], refresh: "144", applied: null },
      custom: { current: [...nativeWindow], target: [...dimensions[0]], borderless: false }
    };

    const smartSnap = SMART_SNAP_ENABLED ? `<div class="ws-snap">
      ${action("position", 'id="ws-position" aria-expanded="false" aria-controls="ws-snap-panel"', icon(icons.position))}
      <div id="ws-snap-panel" class="ws-snap-panel" role="group" aria-labelledby="ws-snap-title" hidden>
        <div class="ws-snap-head">${icon(icons.position)}<strong id="ws-snap-title" data-ws-text="smartSnap"></strong><button type="button" class="ws-snap-close" id="ws-snap-close" data-ws-aria="close">×</button></div>
        <div class="ws-snap-monitor"><div class="ws-snap-screen">
          ${Object.entries(positions).map(([key, [x, y]]) => action(key, `data-position="${key}"`, icon(`M2 4h18v14H2z M${4 + x * .1} ${6 + y * .07}h5v3h-5z`))).join("")}
        </div><div class="ws-snap-stand" aria-hidden="true"></div></div>
        <button type="button" class="ws-button ws-snap-last" data-position="last">${icon(icons.last)}${label("last")}</button>
        <div class="ws-snap-magnetic"><label class="ws-toggle-row">${label("magnetic")}${toggle("ws-magnetic", true)}</label><p class="ws-snap-magnetic-desc" data-ws-text="magneticDesc"></p></div>
      </div></div>` : "";
    const wide = panelHead("wideTitle", "wideIntro") + canvas(`
      <div class="ws-ratio-stage" data-motion><span class="ws-ratio-corner ws-corner-tl mono">${sizeText(desktop)}</span><div id="ws-ratio-view">${art("motion")}</div><span id="ws-ratio-mark" class="mono" role="status"></span></div>`) + `<div class="ws-toolbar">
      <div class="ws-actions" role="group" data-ws-aria="widePresets">${Object.keys(ratios).map((ratio) => ratio === "customDimensions" ? action(ratio, `data-ratio="${ratio}"`, icon(icons[ratio])) : `<button type="button" class="ws-button" data-ratio="${ratio}">${icon(icons[ratio])}<span>${ratio}</span></button>`).join("")}</div>
      <a href="#compare" class="ws-compare">${label("compare")} <span aria-hidden="true">↗</span></a>
      <div id="ws-wide-fields" hidden>${numberFields("wide", state.wide.custom)}</div></div>`
      + meta([["widePresets", "widePresetsNote"], ["customDimensions", "wideCustomNote"]], "wideCaption");

    const mini = panelHead("miniTitle", "miniIntro", "miniAccent") + canvas(`
      <div class="sc-desktop ws-mini-stage" id="mini-stage" data-size="${state.mini.size}" data-motion${SMART_SNAP_ENABLED ? " data-snap-enabled" : ""}>
        <div class="sc-editor" aria-hidden="true">
          ${chrome(label("editor"))}
          <div class="sc-editor-body"><div class="sc-sidebar"><b data-ws-text="files"></b><ul>${["notes", "assets", "design", "references"].map((key) => `<li>${icon(icons.folder)}${label(key)}</li>`).join("")}</ul></div>
            <div class="sc-document"><b data-ws-text="notes"></b><div class="sc-notes-section" data-ws-text="overview"></div><span></span><span></span><span></span>
              <div class="sc-notes-section" data-ws-text="checklist"></div><ul>${["notesOutline", "notesAssets", "notesReview", "notesExport"].map((key, index) => `<li><i${index < 2 ? ' class="is-checked"' : ""}></i>${label(key)}</li>`).join("")}</ul>
              <div class="sc-editor-code"><span></span><span></span><span></span></div></div>
          </div>
        </div>${taskbar}
        <button type="button" class="sc-mini-window" data-ws-aria="focusGame">
          ${chrome(label("playtogether"))}${art("motion", '<span class="sc-pointer" aria-hidden="true"></span>')}
        </button>
      </div>`) + toolbar(`<span class="ws-pill ws-pill-accent" id="mini-status" role="status">${icon(icons.pinned)}<span></span></span>
        <span class="ws-pill ws-pill-mono mono" id="mini-dimensions"></span><span class="ws-keycaps" data-ws-aria="miniHotkey">${combo("M")}</span><span class="ws-divider" aria-hidden="true"></span>`, `
        ${Object.entries(miniSizes).filter(([, dimensions]) => dimensions).map(([size, dimensions]) => `<button type="button" class="ws-button" data-mini-size="${size}">${label(size)}<small class="mono">${dimensions}</small></button>`).join("")}
        ${action("restore", 'data-mini-size="normal"', icon(icons.restore))}${smartSnap}`, 'class="ws-actions ws-mini-actions" role="group" data-ws-aria="miniControls"')
      + meta([["miniInput", "miniInputNote"], ["miniWindow", "miniWindowNote"]], "miniCaption");

    const frame = panelHead("frameTitle", "frameIntro", "frameAccent") + `<div class="ws-frame-layout">
      ${cards([["frameControl", "frameControlNote", "key"], ["frameRelease", "frameReleaseNote", "restore"], ["frameRecovery", "frameRecoveryNote", "shield"]])}` + canvas(`
      <div id="fh-preview" data-motion>
        <button type="button" class="sc-frame-window" id="fh-demo-window">
          ${chrome(label("playtogether"))}${art("motion", '<span class="sc-hold-overlay" hidden aria-hidden="true"><span class="sc-badge">Ⅱ</span></span>')}
        </button>
      </div>`) + `</div>` + toolbar(`<span class="ws-keycaps">${label("frameHotkey")} <kbd>&#96;</kbd></span><span class="ws-divider" aria-hidden="true"></span>`, `
        <button type="button" class="ws-button" id="fh-demo-toggle" aria-keyshortcuts="&#96;"><span></span></button>
        <span class="ws-pill" id="fh-demo-status-text" role="status"></span><span class="ws-divider" aria-hidden="true"></span>
        <span class="ws-keycaps">${label("emergency")} ${combo("R")}</span>
        <button type="button" class="ws-button" id="fh-motion-opt-in" hidden></button>`)
      + caption("frameCaption");

    const focus = panelHead("focusTitle", "focusIntro", "focusAccent") + `<div class="ws-frame-layout">
      ${cards([["focusManual", "focusManualNote", "key"], ["focusBounds", "focusBoundsNote", "focus-mode"], ["focusWatchdog", "focusWatchdogNote", "shield"]])}` + canvas(`
      <div class="sc-desktop ws-focus-stage" id="focus-preview" data-focus-mode="free" data-motion>
        <div class="sc-editor" aria-hidden="true">
          ${chrome(label("editor"))}
          <div class="sc-editor-body"><div class="sc-sidebar"><b data-ws-text="files"></b><ul>${["notes", "assets", "design", "references"].map((key) => `<li>${icon(icons.folder)}${label(key)}</li>`).join("")}</ul></div>
            <div class="sc-document"><b data-ws-text="notes"></b><div class="sc-notes-section" data-ws-text="overview"></div><span></span><span></span><span></span></div>
          </div>
        </div>${taskbar}
        <div class="ws-focus-monitor-bounds" aria-hidden="true"></div>
        <div class="sc-focus-window">
          ${chrome(label("playtogether"))}${art("motion", '<span class="ws-focus-client-bounds" aria-hidden="true"></span>')}
        </div>
        <span class="ws-focus-cursor" id="ws-focus-cursor" aria-hidden="true">
          <svg viewBox="0 0 20 20" fill="none"><path d="M4 2.5L15.5 10.5L10 11.6L12.4 16.8L10.2 17.8L7.8 12.6L4 15.8V2.5Z" fill="#E9EEF4" stroke="#0D1014" stroke-width="1.4" stroke-linejoin="round"/></svg>
        </span>
        <span class="ws-stage-corner ws-corner-tr mono" id="ws-focus-bounds-readout"></span>
      </div>`) + `</div>` + toolbar(`<span class="ws-pill" id="ws-focus-status" role="status"></span>
        <span class="ws-keycaps">${label("focusHotkey")} ${combo("F")}</span><span class="ws-divider" aria-hidden="true"></span>
        <span class="ws-keycaps">${label("emergency")} ${combo("R")}</span>`, `
        ${action("focusFree", 'data-focus-mode="free"')}
        ${action("focusGame", 'data-focus-mode="game"')}
        ${action("focusMonitor", 'data-focus-mode="monitor"')}`, 'class="ws-actions" role="group" data-ws-aria="focusControls"')
      + caption("focusCaption");

    const valTiles = [["selected", "selectedDisplay", "display"], ["current", "currentResolution", "wide-view"], ["target", "targetResolution", "customDimensions"], ["refresh", "refresh", "speed"], ["unaffected", "unaffected", "display"]];
    const valorant = `<div class="ws-intro-column">${panelHead("valTitle", "valIntro", "valAccent")}
      ${cards([["displays", "displayNote", "display"], ["valMode", "valModeNote", "speed"], ["valRestore", "valRestoreNote", "restore"], ["gpu", "gpuNote", "chip"]])}</div><div class="ws-playground">` + canvas(`
      <div class="sc-displays" role="group" data-ws-aria="displays">
        ${Object.entries(displayNames).map(([id, name]) => `<button type="button" class="sc-monitor" data-monitor="${id}">
          <span class="sc-bezel">${art()}</span><span class="sc-stand" aria-hidden="true"></span>
           <span class="sc-monitor-name"><span class="mono">${label("monitor")} ${id}</span> — ${label(name)}</span><span class="sc-monitor-mode mono"></span>
          <span class="sc-monitor-badges"><span class="sc-badge sc-selected" data-ws-text="selected"></span><span class="sc-badge sc-applied" data-ws-text="applied"></span><span class="sc-badge sc-unchanged" data-ws-text="unchanged"></span></span>
        </button>`).join("")}
       </div>`) + toolbar(`<strong class="ws-toolbar-label" data-ws-text="displayConfig"></strong>`, `
        <div class="ws-fields">${select("resolution", resolutions)}${select("refresh", ["144", "165", "240"].map((rate) => `${rate} Hz`))}</div>
        ${action("apply", 'id="sc-monitor-apply"')}${action("restore", 'id="sc-monitor-restore"')}${action("keep", 'id="ws-val-keep" hidden')}`)
       + `<section class="ws-val-summary"><header><h4 data-ws-text="configSummary"></h4><span class="ws-pill ws-rollback" data-ws-text="rollback"></span>
           <div id="ws-val-status"><span role="status"></span><span class="mono" role="timer" hidden></span></div></header>
         <dl class="ws-val-grid" aria-live="polite">
           ${valTiles.map(([key, title, graphic]) => `<div><dt>${icon(icons[graphic])}${label(title)}</dt><dd><strong class="mono" id="ws-val-read-${key}"></strong><small id="ws-val-sub-${key}"></small></dd></div>`).join("")}
         </dl></section>${caption("monitorCaption")}</div>`;

    const custom = `<div class="ws-intro-column">${panelHead("customTitle", "customIntro", "customAccent")}
      ${cards([["windowSelector", "windowSelectorNote", "custom"], ["customDimensions", "dimensionsNote", "customDimensions"], ["borderless", "borderlessNote", "borderless"], ["displayMode", "displayModeNote", "speed"], ["focus-mode", "customFocusNote", "focus-mode"], ["restore", "customRestoreNote", "restore"]])}</div><div class="ws-playground">` + canvas(`
       <div class="sc-desktop ws-custom-stage" aria-hidden="true">
         <span class="ws-stage-corner ws-corner-tl mono">${sizeText(desktop)}</span>
         <div id="ws-custom-window">${chrome(label("sampleWindow"))}<div class="ws-sample-body"><span></span>${art()}</div></div>
        <div id="ws-custom-outline"><span class="sc-dimension-width mono"></span><span class="sc-dimension-height mono"></span></div>
      </div>`) + `<div class="ws-toolbar ws-custom-bar">
       <div class="ws-actions ws-custom-presets" role="group" data-ws-aria="customControls">${label("presets")}
        ${dimensions.map((size, i) => `<button type="button" class="ws-button mono" data-custom-preset="${i}">${sizeText(size)}</button>`).join("")}</div>
      <form id="ws-custom-form" class="ws-actions">
        ${numberFields("custom", state.custom.target)}
        <label class="ws-toggle-row">${label("borderlessShort")}${toggle("ws-custom-borderless")}</label>
         <div class="ws-custom-actions"><button type="submit" class="ws-button">${label("apply")}</button>${action("restore", 'id="ws-custom-restore"')}</div>
       </form></div><div class="ws-custom-readout" role="status"><span>${label("current")} <b class="mono" id="ws-custom-current"></b></span><span>${label("target")} <b class="mono" id="ws-custom-target"></b></span></div>${caption("customCaption")}</div>`;

    root.setAttribute("aria-labelledby", "ws-heading");
    root.innerHTML = `<header class="ws-header">
        <p class="ws-eyebrow" data-ws-text="eyebrow"></p>
        <h2 id="ws-heading">${label("title")} <em data-ws-text="titleAccent"></em></h2>
        <p class="ws-intro">${label("introLead")} <strong data-ws-text="introStrong"></strong></p>
      </header>
      <div class="ws-shell">${tabs(games, "games")}
        <div class="ws-stack ws-game-stack">
          ${panel("playtogether", `<div class="ws-pt-layout"><aside class="ws-sidebar">
            <p class="ws-sidebar-title" data-ws-text="featuresTitle"></p>${tabs(features, "features")}
            <div class="ws-sidebar-foot"><span class="mono">Windows x64</span> · ${label("interactiveDemo")}</div></aside>
            <div class="ws-main"><div class="ws-stack">${panel("wide-view", wide, " ws-main-panel")}${panel("mini-mode", mini, " ws-main-panel")}${panel("frame-hold", frame, " ws-main-panel")}${panel("focus-mode", focus, " ws-main-panel")}</div></div></div>`)}
          ${panel("valorant", `<div class="ws-wide-layout">${valorant}</div>`, " ws-main-panel")}
          ${panel("custom", `<div class="ws-wide-layout">${custom}</div>`, " ws-main-panel")}
        </div>
      </div>`;

    const find = (selector) => root.querySelector(selector);
    const all = (selector) => [...root.querySelectorAll(selector)];
    const id = (name) => document.getElementById(name);
    const featureTabs = find(".ws-features");
    const updateFeatureOrientation = () => featureTabs.setAttribute("aria-orientation", compact.matches ? "horizontal" : "vertical");
    const text = (key) => copy[key][state.lang === "en" ? 1 : 0];
    const pressed = (node, value) => node.setAttribute("aria-pressed", String(value));
    const miniStage = id("mini-stage");
    const gameWindow = find(".sc-mini-window");
    const wideStage = find(".ws-ratio-stage");
    const frameStage = id("fh-preview");
    const frameWindow = id("fh-demo-window");
    const frameKey = id("fh-demo-toggle");
    const focusStage = id("focus-preview");
    const focusCursor = id("ws-focus-cursor");
    const motionButton = id("fh-motion-opt-in");
    const positionButton = id("ws-position");
    const snap = id("ws-snap-panel");
    const keepButton = id("ws-val-keep");
    const monitorStatus = find('#ws-val-status [role="status"]');
    const monitorCountdown = find('#ws-val-status [role="timer"]');
    let rollbackTimer;
    let rollbackAt = 0;
    let rolledBack = false;

    if (landscape) all("[data-scene]").forEach((viewport) => viewport.prepend(landscape.content.cloneNode(true)));

    const inView = new Set();
    const motionStages = [miniStage, frameStage, focusStage, wideStage];
    function active(feature) {
      return state.game === "playtogether" && state.feature === feature;
    }

    function updateMotion() {
      const paused = document.hidden || !inView.has(root);
      if (paused) root.dataset.wsPaused = "true";
      else delete root.dataset.wsPaused;
      const visible = (stage) => !paused && inView.has(stage);
      miniStage.classList.toggle("sc-running", active("mini-mode") && visible(miniStage) && !reduced.matches);
      frameStage.classList.toggle("sc-running", active("frame-hold") && visible(frameStage) && !state.frame.holding && (!reduced.matches || state.frame.optIn));
      focusStage.classList.toggle("sc-running", active("focus-mode") && visible(focusStage) && !reduced.matches);
      wideStage.classList.toggle("sc-running", active("wide-view") && visible(wideStage) && !reduced.matches);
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

    function canonicalHash() {
      if (state.game === "valorant") return "#monitor-picker";
      if (state.game === "custom") return "#custom-game";
      return `#${state.feature}`;
    }

    function syncHash() {
      const target = canonicalHash();
      if (location.hash !== target) history.pushState(null, "", target);
    }

    function setGame(game, sync = false) {
      if (!games.includes(game)) return;
      if (state.game !== game) {
        state.game = game;
        updateTabs();
      }
      if (sync) syncHash();
    }

    function setFeature(feature, sync = false) {
      if (!features.includes(feature)) return;
      if (!active(feature)) {
        state.game = "playtogether";
        state.feature = feature;
        updateTabs();
      }
      if (sync) syncHash();
    }

    function openFromHash(hash = location.hash, scroll = true) {
      switch (hash) {
        case "#wide-view": setFeature("wide-view", false); break;
        case "#mini-mode": setFeature("mini-mode", false); break;
        case "#frame-hold": setFeature("frame-hold", false); break;
        case "#focus-mode": setFeature("focus-mode", false); break;
        case "#monitor-picker":
        case "#valorant": setGame("valorant", false); break;
        case "#custom-game": setGame("custom", false); break;
        case "#features": break;
        default: return false;
      }
      if (scroll) {
        window.PTVNav?.lockReveal(750);
        root.scrollIntoView({ behavior: reduced.matches ? "instant" : "smooth", block: "start" });
      }
      return true;
    }

    function renderMini() {
      const { size, position } = state.mini;
      miniStage.dataset.size = size;
      miniStage.style.setProperty("--mini-x", position[0]);
      miniStage.style.setProperty("--mini-y", position[1]);
      all("[data-mini-size]").forEach((button) => pressed(button, button.dataset.miniSize === size));
      const normal = size === "normal";
      const status = id("mini-status");
      status.querySelector("svg").toggleAttribute("hidden", normal);
      status.querySelector("span").textContent = text(normal ? "normal" : "pinned");
      const dimensions = id("mini-dimensions");
      dimensions.textContent = miniSizes[size];
      dimensions.hidden = normal;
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
      delete root.dataset.smartSnapOpen;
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
      const status = id("fh-demo-status-text");
      status.textContent = text(holding ? "holding" : "ready");
      status.classList.toggle("is-holding", holding);
      status.classList.toggle("is-ready", !holding);
      motionButton.textContent = text(optIn ? "stopMotion" : "playMotion");
      motionButton.hidden = !reduced.matches;
      pressed(motionButton, optIn);
    }

    function setHolding(holding) {
      state.frame.holding = holding;
      renderFrame();
      updateMotion();
    }

    const focusBounds = {
      free: [4, 96, 4, 90],
      game: [24, 76, 22, 76],
      monitor: [2, 98, 2, 98]
    };

    function clampFocusCursor(xPct, yPct) {
      const [minX, maxX, minY, maxY] = focusBounds[state.focus.mode] || focusBounds.free;
      const x = Math.max(minX, Math.min(maxX, xPct));
      const y = Math.max(minY, Math.min(maxY, yPct));
      focusCursor.style.setProperty("--cursor-x", `${x.toFixed(1)}%`);
      focusCursor.style.setProperty("--cursor-y", `${y.toFixed(1)}%`);
    }

    function renderFocus() {
      const { mode } = state.focus;
      focusStage.dataset.focusMode = mode;
      all("[data-focus-mode]").forEach((button) => pressed(button, button.dataset.focusMode === mode));
      const status = id("ws-focus-status");
      const statusKey = mode === "game" ? "focusStatusGame" : mode === "monitor" ? "focusStatusMonitor" : "focusStatusFree";
      status.textContent = text(statusKey);
      status.dataset.state = mode === "free" ? "ready" : "pinned";
      const boundsKey = mode === "game" ? "focusBoundsGame" : mode === "monitor" ? "focusBoundsMonitor" : "focusBoundsFree";
      id("ws-focus-bounds-readout").textContent = text(boundsKey);
      clampFocusCursor(52, 50);
    }

    function setFocusMode(mode) {
      if (!["free", "game", "monitor"].includes(mode)) return;
      if (mode !== "free") state.focus.lastLocked = mode;
      state.focus.mode = mode;
      renderFocus();
    }

    function renderWide() {
      const { ratio, custom: customSize } = state.wide;
      const isCustom = ratio === "customDimensions";
      const [width, height] = isCustom ? customSize : ratios[ratio];
      id("ws-ratio-view").style.setProperty("--ratio", width / height);
      const target = isCustom ? customSize : [desktop[0], desktop[0] * height / width];
      id("ws-ratio-mark").textContent = `${isCustom ? (width / height).toFixed(2) + ":1" : ratio} · ${sizeText(target)} px`;
      id("ws-wide-fields").hidden = !isCustom;
      all("[data-ratio]").forEach((button) => pressed(button, button.dataset.ratio === ratio));
    }

    function renderValorant() {
      const { selected, resolution, refresh, applied } = state.valorant;
      const displayName = (code) => `${text("monitor")} ${code}`;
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
        button.querySelector(".sc-unchanged").hidden = selectedDisplay || activeSession;
        button.querySelector(".sc-monitor-mode").textContent = `${mode} · ${rate} Hz`;
        const [width, height] = mode.split(" × ").map(Number);
        button.style.setProperty("--display-stretch", (16 / 9) / (width / height));
      });
      const [currentResolution, currentRefresh] = current(selected);
      const unchanged = (applied?.monitor ?? selected) === "01" ? "02" : "01";
      const readout = {
        selected: [displayName(selected), text(displayNames[selected])],
        current: [currentResolution, `(${displayAspect[currentResolution]}) · ${currentRefresh} Hz`],
        target: [resolution, `(${displayAspect[resolution]})`],
        refresh: [`${refresh} Hz`, text("target")],
        unaffected: [displayName(unchanged), `${nativeMode} · ${nativeRefresh[unchanged]} Hz`]
      };
      Object.entries(readout).forEach(([key, [value, sub]]) => {
        id(`ws-val-read-${key}`).textContent = value;
        id(`ws-val-sub-${key}`).textContent = sub;
      });
      id("sc-monitor-apply").disabled = !!applied;
      id("sc-monitor-restore").disabled = !applied;
      keepButton.hidden = !applied?.pending;
      monitorStatus.textContent = applied?.pending ? text("confirm") : rolledBack ? text("rolledBack") : "";
      monitorCountdown.hidden = !applied?.pending;
      id("ws-val-status").hidden = !applied?.pending && !rolledBack;
    }

    function tickMonitor() {
      const remaining = rollbackAt - Date.now();
      if (remaining <= 0) return restoreMonitor(true);
      monitorCountdown.textContent = `${Math.ceil(remaining / 1000)} s`;
      rollbackTimer = setTimeout(tickMonitor, remaining % 1000 || 1000);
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
      node.style.setProperty("--window-width", `${100 * width * scale / desktop[0]}%`);
      node.style.setProperty("--window-height", `${100 * height * scale / desktop[1]}%`);
    }

    function renderCustom() {
      const { current, target, borderless } = state.custom;
      const scale = .86 * Math.min(1, desktop[0] / Math.max(current[0], target[0]), desktop[1] / Math.max(current[1], target[1]));
      drawCustomWindow(id("ws-custom-window"), current, scale);
      drawCustomWindow(id("ws-custom-outline"), target, scale);
      id("ws-custom-window").toggleAttribute("data-borderless", borderless);
      id("ws-custom-current").textContent = sizeText(current);
      id("ws-custom-target").textContent = sizeText(target);
      find(".sc-dimension-width").textContent = `${target[0]} px`;
      find(".sc-dimension-height").textContent = `${target[1]} px`;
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
      renderFocus();
      renderValorant();
    }

    function fieldPair(area) {
      return [id(`ws-${area}-width`), id(`ws-${area}-height`)];
    }

    root.addEventListener("keydown", (event) => {
      const tab = event.target.closest('[role="tab"]');
      if (!tab) return;
      const previous = event.key === "ArrowLeft" || (tab.dataset.features && event.key === "ArrowUp");
      const following = event.key === "ArrowRight" || (tab.dataset.features && event.key === "ArrowDown");
      if (!previous && !following && !["Home", "End"].includes(event.key)) return;
      const peers = [...tab.parentElement.querySelectorAll('[role="tab"]')];
      const index = peers.indexOf(tab);
      const next = event.key === "Home" ? 0 : event.key === "End" ? peers.length - 1
        : (index + (previous ? -1 : 1) + peers.length) % peers.length;
      event.preventDefault();
      peers[next].click();
      peers[next].focus({ preventScroll: true });
    });

    root.addEventListener("click", (event) => {
      const button = event.target.closest("button");
      if (!button) return;
      const { games: game, features: feature, miniSize, position, ratio, monitor, customPreset, focusMode } = button.dataset;
      if (game) setGame(game, true);
      if (feature) setFeature(feature, true);
      if (focusMode) setFocusMode(focusMode);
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
        const { top, bottom } = positionButton.closest(".ws-toolbar").getBoundingClientRect();
        const above = top - (document.querySelector(".nav-wrap")?.getBoundingClientRect().bottom ?? 0);
        const below = window.innerHeight - bottom;
        snap.toggleAttribute("data-below", below > above);
        snap.style.setProperty("--snap-room", `${Math.max(0, Math.max(above, below) - 16)}px`);
        snap.hidden = false;
        root.dataset.smartSnapOpen = "true";
        positionButton.setAttribute("aria-expanded", "true");
        (snap.querySelector('[aria-pressed="true"]') ?? snap.querySelector("[data-position]")).focus({ preventScroll: true });
      });
      id("ws-snap-close").addEventListener("click", () => closeSnap());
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
        state.mini.position = drag.position.map((value, axis) =>
          Math.max(0, Math.min(100, value + 100 * (point[axis] - drag.from[axis]) / Math.max(1, drag.room[axis]))));
        renderMini();
      });
      titlebar.addEventListener("pointerup", (event) => {
        if (drag?.pointer !== event.pointerId) return;
        miniStage.removeAttribute("data-dragging");
        moveMini(state.mini.position.map((value) => {
          if (!state.mini.magnetic) return value;
          if (value < 8) return 0;
          return value > 92 ? 100 : value;
        }));
        drag = null;
      });
      titlebar.addEventListener("lostpointercapture", () => {
        if (drag) {
          state.mini.position = drag.position;
          renderMini();
        }
        drag = null;
        miniStage.removeAttribute("data-dragging");
      });
    }

    focusStage.addEventListener("pointermove", (event) => {
      const rect = focusStage.getBoundingClientRect();
      if (!rect.width || !rect.height) return;
      clampFocusCursor(100 * (event.clientX - rect.left) / rect.width, 100 * (event.clientY - rect.top) / rect.height);
    });

    document.addEventListener("keydown", (event) => {
      if (event.defaultPrevented || event.isComposing) return;
      if (event.key === "Escape" && snap && !snap.hidden) {
        event.preventDefault();
        closeSnap();
        return;
      }
      const target = event.target;
      const editing = target instanceof HTMLElement && (target.matches("input, select, textarea") || target.isContentEditable);
      if (document.hidden || event.repeat || editing) return;
      if (active("frame-hold") && inView.has(frameStage)) {
        if (event.key === "`" && !event.ctrlKey && !event.altKey && !event.metaKey && !event.shiftKey) {
          event.preventDefault();
          setHolding(!state.frame.holding);
        } else if (event.ctrlKey && event.altKey && !event.metaKey && !event.shiftKey && event.key.toLowerCase() === "r") {
          event.preventDefault();
          setHolding(false);
        }
      } else if (active("focus-mode") && inView.has(focusStage)) {
        if (event.ctrlKey && event.altKey && !event.metaKey && !event.shiftKey && event.key.toLowerCase() === "f") {
          event.preventDefault();
          setFocusMode(state.focus.mode === "free" ? state.focus.lastLocked : "free");
        } else if (event.ctrlKey && event.altKey && !event.metaKey && !event.shiftKey && event.key.toLowerCase() === "r") {
          event.preventDefault();
          setFocusMode("free");
        }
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
      rollbackAt = Date.now() + 15_000;
      tickMonitor();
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
      [root, ...motionStages].forEach((target) => observer.observe(target));
    } else {
      inView.add(root);
      motionStages.forEach((stage) => inView.add(stage));
    }

    window.PTVWorkspace = { setGame, setFeature, applyLang, openFromHash, getState: () => structuredClone(state) };
    document.addEventListener("ptv:langchange", (event) => applyLang(event.detail?.lang));
    document.addEventListener("visibilitychange", updateMotion);
    window.addEventListener("hashchange", () => openFromHash(location.hash, true));
    window.addEventListener("popstate", () => openFromHash(location.hash, false));
    compact.addEventListener("change", updateFeatureOrientation);
    reduced.addEventListener("change", () => {
      state.frame.optIn = false;
      renderFrame();
      updateMotion();
    });
    applyLang(document.documentElement.lang === "en" ? "en" : "vi");
    updateFeatureOrientation();
    updateTabs();
    renderWide();
    renderCustom();
    openFromHash();
  }

  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init, { once: true });
  else init();
})();
