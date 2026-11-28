using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace PTViewScale;

internal sealed record CandidateWindow(nint Hwnd, int ProcessId, string ProcessName, string Title, int Width, int Height, bool IsElevated);

internal static class CustomWindowScanner
{
    const uint QueryLimitedInformation = 0x1000, TokenQuery = 0x0008;
    static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase)
        { "explorer", "ApplicationFrameHost", "TextInputHost", "ShellExperienceHost", "SearchHost", "SystemSettings", "Taskmgr", "dwm", "csrss" };

    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int Left, Top, Right, Bottom; }
    delegate bool EnumWindowsCallback(nint hwnd, nint parameter);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsCallback callback, nint parameter);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint hwnd, StringBuilder text, int maxCount);
    [DllImport("user32.dll")] static extern bool GetClientRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern nint GetWindowLongPtr64(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong32(nint hwnd, int index);
    [DllImport("kernel32.dll", SetLastError = true)] static extern nint OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(nint process, uint access, out nint token);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool GetTokenInformation(nint token, int type, out int elevation, int length, out int returned);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(nint handle);

    static bool IsElevated(uint pid)
    {
        nint process = OpenProcess(QueryLimitedInformation, false, pid);
        if (process == 0) return true;
        try
        {
            if (!OpenProcessToken(process, TokenQuery, out nint token)) return true;
            try { return !GetTokenInformation(token, 20, out int elevated, sizeof(int), out _) || elevated != 0; }
            finally { CloseHandle(token); }
        }
        finally { CloseHandle(process); }
    }

    public static bool IsCurrentProcessElevated()
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            if (!OpenProcessToken(process.Handle, TokenQuery, out nint token)) return false;
            try { return GetTokenInformation(token, 20, out int elevated, sizeof(int), out _) && elevated != 0; }
            finally { CloseHandle(token); }
        }
        catch { return false; }
    }

    public static List<CandidateWindow> ListCandidateWindows()
    {
        var windows = new List<CandidateWindow>();
        EnumWindows((hwnd, _) =>
        {
            try
            {
                if (!IsWindowVisible(hwnd) || GetWindowThreadProcessId(hwnd, out uint pid) == 0 || pid == Environment.ProcessId) return true;
                long style = IntPtr.Size == 8 ? GetWindowLongPtr64(hwnd, -20).ToInt64() : GetWindowLong32(hwnd, -20);
                if ((style & 0x80) != 0 || !GetClientRect(hwnd, out var rect)) return true;
                int width = rect.Right - rect.Left, height = rect.Bottom - rect.Top;
                if (width < 320 || height < 200) return true;
                var title = new StringBuilder(1024);
                if (GetWindowTextW(hwnd, title, title.Capacity) == 0) return true;
                using var process = Process.GetProcessById((int)pid);
                string name = process.ProcessName;
                if (!Excluded.Contains(name)) windows.Add(new(hwnd, (int)pid, name, title.ToString(), width, height, IsElevated(pid)));
            }
            catch (Exception) { /* A window may disappear during enumeration. */ }
            return true;
        }, 0);
        return windows.OrderBy(w => w.ProcessName, StringComparer.OrdinalIgnoreCase).ThenBy(w => w.Title, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
