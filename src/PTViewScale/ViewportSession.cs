using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows.Input;

readonly record struct HotkeyBinding(uint Modifiers, uint VirtualKey, string CanonicalText)
{
    internal const uint ModAlt = 0x0001;
    internal const uint ModControl = 0x0002;
    internal const uint ModShift = 0x0004;
    internal const uint ModNoRepeat = 0x4000;
    internal const uint VkOem3 = 0xC0;
    internal const uint VkSpace = 0x20;
    internal const string DefaultToggleText = "Ctrl+Alt+Z";
    internal const string DefaultRestoreText = "Ctrl+Alt+R";
    internal const string DefaultFrameHoldText = "`";
    internal const string DefaultMiniModeText = "Ctrl+Alt+M";
    internal const string DefaultFocusModeText = "Ctrl+Alt+F";
    internal const string DefaultQuickCommandText = "Ctrl+Alt+Space";

    internal static readonly HotkeyBinding DefaultToggle = new(ModControl | ModAlt, 'Z', DefaultToggleText);
    internal static readonly HotkeyBinding DefaultRestore = new(ModControl | ModAlt, 'R', DefaultRestoreText);
    internal static readonly HotkeyBinding DefaultFrameHold = new(0, VkOem3, DefaultFrameHoldText);
    internal static readonly HotkeyBinding DefaultMiniMode = new(ModControl | ModAlt, 'M', DefaultMiniModeText);
    internal static readonly HotkeyBinding DefaultFocusMode = new(ModControl | ModAlt, 'F', DefaultFocusModeText);
    internal static readonly HotkeyBinding DefaultQuickCommand = new(ModControl | ModAlt, VkSpace, DefaultQuickCommandText);

    internal uint RegisterModifiers => Modifiers | ModNoRepeat;

    internal string[] Keycaps
    {
        get
        {
            var parts = new List<string>(4);
            if ((Modifiers & ModControl) != 0) parts.Add("Ctrl");
            if ((Modifiers & ModAlt) != 0) parts.Add("Alt");
            if ((Modifiers & ModShift) != 0) parts.Add("Shift");
            parts.Add(FormatKey(VirtualKey));
            return [.. parts];
        }
    }

    internal static bool TryParse(string? text, out HotkeyBinding binding) =>
        TryParseCore(text, out binding, allowSingleKey: false);

    internal static bool TryParseFrameHold(string? text, out HotkeyBinding binding) =>
        TryParseCore(text, out binding, allowSingleKey: true);

    static bool TryParseCore(string? text, out HotkeyBinding binding, bool allowSingleKey)
    {
        binding = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var tokens = text.Split('+', StringSplitOptions.TrimEntries);
        if (tokens.Length < (allowSingleKey ? 1 : 2) || tokens.Any(string.IsNullOrEmpty)) return false;

        uint mods = 0;
        uint vk = 0;
        foreach (string token in tokens)
        {
            if (token.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || token.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                if ((mods & ModControl) != 0) return false;
                mods |= ModControl;
            }
            else if (token.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                if ((mods & ModAlt) != 0) return false;
                mods |= ModAlt;
            }
            else if (token.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                if ((mods & ModShift) != 0) return false;
                mods |= ModShift;
            }
            else
            {
                if (vk != 0 || !TryParseKeyToken(token, out vk, allowOem3: allowSingleKey)) return false;
            }
        }

        if ((!allowSingleKey && mods == 0) || vk == 0) return false;
        binding = Create(mods, vk);
        return true;
    }

    internal static bool IsModifierKey(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.System;

    internal static bool TryFromWpfKey(Key key, ModifierKeys modifiers, out HotkeyBinding binding, bool allowSingleKey = false)
    {
        binding = default;
        if ((modifiers & ModifierKeys.Windows) != 0) return false;

        uint mods = 0;
        if ((modifiers & ModifierKeys.Control) != 0) mods |= ModControl;
        if ((modifiers & ModifierKeys.Alt) != 0) mods |= ModAlt;
        if ((modifiers & ModifierKeys.Shift) != 0) mods |= ModShift;
        if (!allowSingleKey && mods == 0) return false;

        uint vk = key switch
        {
            >= Key.A and <= Key.Z => (uint)('A' + (key - Key.A)),
            >= Key.D0 and <= Key.D9 => (uint)('0' + (key - Key.D0)),
            >= Key.F1 and <= Key.F12 => (uint)(0x70 + (key - Key.F1)),
            Key.Space when mods != 0 => VkSpace,
            Key.Oem3 when allowSingleKey => VkOem3,
            _ => 0
        };
        if (vk == 0) return false;

        binding = Create(mods, vk);
        return true;
    }

    internal static HotkeyBinding NormalizeFrameHold(string? text, HotkeyBinding toggle, HotkeyBinding restore)
    {
        if (TryParseFrameHold(text, out var parsed) && parsed != toggle && parsed != restore)
            return parsed;
        if (DefaultFrameHold != toggle && DefaultFrameHold != restore)
            return DefaultFrameHold;
        return new HotkeyBinding(0, 0x78, "F9");
    }

    internal static HotkeyBinding NormalizeMiniMode(string? text, HotkeyBinding toggle, HotkeyBinding restore, HotkeyBinding frameHold)
    {
        if (TryParse(text, out var parsed) && parsed != toggle && parsed != restore && parsed != frameHold)
            return parsed;
        if (DefaultMiniMode != toggle && DefaultMiniMode != restore && DefaultMiniMode != frameHold)
            return DefaultMiniMode;
        return new HotkeyBinding(ModControl | ModAlt, 'V', "Ctrl+Alt+V");
    }

    internal static HotkeyBinding NormalizeFocusMode(string? text, HotkeyBinding toggle, HotkeyBinding restore, HotkeyBinding frameHold, HotkeyBinding miniMode)
    {
        if (TryParse(text, out var parsed) && parsed != toggle && parsed != restore && parsed != frameHold && parsed != miniMode)
            return parsed;
        if (DefaultFocusMode != toggle && DefaultFocusMode != restore && DefaultFocusMode != frameHold && DefaultFocusMode != miniMode)
            return DefaultFocusMode;
        return new HotkeyBinding(ModControl | ModAlt, 'K', "Ctrl+Alt+K");
    }

    internal static HotkeyBinding NormalizeQuickCommand(string? text, HotkeyBinding toggle, HotkeyBinding restore, HotkeyBinding frameHold, HotkeyBinding miniMode, HotkeyBinding focusMode)
    {
        if (TryParse(text, out var parsed) && parsed != toggle && parsed != restore && parsed != frameHold && parsed != miniMode && parsed != focusMode)
            return parsed;
        if (DefaultQuickCommand != toggle && DefaultQuickCommand != restore && DefaultQuickCommand != frameHold && DefaultQuickCommand != miniMode && DefaultQuickCommand != focusMode)
            return DefaultQuickCommand;
        return new HotkeyBinding(ModControl | ModAlt, 'P', "Ctrl+Alt+P");
    }

    internal static (HotkeyBinding Toggle, HotkeyBinding Restore) NormalizePair(string? toggleText, string? restoreText)
    {
        var toggle = TryParse(toggleText, out var parsedToggle) ? parsedToggle : DefaultToggle;
        var restore = TryParse(restoreText, out var parsedRestore) ? parsedRestore : DefaultRestore;
        if (toggle.Modifiers == restore.Modifiers && toggle.VirtualKey == restore.VirtualKey)
        {
            if (toggle.CanonicalText == DefaultRestoreText)
                toggle = DefaultToggle;
            else
                restore = DefaultRestore;
        }
        return (toggle, restore);
    }

    static HotkeyBinding Create(uint mods, uint vk)
    {
        var parts = new List<string>(4);
        if ((mods & ModControl) != 0) parts.Add("Ctrl");
        if ((mods & ModAlt) != 0) parts.Add("Alt");
        if ((mods & ModShift) != 0) parts.Add("Shift");
        parts.Add(FormatKey(vk));
        return new HotkeyBinding(mods, vk, string.Join('+', parts));
    }

    static bool TryParseKeyToken(string token, out uint vk, bool allowOem3 = false)
    {
        vk = 0;
        if (allowOem3 && (token == DefaultFrameHoldText
            || token.Equals("Oem3", StringComparison.OrdinalIgnoreCase)
            || token.Equals("Backquote", StringComparison.OrdinalIgnoreCase)
            || token.Equals("Tilde", StringComparison.OrdinalIgnoreCase)))
        {
            vk = VkOem3;
            return true;
        }
        if (token.Length == 1)
        {
            char c = char.ToUpperInvariant(token[0]);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                vk = c;
                return true;
            }
            return false;
        }
        if (token.Equals("Space", StringComparison.OrdinalIgnoreCase))
        {
            vk = VkSpace;
            return true;
        }
        if ((token[0] == 'F' || token[0] == 'f') && int.TryParse(token[1..], out int fn) && fn is >= 1 and <= 12)
        {
            vk = (uint)(0x70 + fn - 1);
            return true;
        }
        return false;
    }

    static string FormatKey(uint vk) => vk switch
    {
        VkOem3 => DefaultFrameHoldText,
        VkSpace => "Space",
        >= 'A' and <= 'Z' => ((char)vk).ToString(),
        >= '0' and <= '9' => ((char)vk).ToString(),
        >= 0x70 and <= 0x7B => $"F{vk - 0x70 + 1}",
        _ => "?"
    };
}

