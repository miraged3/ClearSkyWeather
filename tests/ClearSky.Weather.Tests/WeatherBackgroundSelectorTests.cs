using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Services;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class WeatherBackgroundSelectorTests
{
    [TestMethod]
    public void EveryKnownConditionMapsToItsWeatherBackground()
    {
        var expected = new Dictionary<WeatherCondition, string>
        {
            [WeatherCondition.Clear] = "clear.png",
            [WeatherCondition.PartlyCloudy] = "partly-cloudy.png",
            [WeatherCondition.Cloudy] = "cloudy.png",
            [WeatherCondition.Overcast] = "overcast.png",
            [WeatherCondition.Rain] = "rain.png",
            [WeatherCondition.Thunderstorm] = "thunderstorm.png",
            [WeatherCondition.Snow] = "snow.png",
            [WeatherCondition.Fog] = "fog.png",
            [WeatherCondition.Haze] = "haze.png",
            [WeatherCondition.Hail] = "hail.png",
            [WeatherCondition.FreezingRain] = "freezing-rain.png",
            [WeatherCondition.Sleet] = "sleet.png",
            [WeatherCondition.SandDust] = "sand-dust.png",
            [WeatherCondition.Hot] = "hot.png",
            [WeatherCondition.Cold] = "cold.png",
        };

        foreach (var (condition, fileName) in expected)
        {
            StringAssert.EndsWith(WeatherBackgroundSelector.GetAssetPath(condition), fileName);
        }
    }

    [TestMethod]
    public void ClearAndPartlyCloudyUseNightVariantsAfterDark()
    {
        StringAssert.EndsWith(
            WeatherBackgroundSelector.GetAssetPath(WeatherCondition.Clear, false),
            "clear-night.png");
        StringAssert.EndsWith(
            WeatherBackgroundSelector.GetAssetPath(WeatherCondition.PartlyCloudy, false),
            "partly-cloudy-night.png");
    }

    [TestMethod]
    public void UnknownConditionUsesDefaultSkyBackground() =>
        Assert.AreEqual(
            "Assets/SkyBackground.png",
            WeatherBackgroundSelector.GetAssetPath(WeatherCondition.Unknown));
}
