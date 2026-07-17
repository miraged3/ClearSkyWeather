using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Services;

internal static class WeatherBackgroundSelector
{
    public static string GetAssetPath(WeatherCondition condition) => condition switch
    {
        WeatherCondition.Clear => "Assets/WeatherBackgrounds/clear.png",
        WeatherCondition.PartlyCloudy => "Assets/WeatherBackgrounds/partly-cloudy.png",
        WeatherCondition.Cloudy => "Assets/WeatherBackgrounds/cloudy.png",
        WeatherCondition.Overcast => "Assets/WeatherBackgrounds/overcast.png",
        WeatherCondition.Rain => "Assets/WeatherBackgrounds/rain.png",
        WeatherCondition.Thunderstorm => "Assets/WeatherBackgrounds/thunderstorm.png",
        WeatherCondition.Snow => "Assets/WeatherBackgrounds/snow.png",
        WeatherCondition.Fog => "Assets/WeatherBackgrounds/fog.png",
        WeatherCondition.Haze => "Assets/WeatherBackgrounds/haze.png",
        _ => "Assets/SkyBackground.png",
    };
}
