using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Infrastructure.Providers.QWeather;

internal static class QWeatherConditionMapper
{
    public static WeatherCondition Map(string icon) => icon switch
    {
        "100" or "150" => WeatherCondition.Clear,
        "101" or "151" => WeatherCondition.Cloudy,
        "102" or "103" or "152" or "153" => WeatherCondition.PartlyCloudy,
        "104" => WeatherCondition.Overcast,
        "304" => WeatherCondition.Hail,
        "302" or "303" => WeatherCondition.Thunderstorm,
        "313" => WeatherCondition.FreezingRain,
        "404" or "405" or "406" or "456" => WeatherCondition.Sleet,
        _ when icon.StartsWith('3') => WeatherCondition.Rain,
        _ when icon.StartsWith('4') => WeatherCondition.Snow,
        "500" or "501" or "509" or "510" or "514" or "515" => WeatherCondition.Fog,
        "502" or "511" or "512" or "513" => WeatherCondition.Haze,
        "503" or "504" or "507" or "508" => WeatherCondition.SandDust,
        "900" => WeatherCondition.Hot,
        "901" => WeatherCondition.Cold,
        _ => WeatherCondition.Unknown,
    };
}