static class ViewportSession
{
#if VIEWPORT_FIXTURE
    const string TargetProcess = "PTViewScale.POC";
    const string TargetClass = SelfResizeVerifier.FixtureClassName;
    const string InstanceSuffix = ".Fixture";
#else
    const string TargetProcess = "PlayTogether";
    const string TargetClass = "UnityWndClass";
    const string InstanceSuffix = "";
#endif

    internal const string UiLock = @"Local\PTViewScale.UI" + InstanceSuffix;
    internal const string ShowEventName = @"Local\PTViewScale.Show" + InstanceSuffix;
    const string SessionLock = @"Local\PTViewScale.Viewport" + InstanceSuffix;
    internal const string ChildArgument = "--viewport-watchdog";
    internal const int DefaultWidth = 2560, DefaultHeight = 360, MinWidth = 640, MinHeight = 200;
    internal const int MaxCustomProfiles = 5;
    internal const int DefaultCustomWidth = 2560, DefaultCustomHeight = 1080;
    internal static string MissingTarget => Localization.T("Chưa tìm thấy cửa sổ Play Together.", "Play Together window not found.");

    internal sealed record Reply(bool Active, string? Error = null);
    internal sealed record PtProfile(string Name, int Width, int Height);
    internal sealed record ValProfile(string Name, int Width, int Height, int Hz);
    internal sealed record ViewportCommand(
        string Action,
        int Width = DefaultWidth,
        int Height = DefaultHeight,
        string? TargetProcess = null,
        long? TargetHwnd = null);
    internal sealed record SavedSettings(
        int Width = DefaultWidth,
        int Height = DefaultHeight,
        bool MinimizeToTray = true,
        int ValWidth = 0,
        int ValHeight = 0,
        int ValHz = 0,
        bool? ValAutoRestoreOnExit = true,
        bool StartWithWindows = false,
        string? ValDeviceName = null,
        string? Language = null,
        string? ToggleHotkey = null,
        string? RestoreHotkey = null,
        List<PtProfile>? PtProfiles = null,
        List<ValProfile>? ValProfiles = null,
        string? CustomGameProcess = null,
        string? CustomGameMode = null,
        int CustomWidth = DefaultCustomWidth,
        int CustomHeight = DefaultCustomHeight,
        bool? CustomAutoRestoreOnExit = true,
        bool FrameHoldEnabled = false,
        string? FrameHoldHotkey = null,
        string? MiniModeHotkey = null,
        string? MiniModeSizePreset = null,
        int MiniModeCustomWidth = 640,
        int MiniModeCustomHeight = 360,
        bool MiniModeAlwaysOnTop = true,
        int? MiniModeLeft = null,
        int? MiniModeTop = null,
        string? MiniModeSnapPosition = null,
        bool MiniModeMagneticSnap = true,
        string? MiniModeMonitorId = null,
        string? MiniViewHotkey = null,
        string? ValMonitorStableKey = null,
        string? ValMonitorSelectionMode = null,
        bool FocusModeEnabled = false,
        string? FocusModeHotkey = null,
        string? FocusModeConfinement = null,
        bool InspectorLiveMonitoring = false,
        double? InspectorWindowWidth = null,
        double? InspectorWindowHeight = null,
        bool BackdropEnabled = false,
        double BackdropOpacity = 0.80,
        bool BackdropClickThrough = true,
        string? QuickCommandHotkey = null);

