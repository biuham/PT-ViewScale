namespace PTViewScale.Backdrop;

public sealed record AmbientBackdropOptions(
    bool Enabled = false,
    double Opacity = 0.80,
    bool ClickThrough = true,
    string HexColor = "#090C10")
{
    public const double MaxOpacity = 0.95;

    public static double ClampOpacity(double value) =>
        double.IsNaN(value) ? 0.0 : Math.Clamp(value, 0.0, MaxOpacity);
}

public sealed record AmbientBackdropState(
    bool IsVisible,
    nint TargetHwnd,
    double Opacity,
    bool ClickThrough,
    string? LastReason);
