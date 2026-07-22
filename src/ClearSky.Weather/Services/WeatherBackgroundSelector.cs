using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Services;

internal static class WeatherBackgroundSelector
{
    public static string GetAssetPath(
        WeatherCondition condition,
        bool isDaytime = true) => condition switch
    {
        WeatherCondition.Clear => isDaytime
            ? "Assets/WeatherBackgrounds/clear.png"
            : "Assets/WeatherBackgrounds/clear-night.png",
        WeatherCondition.PartlyCloudy => isDaytime
            ? "Assets/WeatherBackgrounds/partly-cloudy.png"
            : "Assets/WeatherBackgrounds/partly-cloudy-night.png",
        WeatherCondition.Cloudy => "Assets/WeatherBackgrounds/cloudy.png",
        WeatherCondition.Overcast => "Assets/WeatherBackgrounds/overcast.png",
        WeatherCondition.Rain => "Assets/WeatherBackgrounds/rain.png",
        WeatherCondition.Thunderstorm => "Assets/WeatherBackgrounds/thunderstorm.png",
        WeatherCondition.Snow => "Assets/WeatherBackgrounds/snow.png",
        WeatherCondition.Fog => "Assets/WeatherBackgrounds/fog.png",
        WeatherCondition.Haze => "Assets/WeatherBackgrounds/haze.png",
        WeatherCondition.Hail => "Assets/WeatherBackgrounds/hail.png",
        WeatherCondition.FreezingRain => "Assets/WeatherBackgrounds/freezing-rain.png",
        WeatherCondition.Sleet => "Assets/WeatherBackgrounds/sleet.png",
        WeatherCondition.SandDust => "Assets/WeatherBackgrounds/sand-dust.png",
        WeatherCondition.Hot => "Assets/WeatherBackgrounds/hot.png",
        WeatherCondition.Cold => "Assets/WeatherBackgrounds/cold.png",
        _ => "Assets/SkyBackground.png",
    };
}
