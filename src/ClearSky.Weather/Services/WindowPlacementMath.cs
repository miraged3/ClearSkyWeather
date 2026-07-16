namespace ClearSky.Weather.Services;

internal readonly record struct WindowPixelSize(int Width, int Height);

internal static class WindowPlacementMath
{
    private const uint DefaultDpi = 96;

    public static int DipsToPixels(double dips, uint dpi) =>
        Math.Max(1, (int)Math.Round(dips * NormalizeDpi(dpi) / DefaultDpi));

    public static double PixelsToDips(int pixels, uint dpi) =>
        pixels * DefaultDpi / (double)NormalizeDpi(dpi);

    public static WindowPixelSize ClampToWorkArea(
        double widthDips,
        double heightDips,
        double minimumWidthDips,
        double minimumHeightDips,
        uint dpi,
        int workAreaWidth,
        int workAreaHeight)
    {
        var safeWorkAreaWidth = Math.Max(1, workAreaWidth);
        var safeWorkAreaHeight = Math.Max(1, workAreaHeight);
        var minimumWidth = Math.Min(
            DipsToPixels(minimumWidthDips, dpi), safeWorkAreaWidth);
        var minimumHeight = Math.Min(
            DipsToPixels(minimumHeightDips, dpi), safeWorkAreaHeight);
        return new WindowPixelSize(
            Math.Clamp(DipsToPixels(widthDips, dpi), minimumWidth, safeWorkAreaWidth),
            Math.Clamp(DipsToPixels(heightDips, dpi), minimumHeight, safeWorkAreaHeight));
    }

    public static double UseValidDimension(double value, double fallback) =>
        double.IsFinite(value) && value > 0 ? value : fallback;

    private static uint NormalizeDpi(uint dpi) => dpi == 0 ? DefaultDpi : dpi;
}
