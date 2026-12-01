using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PTViewScale.MonitorPicker;

public enum MonitorSelectionMode
{
    AutoDetect,
    Manual
}

internal sealed record MonitorPickerItem(
    int DisplayNumber,
    string StableKey,
    string DeviceName,
    string DisplayName,
    bool IsPrimary,
    int CurrentWidth,
    int CurrentHeight,
    int CurrentHz,
    int PositionX,
    int PositionY,
    bool ValorantDetected,
    bool IsSelected,
    bool IsActiveSessionMonitor,
    DisplayModeSession.DisplayMonitorInfo RawInfo,
    DisplayModeSession.ResolutionOption[] SupportedModes);

public sealed record ValorantMonitorDetection(
    bool IsRunning,
    nint WindowHwnd,
    string? DeviceName,
    string? StableKey);

internal sealed record MonitorPickerSnapshot(
    bool ScanOk,
    string? ScanError,
    int ActiveMonitorCount,
    MonitorPickerItem[] Monitors,
    MonitorPickerItem? SelectedMonitor,
    MonitorPickerItem? ActiveSessionMonitor,
    ValorantMonitorDetection Valorant,
    MonitorSelectionMode SelectionMode,
    bool HasValorantMismatch,
    string? MismatchWarningVi,
    string? MismatchWarningEn,
    bool SavedMonitorDisconnected);

internal sealed class MonitorPickerService
{
    const string ValorantProcessName = "VALORANT-Win64-Shipping";
    const uint MonitorDefaultToNearest = 2;

