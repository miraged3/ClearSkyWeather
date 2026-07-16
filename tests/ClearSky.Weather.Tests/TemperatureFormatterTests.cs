using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class TemperatureFormatterTests
{
    [TestMethod]
    [DataRow(0d, "32°")]
    [DataRow(20d, "68°")]
    [DataRow(-40d, "-40°")]
    public void FormatsFahrenheitFromCelsius(double celsius, string expected)
    {
        Assert.AreEqual(expected, TemperatureFormatter.Format(celsius, TemperatureUnit.Fahrenheit));
    }

    [TestMethod]
    public void FormatsCelsiusRangeWithoutChangingDomainValues()
    {
        Assert.AreEqual(
            "18° / 27°",
            TemperatureFormatter.FormatRange(18, 27, TemperatureUnit.Celsius));
    }
}
