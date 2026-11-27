using System.Globalization;

namespace PTViewScale.UI;

public readonly record struct ViewportLayout(double DisplayX, double DisplayY, double DisplayWidth, double DisplayHeight,
    double ViewportX, double ViewportY, double ViewportWidth, double ViewportHeight,
    double HeightPercentOfNative, double WidthPercentOfNative, double RatioVs169, string ReducedAspectLabel, bool LabelFitsInside);

public static class ViewportGeometry
{
    public static ViewportLayout Compute(double availableWidth, double availableHeight, double nativeWidth, double nativeHeight, double targetWidth, double targetHeight)
    {
        double[] values = [availableWidth, availableHeight, nativeWidth, nativeHeight, targetWidth, targetHeight];
        if (values.Any(v => !double.IsFinite(v) || v <= 0)) return Empty();
        double scale = Math.Min(availableWidth / Math.Max(nativeWidth, targetWidth), availableHeight / Math.Max(nativeHeight, targetHeight));
        double dw = nativeWidth * scale, dh = nativeHeight * scale, vw = targetWidth * scale, vh = targetHeight * scale;
        double hp = targetHeight / nativeHeight * 100, wp = targetWidth / nativeWidth * 100, ratio = targetWidth / targetHeight / (16d / 9d);
        if (new[] { scale, dw, dh, vw, vh, hp, wp, ratio }.Any(v => !double.IsFinite(v)) || scale <= 0) return Empty();
        double dx = (availableWidth - dw) / 2, dy = (availableHeight - dh) / 2;
        return new(dx, dy, dw, dh, dx + (dw - vw) / 2, dy + (dh - vh) / 2, vw, vh, hp, wp, ratio,
            Aspect(targetWidth, targetHeight), vh >= 34 && vw >= 72);
    }

    private static ViewportLayout Empty() => new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, "W:H", false);

    private static string Aspect(double width, double height)
    {
        // ponytail: exact integer dimensions only; use rational approximation if fractional sizes become common.
        if (width != Math.Truncate(width) || height != Math.Truncate(height) || width > int.MaxValue || height > int.MaxValue) return "W:H";
        int a = (int)width, b = (int)height, w = a, h = b;
        while (b != 0) (a, b) = (b, a % b);
        return string.Create(CultureInfo.InvariantCulture, $"{w / a}:{h / a}");
    }
}
