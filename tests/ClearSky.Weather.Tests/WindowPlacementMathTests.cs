using ClearSky.Weather.Services;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class WindowPlacementMathTests
{
    [TestMethod]
    public void ConvertsLogicalSizeAcrossDpiWithoutChangingVisualSize()
    {
        var pixels = WindowPlacementMath.DipsToPixels(1200, 144);
        var dips = WindowPlacementMath.PixelsToDips(pixels, 144);

        Assert.AreEqual(1800, pixels);
        Assert.AreEqual(1200, dips);
    }

    [TestMethod]
    public void ClampsRestoredSizeToTheCurrentWorkArea()
    {
        var size = WindowPlacementMath.ClampToWorkArea(
            1600,
            1000,
            800,
            600,
            96,
            1366,
            728);

        Assert.AreEqual(1366, size.Width);
        Assert.AreEqual(728, size.Height);
    }

    [TestMethod]
    public void SmallWorkAreaTakesPriorityOverMinimumWindowSize()
    {
        var size = WindowPlacementMath.ClampToWorkArea(
            200,
            100,
            800,
            600,
            192,
            1200,
            800);

        Assert.AreEqual(1200, size.Width);
        Assert.AreEqual(800, size.Height);
    }

    [TestMethod]
    public void InvalidStoredDimensionUsesTheDefault()
    {
        Assert.AreEqual(1180, WindowPlacementMath.UseValidDimension(double.NaN, 1180));
        Assert.AreEqual(760, WindowPlacementMath.UseValidDimension(-1, 760));
    }
}
