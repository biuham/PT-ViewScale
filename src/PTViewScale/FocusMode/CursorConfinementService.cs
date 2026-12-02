namespace PTViewScale.FocusMode;

using System.Runtime.InteropServices;
using PTViewScale.WindowInspection;

internal interface ICursorConfinementBackend
{
    bool ApplyClip(ScreenRect rect);
    bool ReleaseClip();
    ScreenRect? GetCurrentClip();
}

internal sealed class Win32CursorConfinementBackend : ICursorConfinementBackend
{
    [StructLayout(LayoutKind.Sequential)]
    struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool ClipCursor(ref RECT lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool ClipCursor(nint lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetClipCursor(out RECT lpRect);

    public bool ApplyClip(ScreenRect rect)
    {
        if (!rect.IsValid) return false;

        var nativeRect = new RECT
        {
            Left = rect.Left,
            Top = rect.Top,
            Right = rect.Right,
            Bottom = rect.Bottom
        };

        if (!ClipCursor(ref nativeRect))
        {
            int err = Marshal.GetLastWin32Error();
            AppLogger.Warn($"ClipCursor(apply) failed with Win32 error {err} for rect ({rect.Left},{rect.Top})-({rect.Right},{rect.Bottom}).");
            return false;
        }

        var actual = GetCurrentClip();
        if (actual is not { IsValid: true } applied)
            return false;

        // Windows may clamp a rect to the virtual screen edges; verify the resulting clip is confined within the requested bounds.
        return applied.Left >= rect.Left - 1
            && applied.Top >= rect.Top - 1
            && applied.Right <= rect.Right + 1
            && applied.Bottom <= rect.Bottom + 1;
    }

    public bool ReleaseClip()
    {
        if (!ClipCursor(nint.Zero))
        {
            int err = Marshal.GetLastWin32Error();
            AppLogger.Warn($"ClipCursor(NULL) failed with Win32 error {err}.");
            return false;
        }

        return GetCurrentClip() is { IsValid: true };
    }

    public ScreenRect? GetCurrentClip()
    {
        if (!GetClipCursor(out var rect))
            return null;

        return new ScreenRect(rect.Left, rect.Top, rect.Right, rect.Bottom);
    }
}

internal static class CursorConfinementService
{
    internal const int MinimumClipDimensionPx = 64;
    internal const int ClipTolerancePx = 2;

    internal static ScreenRect? ComputeTargetClipRect(WindowSnapshot? snapshot, FocusConfinementMode mode)
    {
        if (mode == FocusConfinementMode.FreeCursor)
            return null;

        if (snapshot is null
            || !snapshot.Identity.IsWindowValid
            || !snapshot.State.IsVisible
            || snapshot.State.IsMinimized)
        {
            return null;
        }

        if (mode == FocusConfinementMode.LockToGame)
        {
            var client = snapshot.Geometry.ClientScreenBounds;
            if (!client.IsValid
                || client.Width < MinimumClipDimensionPx
                || client.Height < MinimumClipDimensionPx)
            {
                return null;
            }

            if (snapshot.Cursor.VirtualDesktopBounds is { IsValid: true } vd)
            {
                int interLeft = Math.Max(client.Left, vd.Left);
                int interTop = Math.Max(client.Top, vd.Top);
                int interRight = Math.Min(client.Right, vd.Right);
                int interBottom = Math.Min(client.Bottom, vd.Bottom);
                if (interRight - interLeft < MinimumClipDimensionPx
                    || interBottom - interTop < MinimumClipDimensionPx)
                {
                    return null;
                }
            }

            return client;
        }

        if (mode == FocusConfinementMode.LockToMonitor)
        {
            var monitor = snapshot.Monitor.MonitorBounds;
            if (!monitor.IsValid
                || monitor.Width < MinimumClipDimensionPx
                || monitor.Height < MinimumClipDimensionPx)
            {
                return null;
            }

            return monitor;
        }

        return null;
    }

    internal static bool IsExternalClipPresent(
        ScreenRect? currentClip,
        ScreenRect virtualDesktop,
        ScreenRect? ourActiveClip)
    {
        if (currentClip is not { IsValid: true } clip || !virtualDesktop.IsValid)
            return false;

        bool strictlySmallerThanDesktop =
            clip.Left > virtualDesktop.Left + ClipTolerancePx
            || clip.Top > virtualDesktop.Top + ClipTolerancePx
            || clip.Right < virtualDesktop.Right - ClipTolerancePx
            || clip.Bottom < virtualDesktop.Bottom - ClipTolerancePx;

        if (!strictlySmallerThanDesktop)
            return false;

        if (ourActiveClip is { IsValid: true } ours && RectsMatch(clip, ours, ClipTolerancePx))
            return false;

        return true;
    }

    internal static bool RectsMatch(ScreenRect a, ScreenRect b, int tolerance = ClipTolerancePx) =>
        Math.Abs(a.Left - b.Left) <= tolerance
        && Math.Abs(a.Top - b.Top) <= tolerance
        && Math.Abs(a.Right - b.Right) <= tolerance
        && Math.Abs(a.Bottom - b.Bottom) <= tolerance;
}