    static readonly HashSet<string> GenericMonitorNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Generic PnP Monitor",
        "Generic Non-PnP Monitor",
        "Default Monitor",
        "Generic Monitor"
    };

    readonly Func<IReadOnlyList<DisplayModeSession.DisplayMonitorInfo>, ValorantMonitorDetection> _valorantDetector;

    public MonitorPickerService(
        Func<IReadOnlyList<DisplayModeSession.DisplayMonitorInfo>, ValorantMonitorDetection>? valorantDetector = null)
    {
        _valorantDetector = valorantDetector ?? DetectValorantWindow;
    }

    public MonitorPickerSnapshot Refresh(
        DisplayModeSession.DisplayScanResult scan,
        string? savedStableKey,
        string? legacyDeviceName,
        bool preferManualSelection,
        string? activeSessionDeviceName)
    {
        ArgumentNullException.ThrowIfNull(scan);

        var mode = preferManualSelection ? MonitorSelectionMode.Manual : MonitorSelectionMode.AutoDetect;
        bool hasSavedRef = !string.IsNullOrWhiteSpace(savedStableKey) || !string.IsNullOrWhiteSpace(legacyDeviceName);

        if (!scan.Ok || scan.Monitors.Length == 0)
        {
            return new MonitorPickerSnapshot(
                ScanOk: false,
                ScanError: scan.Error,
                ActiveMonitorCount: scan.ActiveMonitorCount,
                Monitors: [],
                SelectedMonitor: null,
                ActiveSessionMonitor: null,
                Valorant: new ValorantMonitorDetection(false, 0, null, null),
                SelectionMode: mode,
                HasValorantMismatch: false,
                MismatchWarningVi: null,
                MismatchWarningEn: null,
                SavedMonitorDisconnected: hasSavedRef);
        }

        var rawMonitors = scan.Monitors;
        var valorant = _valorantDetector(rawMonitors);

        var savedMonitor = MonitorIdentity.MatchMonitor(rawMonitors, savedStableKey, legacyDeviceName);
        bool savedMonitorDisconnected = hasSavedRef && savedMonitor == null;

        DisplayModeSession.DisplayMonitorInfo? valorantMonitor = null;
        if (valorant.IsRunning)
        {
            valorantMonitor = MonitorIdentity.MatchMonitor(rawMonitors, valorant.StableKey, valorant.DeviceName);
        }

        DisplayModeSession.DisplayMonitorInfo? activeSessionRaw = null;
        if (!string.IsNullOrWhiteSpace(activeSessionDeviceName))
        {
            activeSessionRaw = rawMonitors.FirstOrDefault(m =>
                string.Equals(m.DeviceName, activeSessionDeviceName.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        DisplayModeSession.DisplayMonitorInfo selectedRaw;
        if (preferManualSelection)
        {
            selectedRaw = savedMonitor
                ?? rawMonitors.FirstOrDefault(m => m.IsPrimary)
                ?? rawMonitors[0];
        }
        else
        {
            selectedRaw = valorantMonitor
                ?? savedMonitor
                ?? rawMonitors.FirstOrDefault(m => m.IsPrimary)
                ?? rawMonitors[0];
        }

        var items = new MonitorPickerItem[rawMonitors.Length];
        MonitorPickerItem? selectedItem = null;
        MonitorPickerItem? activeSessionItem = null;
        MonitorPickerItem? valorantItem = null;

        for (int i = 0; i < rawMonitors.Length; i++)
        {
            var m = rawMonitors[i];
            int displayNumber = i + 1;
            string stableKey = MonitorIdentity.BuildStableKey(m);
            string displayName = CleanDisplayName(m.FriendlyName, m.DeviceName, displayNumber);
            bool isValorant = valorantMonitor != null &&
                              string.Equals(m.DeviceName, valorantMonitor.DeviceName, StringComparison.OrdinalIgnoreCase);
            bool isSelected = string.Equals(m.DeviceName, selectedRaw.DeviceName, StringComparison.OrdinalIgnoreCase);
            bool isActiveSession = activeSessionRaw != null &&
                                   string.Equals(m.DeviceName, activeSessionRaw.DeviceName, StringComparison.OrdinalIgnoreCase);

            var item = new MonitorPickerItem(
                DisplayNumber: displayNumber,
                StableKey: stableKey,
                DeviceName: m.DeviceName,
                DisplayName: displayName,
                IsPrimary: m.IsPrimary,
                CurrentWidth: m.CurrentWidth,
                CurrentHeight: m.CurrentHeight,
                CurrentHz: m.CurrentHz,
                PositionX: m.PositionX,
                PositionY: m.PositionY,
                ValorantDetected: isValorant,
                IsSelected: isSelected,
                IsActiveSessionMonitor: isActiveSession,
                RawInfo: m,
                SupportedModes: m.Modes);

            items[i] = item;
            if (isSelected) selectedItem = item;
            if (isActiveSession) activeSessionItem = item;
            if (isValorant) valorantItem = item;
        }

        bool hasValorantMismatch = valorantItem != null &&
                                   selectedItem != null &&
                                   !string.Equals(valorantItem.DeviceName, selectedItem.DeviceName, StringComparison.OrdinalIgnoreCase);

        string? warningVi = null;
        string? warningEn = null;
        if (hasValorantMismatch && valorantItem != null && selectedItem != null)
        {
            warningVi = $"Valorant đang chạy trên {valorantItem.DisplayName} ({valorantItem.DeviceName}), nhưng bạn đang chọn {selectedItem.DisplayName} ({selectedItem.DeviceName}).";
            warningEn = $"Valorant is running on {valorantItem.DisplayName} ({valorantItem.DeviceName}), while {selectedItem.DisplayName} ({selectedItem.DeviceName}) is selected.";
        }

        return new MonitorPickerSnapshot(
            ScanOk: true,
            ScanError: null,
            ActiveMonitorCount: scan.ActiveMonitorCount,
            Monitors: items,
            SelectedMonitor: selectedItem,
            ActiveSessionMonitor: activeSessionItem,
            Valorant: valorant,
            SelectionMode: mode,
            HasValorantMismatch: hasValorantMismatch,
            MismatchWarningVi: warningVi,
            MismatchWarningEn: warningEn,
            SavedMonitorDisconnected: savedMonitorDisconnected);
    }

    public static bool CanApplyToMonitor(
        MonitorPickerSnapshot snapshot,
        string? targetDeviceName,
        out string? errorVi,
        out string? errorEn)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!snapshot.ScanOk || snapshot.Monitors.Length == 0)
        {
            errorVi = "Không có màn hình hoạt động để áp dụng.";
            errorEn = "No active monitor is available to apply.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(targetDeviceName))
        {
            errorVi = "Chưa chọn màn hình mục tiêu.";
            errorEn = "No target monitor selected.";
            return false;
        }

        var target = snapshot.Monitors.FirstOrDefault(m =>
            string.Equals(m.DeviceName, targetDeviceName.Trim(), StringComparison.OrdinalIgnoreCase));

        if (target == null)
        {
            errorVi = $"Màn hình '{targetDeviceName}' đã ngắt kết nối hoặc không còn hoạt động.";
            errorEn = $"Monitor '{targetDeviceName}' is disconnected or no longer active.";
            return false;
        }

        if (target.SupportedModes.Length == 0)
        {
            errorVi = $"Màn hình '{target.DisplayName}' không có chế độ hiển thị hợp lệ.";
            errorEn = $"Monitor '{target.DisplayName}' has no valid display modes.";
            return false;
        }

        errorVi = null;
        errorEn = null;
        return true;
    }

    static string CleanDisplayName(string? friendlyName, string deviceName, int displayNumber)
    {
        if (string.IsNullOrWhiteSpace(friendlyName))
            return $"Display {displayNumber}";

        string trimmed = friendlyName.Trim();
        if (GenericMonitorNames.Contains(trimmed) ||
            string.Equals(trimmed, deviceName, StringComparison.OrdinalIgnoreCase))
            return $"Display {displayNumber}";

        return trimmed;
    }

    static ValorantMonitorDetection DetectValorantWindow(IReadOnlyList<DisplayModeSession.DisplayMonitorInfo> monitors)
    {
        nint bestHwnd = 0;
        long bestArea = -1;
        var pidCache = new Dictionary<uint, bool>();

        EnumWindows((hwnd, _) =>
        {
            try
            {
                if (!IsWindowVisible(hwnd))
                    return true;

                if (GetWindowThreadProcessId(hwnd, out uint pid) == 0 || pid == 0)
                    return true;

                if (!pidCache.TryGetValue(pid, out bool isValorant))
                {
                    isValorant = IsValorantProcess(pid);
                    pidCache[pid] = isValorant;
                }

                if (!isValorant)
                    return true;

                long area = 0;
                if (GetWindowRect(hwnd, out var rect))
                    area = (long)Math.Max(0, rect.Right - rect.Left) * Math.Max(0, rect.Bottom - rect.Top);

                if (bestHwnd == 0 || area > bestArea)
                {
                    bestHwnd = hwnd;
                    bestArea = area;
                }
            }
            catch (Exception)
            {
                // Window or process may exit during enumeration.
            }
            return true;
        }, 0);

        if (bestHwnd == 0)
            return new ValorantMonitorDetection(false, 0, null, null);

        string? deviceName = null;
        nint hMonitor = MonitorFromWindow(bestHwnd, MonitorDefaultToNearest);
        if (hMonitor != 0)
        {
            var info = new MONITORINFOEXW { cbSize = (uint)Marshal.SizeOf<MONITORINFOEXW>() };
            if (GetMonitorInfoExW(hMonitor, ref info) && !string.IsNullOrWhiteSpace(info.szDevice))
                deviceName = info.szDevice.Trim();
        }

        string? stableKey = null;
        if (!string.IsNullOrWhiteSpace(deviceName))
        {
            var matched = monitors.FirstOrDefault(m =>
                string.Equals(m.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
            if (matched != null)
                stableKey = MonitorIdentity.BuildStableKey(matched);
        }

        return new ValorantMonitorDetection(true, bestHwnd, deviceName, stableKey);
    }

    static bool IsValorantProcess(uint pid)
    {
        try
        {
            using var proc = Process.GetProcessById((int)pid);
            return string.Equals(proc.ProcessName, ValorantProcessName, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static void RunSelfCheck()
    {
        static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException($"MonitorPickerService self-check failed: {message}");
        }

        var modes = new[]
        {
            new DisplayModeSession.ResolutionOption(1920, 1080, "16:9", false, [144, 60]),
            new DisplayModeSession.ResolutionOption(1280, 960, "4:3", true, [144, 60])
        };

        var mon1 = new DisplayModeSession.DisplayMonitorInfo(
            @"\\.\DISPLAY1", "Primary OLED", true, 2560, 1440, 240, 0, 0,
            @"MONITOR\DEL0001", @"\\?\DISPLAY#DEL0001#1", 0, 1, 100, 0, modes);
        var mon2 = new DisplayModeSession.DisplayMonitorInfo(
            @"\\.\DISPLAY2", "BenQ ZOWIE XL2546K", false, 1920, 1080, 240, 2560, 0,
            @"MONITOR\BNQ7F68", @"\\?\DISPLAY#BNQ7F68#2", 1, 2, 100, 0, modes);

        // 1. Stable identity matching survives device renumbering (\\.\DISPLAY2 -> \\.\DISPLAY3) via MonitorDevicePath
        string savedKeyForMon2 = MonitorIdentity.BuildStableKey(mon2);
        var mon2Renumbered = mon2 with { DeviceName = @"\\.\DISPLAY3" };
        var monOtherOnDisplay2 = new DisplayModeSession.DisplayMonitorInfo(
            @"\\.\DISPLAY2", "Side Monitor", false, 1920, 1080, 60, -1920, 0,
            @"MONITOR\AOC0002", @"\\?\DISPLAY#AOC0002#3", 2, 3, 100, 0, modes);

        var matched = MonitorIdentity.MatchMonitor(
            [mon1, monOtherOnDisplay2, mon2Renumbered],
            savedKeyForMon2,
            legacyDeviceName: @"\\.\DISPLAY2");
        Assert(matched != null && matched.DeviceName == @"\\.\DISPLAY3" && matched.MonitorDevicePath == mon2.MonitorDevicePath,
            "Stable identity should match renumbered monitor via MonitorDevicePath instead of stale GDI name.");

        // 2. Manual selection is respected when Valorant is on another monitor and sets HasValorantMismatch = true
        var serviceWithValOnMon1 = new MonitorPickerService(_ =>
            new ValorantMonitorDetection(true, 0x1234, mon1.DeviceName, MonitorIdentity.BuildStableKey(mon1)));
        var scanTwo = new DisplayModeSession.DisplayScanResult(true, null, 2, [mon1, mon2]);

        var manualSnap = serviceWithValOnMon1.Refresh(
            scanTwo,
            savedStableKey: savedKeyForMon2,
            legacyDeviceName: null,
            preferManualSelection: true,
            activeSessionDeviceName: null);
        Assert(manualSnap.SelectedMonitor?.DeviceName == mon2.DeviceName,
            "Manual selection must stay on mon2 even when Valorant is on mon1.");
        Assert(manualSnap.HasValorantMismatch,
            "HasValorantMismatch must be true when Valorant runs on a different monitor than SelectedMonitor.");
        Assert(!string.IsNullOrWhiteSpace(manualSnap.MismatchWarningVi) && !string.IsNullOrWhiteSpace(manualSnap.MismatchWarningEn),
            "Mismatch warnings (VI/EN) must be populated.");

        // 3. Active session monitor stays independent from UI-selected monitor
        var activeSessionSnap = serviceWithValOnMon1.Refresh(
            scanTwo,
            savedStableKey: savedKeyForMon2,
            legacyDeviceName: null,
            preferManualSelection: true,
            activeSessionDeviceName: mon1.DeviceName);
        Assert(activeSessionSnap.SelectedMonitor?.DeviceName == mon2.DeviceName,
            "UI SelectedMonitor should remain mon2.");
        Assert(activeSessionSnap.ActiveSessionMonitor?.DeviceName == mon1.DeviceName,
            "ActiveSessionMonitor should remain mon1 independently of UI selection.");
        Assert(activeSessionSnap.Monitors.Single(m => m.DeviceName == mon1.DeviceName).IsActiveSessionMonitor,
            "mon1 item should be flagged IsActiveSessionMonitor.");
        Assert(!activeSessionSnap.Monitors.Single(m => m.DeviceName == mon2.DeviceName).IsActiveSessionMonitor,
            "mon2 item should not be flagged IsActiveSessionMonitor.");

        // 4. Disconnected monitor falls back safely to Primary with SavedMonitorDisconnected = true
        var scanOnlyPrimary = new DisplayModeSession.DisplayScanResult(true, null, 1, [mon1]);
        var serviceNoVal = new MonitorPickerService(_ => new ValorantMonitorDetection(false, 0, null, null));
        var disconnectedSnap = serviceNoVal.Refresh(
            scanOnlyPrimary,
            savedStableKey: savedKeyForMon2,
            legacyDeviceName: mon2.DeviceName,
            preferManualSelection: true,
            activeSessionDeviceName: null);
        Assert(disconnectedSnap.SavedMonitorDisconnected,
            "SavedMonitorDisconnected must be true when saved monitor is unplugged.");
        Assert(disconnectedSnap.SelectedMonitor?.DeviceName == mon1.DeviceName && disconnectedSnap.SelectedMonitor.IsPrimary,
            "Disconnected monitor must fall back safely to Primary monitor.");
        Assert(!CanApplyToMonitor(disconnectedSnap, mon2.DeviceName, out _, out _),
            "CanApplyToMonitor must reject disconnected target monitor.");
        Assert(CanApplyToMonitor(disconnectedSnap, mon1.DeviceName, out _, out _),
            "CanApplyToMonitor must allow active Primary monitor.");
    }

    delegate bool EnumWindowsCallback(nint hwnd, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MONITORINFOEXW
    {
        public uint cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [DllImport("user32.dll")]
    static extern bool EnumWindows(EnumWindowsCallback lpEnumFunc, nint lParam);

    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(nint hWnd);

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(nint hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    static extern nint MonitorFromWindow(nint hwnd, uint dwFlags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode)]
    static extern bool GetMonitorInfoExW(nint hMonitor, ref MONITORINFOEXW lpmi);
}