    static string AppDataFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PTViewScale");
    internal static string SettingsPath => Path.Combine(AppDataFolder, $"settings{InstanceSuffix}.json");

    internal static (int Width, int Height) ComputePreset(int monitorWidth, int widthRatio, int heightRatio)
    {
        int w = Math.Clamp(monitorWidth, MinWidth, 7680);
        int h = (int)Math.Round(w * (double)heightRatio / widthRatio / 2.0, MidpointRounding.AwayFromZero) * 2;
        h = Math.Clamp(h, MinHeight, Math.Min(w, 4320));
        if (h % 2 != 0) h = Math.Max(MinHeight, h - 1);
        return (w, h);
    }

    internal static (int Width, int Height) DetectMonitorSize(nint fallbackHwnd = 0, nint? polledTarget = null)
    {
        nint targetHwnd = polledTarget ?? 0;
        if (!polledTarget.HasValue)
        {
            try { targetHwnd = FindTarget().Hwnd; }
            catch { }
        }
        nint queryHwnd = targetHwnd != 0 ? targetHwnd : fallbackHwnd;
        nint monitor = Native.MonitorFromWindow(queryHwnd, queryHwnd != 0 ? 2u : 1u);
        if (monitor != 0)
        {
            var info = new Native.MonitorInfo { cbSize = Marshal.SizeOf<Native.MonitorInfo>() };
            if (Native.GetMonitorInfo(monitor, ref info))
            {
                int w = info.monitor.Right - info.monitor.Left;
                int h = info.monitor.Bottom - info.monitor.Top;
                if (w > 0 && h > 0) return (w, h);
            }
        }
        var primary = System.Windows.Forms.Screen.PrimaryScreen?.Bounds;
        return primary is { Width: > 0, Height: > 0 } ? (primary.Value.Width, primary.Value.Height) : (DefaultWidth, 1440);
    }

    internal static string? ValidateSize(int width, int height)
    {
        if (width < MinWidth || height < MinHeight)
            return Localization.T($"Kích thước tối thiểu là {MinWidth} × {MinHeight}.", $"Minimum size is {MinWidth} × {MinHeight}.");
        if (width < height)
            return Localization.T("Chiều rộng phải lớn hơn hoặc bằng chiều cao.", "Width must be greater than or equal to height.");
        if (width > 7680 || height > 4320)
            return Localization.T("Kích thước vượt quá giới hạn hỗ trợ.", "Size exceeds supported limits.");
        return null;
    }

    internal static SavedSettings LoadSettings(int defaultWidth = DefaultWidth, int defaultHeight = DefaultHeight)
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var saved = JsonSerializer.Deserialize<SavedSettings>(File.ReadAllText(SettingsPath));
                if (saved != null)
                {
                    bool valid = ValidateSize(saved.Width, saved.Height) == null;
                    bool customValid = ValidateSize(saved.CustomWidth, saved.CustomHeight) == null;
                    string lang = Localization.NormalizeLanguage(saved.Language);
                    var (toggle, restore) = HotkeyBinding.NormalizePair(saved.ToggleHotkey, saved.RestoreHotkey);
                    var frameHold = HotkeyBinding.NormalizeFrameHold(saved.FrameHoldHotkey, toggle, restore);
                    var miniMode = HotkeyBinding.NormalizeMiniMode(saved.MiniModeHotkey ?? saved.MiniViewHotkey, toggle, restore, frameHold);
                    var focusMode = HotkeyBinding.NormalizeFocusMode(saved.FocusModeHotkey, toggle, restore, frameHold, miniMode);
                    var quickCommand = HotkeyBinding.NormalizeQuickCommand(saved.QuickCommandHotkey, toggle, restore, frameHold, miniMode, focusMode);
                    return saved with
                    {
                        Width = valid ? saved.Width : defaultWidth,
                        Height = valid ? saved.Height : defaultHeight,
                        Language = lang,
                        ToggleHotkey = toggle.CanonicalText,
                        RestoreHotkey = restore.CanonicalText,
                        PtProfiles = NormalizePtProfiles(saved.PtProfiles),
                        ValProfiles = NormalizeValProfiles(saved.ValProfiles),
                        CustomGameMode = NormalizeCustomMode(saved.CustomGameMode),
                        CustomWidth = customValid ? saved.CustomWidth : DefaultCustomWidth,
                        CustomHeight = customValid ? saved.CustomHeight : DefaultCustomHeight,
                        FrameHoldHotkey = frameHold.CanonicalText,
                        MiniModeHotkey = miniMode.CanonicalText,
                        MiniViewHotkey = null,
                        FocusModeHotkey = focusMode.CanonicalText,
                        FocusModeConfinement = string.IsNullOrWhiteSpace(saved.FocusModeConfinement) ? "LockToGame" : saved.FocusModeConfinement,
                        BackdropOpacity = PTViewScale.Backdrop.AmbientBackdropOptions.ClampOpacity(saved.BackdropOpacity <= 0 ? 0.80 : saved.BackdropOpacity),
                        QuickCommandHotkey = quickCommand.CanonicalText
                    };
                }
            }
        }
        catch { }
        return new SavedSettings(
            Width: defaultWidth,
            Height: defaultHeight,
            Language: Localization.DefaultLanguage,
            ToggleHotkey: HotkeyBinding.DefaultToggleText,
            RestoreHotkey: HotkeyBinding.DefaultRestoreText,
            FrameHoldEnabled: false,
            FrameHoldHotkey: HotkeyBinding.DefaultFrameHoldText,
            MiniModeHotkey: HotkeyBinding.DefaultMiniModeText,
            FocusModeEnabled: false,
            FocusModeHotkey: HotkeyBinding.DefaultFocusModeText,
            FocusModeConfinement: "LockToGame",
            InspectorLiveMonitoring: false,
            BackdropEnabled: false,
            BackdropOpacity: 0.80,
            BackdropClickThrough: true,
            QuickCommandHotkey: HotkeyBinding.DefaultQuickCommandText);
    }

    internal static void SaveSettings(SavedSettings settings)
    {
        try
        {
            Directory.CreateDirectory(AppDataFolder);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings));
        }
        catch { }
    }

    static List<PtProfile>? NormalizePtProfiles(List<PtProfile>? profiles)
    {
        if (profiles == null || profiles.Count == 0) return null;
        var list = profiles
            .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name) && ValidateSize(p.Width, p.Height) == null)
            .Select(p => p with { Name = p.Name.Trim() })
            .Take(MaxCustomProfiles)
            .ToList();
        return list.Count > 0 ? list : null;
    }

    static List<ValProfile>? NormalizeValProfiles(List<ValProfile>? profiles)
    {
        if (profiles == null || profiles.Count == 0) return null;
        var list = profiles
            .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name) && p.Width >= 640 && p.Height >= 480 && p.Hz > 0)
            .Select(p => p with { Name = p.Name.Trim() })
            .Take(MaxCustomProfiles)
            .ToList();
        return list.Count > 0 ? list : null;
    }

    static string? NormalizeCustomMode(string? mode) =>
        string.Equals(mode, "display", StringComparison.OrdinalIgnoreCase) ? "display"
        : string.Equals(mode, "borderless", StringComparison.OrdinalIgnoreCase) ? "borderless"
        : null;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern nint FindWindowExW(nint parent, nint childAfter, string? className, string? windowName);

    internal static (nint Hwnd, uint Pid) FindTarget() => FindTargetWindow(TargetProcess);

    internal static (nint Hwnd, uint Pid) FindTargetWindow(string processName = TargetProcess, nint preferredHwnd = 0)
    {
        string cleanName = string.IsNullOrWhiteSpace(processName) ? TargetProcess : processName.Trim();
        if (cleanName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            cleanName = cleanName[..^4];
        bool isDefaultPlayTogether = string.Equals(cleanName, TargetProcess, StringComparison.OrdinalIgnoreCase);
        if (isDefaultPlayTogether && FindWindowExW(0, 0, TargetClass, null) == 0)
            return (0, 0);

        var matches = new List<(nint Hwnd, uint Pid, long Area)>();
        var processes = Process.GetProcessesByName(cleanName);
        try
        {
            var ids = processes.Select(process => (uint)process.Id).ToHashSet();
            if (ids.Count == 0) return (0, 0);

            if (!isDefaultPlayTogether && preferredHwnd != 0)
            {
                if (Native.IsWindow(preferredHwnd) && Native.IsWindowVisible(preferredHwnd)
                    && Native.GetWindowThreadProcessId(preferredHwnd, out uint prefPid) != 0
                    && ids.Contains(prefPid))
                    return (preferredHwnd, prefPid);
                return (0, 0);
            }

            if (!Native.EnumWindows((hwnd, _) =>
            {
                if (!Native.IsWindowVisible(hwnd) || Native.GetWindowThreadProcessId(hwnd, out uint pid) == 0 || !ids.Contains(pid))
                    return true;
                if (isDefaultPlayTogether)
                {
                    if (Native.GetWindowClassName(hwnd) == TargetClass)
                        matches.Add((hwnd, pid, 0));
                }
                else if (Native.GetWindowRect(hwnd, out var rect))
                {
                    long area = (long)Math.Max(0, rect.Right - rect.Left) * Math.Max(0, rect.Bottom - rect.Top);
                    if (area > 0) matches.Add((hwnd, pid, area));
                }
                return true;
            }, 0)) throw Native.Failure("EnumWindows failed");
        }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }

        if (isDefaultPlayTogether)
        {
            if (preferredHwnd != 0)
                return matches.FirstOrDefault(m => m.Hwnd == preferredHwnd) is { Hwnd: not 0 } hit ? (hit.Hwnd, hit.Pid) : (0, 0);
            return matches.Count switch
            {
                0 => (0, 0),
                1 => (matches[0].Hwnd, matches[0].Pid),
                _ => throw new InvalidOperationException(Localization.T(
                    "Tìm thấy nhiều cửa sổ Play Together. Hãy chỉ mở một cửa sổ.",
                    "Multiple Play Together windows found. Keep only one window open."))
            };
        }

        if (matches.Count == 0) return (0, 0);
        var best = matches.OrderByDescending(m => m.Area).First();
        return (best.Hwnd, best.Pid);
    }

    internal static Process StartChild(string? targetProcess = null)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
            CreateNoWindow = true
        };
        if (Path.GetFileName(start.FileName).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Assembly.GetEntryAssembly()!.Location);
        start.ArgumentList.Add(ChildArgument);
        if (!string.IsNullOrWhiteSpace(targetProcess))
            start.ArgumentList.Add(targetProcess.Trim());
        return Process.Start(start) ?? throw new InvalidOperationException(Localization.T(
            "Không khởi động được tiến trình khôi phục.",
            "Unable to start restore watchdog process."));
    }

    internal static Task<Reply> Request(Process child, ViewportCommand command) =>
        Request(child, JsonSerializer.Serialize(command));

    internal static async Task<Reply> Request(Process child, string command)
    {
        await child.StandardInput.WriteLineAsync(command);
        await child.StandardInput.FlushAsync();
        string line = await child.StandardOutput.ReadLineAsync()
            ?? throw new IOException(Localization.T("Tiến trình khôi phục đã dừng.", "Restore watchdog process stopped."));
        return JsonSerializer.Deserialize<Reply>(line) ?? throw new IOException(Localization.T(
            "Phản hồi khôi phục không hợp lệ.",
            "Invalid restore watchdog response."));
    }

    internal static int RunChild(string? defaultTargetProcess = null)
    {
        if (!Console.IsInputRedirected || !Console.IsOutputRedirected) return 2;
        Localization.SetLanguage(LoadSettings().Language);
        string? line = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(line)) return 2;

        int width = DefaultWidth, height = DefaultHeight;
        string targetProcess = string.IsNullOrWhiteSpace(defaultTargetProcess) ? TargetProcess : defaultTargetProcess.Trim();
        nint targetHwnd = 0;

        string trimmed = line.TrimStart();
        if (trimmed.StartsWith('{'))
        {
            ViewportCommand? cmd;
            try { cmd = JsonSerializer.Deserialize<ViewportCommand>(trimmed); }
            catch { return 2; }
            if (cmd == null || !string.Equals(cmd.Action, "apply", StringComparison.OrdinalIgnoreCase)) return 2;
            width = cmd.Width;
            height = cmd.Height;
            if (!string.IsNullOrWhiteSpace(cmd.TargetProcess)) targetProcess = cmd.TargetProcess.Trim();
            if (cmd.TargetHwnd is > 0) targetHwnd = (nint)cmd.TargetHwnd.Value;
        }
        else
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts[0] != "apply") return 2;
            if (parts.Length >= 3)
            {
                if (!int.TryParse(parts[1], out width) || !int.TryParse(parts[2], out height)) return 2;
                if (parts.Length >= 4 && !string.IsNullOrWhiteSpace(parts[3])) targetProcess = parts[3].Trim();
                if (parts.Length >= 5 && long.TryParse(parts[4], out long parsedHwnd) && parsedHwnd > 0) targetHwnd = (nint)parsedHwnd;
            }
            else if (parts.Length != 1) return 2;
        }

        Console.OutputEncoding = Encoding.UTF8;
        using var sessionLock = new Mutex(true, SessionLock, out bool acquired);
        if (!acquired)
        {
            Send(new Reply(false, Localization.T(
                "Một phiên khung rộng đang chạy hoặc đang khôi phục.",
                "Another wide-view session is running or restoring.")));
            return 2;
        }

        try { return RunSession(width, height, targetProcess, targetHwnd); }
        finally { sessionLock.ReleaseMutex(); }
    }

    static int RunSession(int width, int height, string targetProcess, nint preferredHwnd)
    {
        SelfResizeVerifier.WindowSnapshot? original = null;
        SelfResizeVerifier.EnvironmentPreflight? environment = null;
        nint hwnd = 0;
        bool dirty = false;
        bool isDefaultPlayTogether = string.Equals(targetProcess, TargetProcess, StringComparison.OrdinalIgnoreCase);
        try
        {
            Reply reply;
            try
            {
                if (ValidateSize(width, height) is { } sizeError)
                    throw new InvalidOperationException(sizeError);
                (hwnd, uint pid) = FindTargetWindow(targetProcess, preferredHwnd);
                if (hwnd == 0)
                {
                    throw new InvalidOperationException(isDefaultPlayTogether
                        ? MissingTarget
                        : Localization.T($"Chưa tìm thấy cửa sổ {targetProcess}.", $"{targetProcess} window not found."));
                }
                string start = Native.TryGetProcessStartTimeUtc(pid)
                    ?? throw new InvalidOperationException(Localization.T(
                        "Không xác minh được danh tính cửa sổ game.",
                        "Unable to verify game window identity."));
                string targetClass = isDefaultPlayTogether ? TargetClass : Native.GetWindowClassName(hwnd);
                if (string.IsNullOrEmpty(targetClass))
                    throw new InvalidOperationException(Localization.T(
                        "Không xác minh được lớp cửa sổ game.",
                        "Unable to verify game window class."));
                environment = SelfResizeVerifier.CaptureAndValidatePreflight();
                if (environment.CurrentMode.Width < width || environment.CurrentMode.Height < height)
                    throw new InvalidOperationException(Localization.T(
                        $"Màn hình hiện tại ({environment.CurrentMode.Width}×{environment.CurrentMode.Height}) nhỏ hơn khung {width}×{height}.",
                        $"Current display ({environment.CurrentMode.Width}×{environment.CurrentMode.Height}) is smaller than {width}×{height}."));
                original = SelfResizeVerifier.CaptureWindowSnapshot(hwnd, pid, start, environment, targetClass);
                if (original.Placement.ShowCmd != 1 || original.Client.Width == 0 || original.Client.Height == 0)
                    throw new InvalidOperationException(Localization.T(
                        "Hãy mở game ở chế độ cửa sổ bình thường rồi thử lại.",
                        "Open the game in normal windowed mode and try again."));
                EnsureResponsive(hwnd);
                if (FindTargetWindow(targetProcess, hwnd) != (hwnd, pid) || SelfResizeVerifier.CaptureAndValidatePreflight() != environment
                    || SelfResizeVerifier.CaptureWindowSnapshot(hwnd, pid, start, environment, targetClass) != original)
                    throw new InvalidOperationException(Localization.T(
                        "Cửa sổ hoặc màn hình đã thay đổi; hãy thử lại.",
                        "Window or display changed; please try again."));

                dirty = true;
                GameProbeVerifier.ApplyCenteredBorderless(hwnd, original, width, height);
                SelfResizeVerifier.FlushWindowMessages(hwnd);
                var applied = SelfResizeVerifier.CaptureWindowSnapshot(hwnd, pid, start, environment, targetClass);
                if (applied.Client.Width != width || applied.Client.Height != height
                    || applied.Style != (original.Style & ~SelfResizeVerifier.StripBorderlessStyle)
                    || applied.ExStyle != (original.ExStyle & ~SelfResizeVerifier.StripBorderlessExStyle)
                    || SelfResizeVerifier.CaptureAndValidatePreflight() != environment)
                    throw new InvalidOperationException(Localization.T(
                        $"Game hoặc màn hình không giữ được khung {width}×{height}.",
                        $"Game or display did not keep {width}×{height}."));
                reply = new Reply(true);
            }
            catch (Win32Exception winEx) when (winEx.NativeErrorCode == 5)
            {
                string? rollback = TryRestore();
                string msg = Localization.T(
                    "Không đủ quyền chỉnh cửa sổ game (game đang chạy quyền Admin). Hãy chạy PT ViewScale bằng Run as administrator.",
                    "Insufficient permissions to modify the game window (game is running as Administrator). Run PT ViewScale as administrator.");
                reply = new Reply(dirty, rollback == null ? msg : $"{msg}\n{rollback}");
            }
            catch (Exception error)
            {
                string? rollback = TryRestore();
                reply = new Reply(dirty, rollback == null ? error.Message : $"{error.Message}\n{rollback}");
            }

            Send(reply);
            while (dirty && Console.ReadLine() == "restore")
            {
                string? error = TryRestore();
                Send(new Reply(dirty, error));
            }
            return 0;
        }
        finally
        {
            // If the UI dies, its pipe closes. The writer owns the snapshot until rollback finishes.
            if (dirty && TryRestore() is { } error)
                LogRestoreError(error);
        }

        string? TryRestore()
        {
            if (!dirty) return null;
            try
            {
                var baseline = original!;
                if (!Native.IsWindow(hwnd) || Native.GetWindowThreadProcessId(hwnd, out uint pid) == 0
                    || pid != baseline.Pid || Native.GetWindowClassName(hwnd) != baseline.ClassName)
                {
                    dirty = false;
                    return null; // The original top-level window no longer exists.
                }
                string start = Native.TryGetProcessStartTimeUtc(pid)
                    ?? throw new InvalidOperationException(Localization.T(
                        "Không xác minh được tiến trình game để khôi phục.",
                        "Unable to verify game process for restore."));
                if (start != baseline.ProcessStartTimeUtc)
                {
                    dirty = false;
                    return null;
                }

                var current = SelfResizeVerifier.CaptureAndValidatePreflight();
                if (current != environment)
                    throw new InvalidOperationException(Localization.T(
                        "Cấu hình màn hình đã đổi. Hãy trả về cấu hình lúc bật rồi bấm Khôi phục.",
                        "Display configuration changed. Return to the original display setup and click Restore."));
                EnsureResponsive(hwnd);
                var beforeRestore = SelfResizeVerifier.CaptureWindowSnapshot(hwnd, pid, baseline.ProcessStartTimeUtc,
                    current, baseline.ClassName);
                if ((baseline.Placement.Flags & 1) == 0 && (beforeRestore.Placement.Flags & 1) == 0)
                    beforeRestore = beforeRestore with { Placement = beforeRestore.Placement with { MinPosition = baseline.Placement.MinPosition } };
                var beforeDifferences = SelfResizeVerifier.CompareSnapshots(baseline, beforeRestore, current.CurrentMode,
                    SelfResizeVerifier.ReadCurrentMode(current.AdapterDeviceName));
                if (beforeDifferences.Count == 0)
                {
                    dirty = false;
                    return null;
                }
                GameProbeVerifier.RestoreWindowWithFallback(hwnd, baseline);
                var restored = SelfResizeVerifier.CaptureWindowSnapshot(hwnd, pid, baseline.ProcessStartTimeUtc,
                    current, baseline.ClassName);

                // WPF_SETMINPOSITION is required for this field to affect placement.
                if ((baseline.Placement.Flags & 1) == 0 && (restored.Placement.Flags & 1) == 0)
                    restored = restored with { Placement = restored.Placement with { MinPosition = baseline.Placement.MinPosition } };
                var differences = SelfResizeVerifier.CompareSnapshots(baseline, restored, current.CurrentMode,
                    SelfResizeVerifier.ReadCurrentMode(current.AdapterDeviceName));
                if (differences.Count != 0) throw new InvalidOperationException(string.Join("; ", differences));
                dirty = false;
                return null;
            }
            catch (Exception error)
            {
                return Localization.T($"Chưa khôi phục được cửa sổ: {error.Message}", $"Window not restored yet: {error.Message}");
            }
        }
    }

    static void EnsureResponsive(nint hwnd)
    {
        if (Native.SendMessageTimeoutW(hwnd, Native.WmNull, 0, 0, Native.SmtoAbortIfHung, 1000, out _) == 0)
            throw new InvalidOperationException(Localization.T(
                "Cửa sổ game không phản hồi; hãy thử lại khi game hoạt động.",
                "Game window is not responding; try again when the game is active."));
    }

    static void Send(Reply reply) => Console.WriteLine(JsonSerializer.Serialize(reply));

    static void LogRestoreError(string error)
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PTViewScale");
        Directory.CreateDirectory(folder);
        File.AppendAllText(Path.Combine(folder, "recovery.log"), $"{DateTimeOffset.Now:O} {error}{Environment.NewLine}");
    }
}
