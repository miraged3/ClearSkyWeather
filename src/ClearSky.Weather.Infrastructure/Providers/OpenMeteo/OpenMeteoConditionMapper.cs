using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Infrastructure.Providers.OpenMeteo;

internal static class OpenMeteoConditionMapper
{
    public static (WeatherCondition Condition, string Description) Map(
        int code,
        string language = "zh") => string.Equals(language, "zh", StringComparison.OrdinalIgnoreCase)
        ? MapChinese(code)
        : MapEnglish(code);

    private static (WeatherCondition Condition, string Description) MapChinese(int code) => code switch
    {
        0 => (WeatherCondition.Clear, "晴"),
        1 => (WeatherCondition.PartlyCloudy, "大部晴朗"),
        2 => (WeatherCondition.PartlyCloudy, "局部多云"),
        3 => (WeatherCondition.Overcast, "阴"),
        45 => (WeatherCondition.Fog, "雾"),
        48 => (WeatherCondition.Fog, "雾凇"),
        51 => (WeatherCondition.Rain, "小毛毛雨"),
        53 => (WeatherCondition.Rain, "毛毛雨"),
        55 => (WeatherCondition.Rain, "强毛毛雨"),
        56 => (WeatherCondition.FreezingRain, "轻微冻毛毛雨"),
        57 => (WeatherCondition.FreezingRain, "强冻毛毛雨"),
        61 => (WeatherCondition.Rain, "小雨"),
        63 => (WeatherCondition.Rain, "中雨"),
        65 => (WeatherCondition.Rain, "大雨"),
        66 => (WeatherCondition.FreezingRain, "轻微冻雨"),
        67 => (WeatherCondition.FreezingRain, "强冻雨"),
        71 => (WeatherCondition.Snow, "小雪"),
        73 => (WeatherCondition.Snow, "中雪"),
        75 => (WeatherCondition.Snow, "大雪"),
        77 => (WeatherCondition.Snow, "米雪"),
        80 => (WeatherCondition.Rain, "小阵雨"),
        81 => (WeatherCondition.Rain, "阵雨"),
        82 => (WeatherCondition.Rain, "强阵雨"),
        85 => (WeatherCondition.Snow, "小阵雪"),
        86 => (WeatherCondition.Snow, "强阵雪"),
        95 => (WeatherCondition.Thunderstorm, "雷暴"),
        96 => (WeatherCondition.Hail, "雷暴伴小冰雹"),
        99 => (WeatherCondition.Hail, "雷暴伴强冰雹"),
        _ => (WeatherCondition.Unknown, "未知天气"),
    };

    private static (WeatherCondition Condition, string Description) MapEnglish(int code) => code switch
    {
        0 => (WeatherCondition.Clear, "Clear sky"),
        1 => (WeatherCondition.PartlyCloudy, "Mainly clear"),
        2 => (WeatherCondition.PartlyCloudy, "Partly cloudy"),
        3 => (WeatherCondition.Overcast, "Overcast"),
        45 => (WeatherCondition.Fog, "Fog"),
        48 => (WeatherCondition.Fog, "Rime fog"),
        51 => (WeatherCondition.Rain, "Light drizzle"),
        53 => (WeatherCondition.Rain, "Drizzle"),
        55 => (WeatherCondition.Rain, "Heavy drizzle"),
        56 => (WeatherCondition.FreezingRain, "Light freezing drizzle"),
        57 => (WeatherCondition.FreezingRain, "Heavy freezing drizzle"),
        61 => (WeatherCondition.Rain, "Light rain"),
        63 => (WeatherCondition.Rain, "Moderate rain"),
        65 => (WeatherCondition.Rain, "Heavy rain"),
        66 => (WeatherCondition.FreezingRain, "Light freezing rain"),
        67 => (WeatherCondition.FreezingRain, "Heavy freezing rain"),
        71 => (WeatherCondition.Snow, "Light snow"),
        73 => (WeatherCondition.Snow, "Moderate snow"),
        75 => (WeatherCondition.Snow, "Heavy snow"),
        77 => (WeatherCondition.Snow, "Snow grains"),
        80 => (WeatherCondition.Rain, "Light rain showers"),
        81 => (WeatherCondition.Rain, "Rain showers"),
        82 => (WeatherCondition.Rain, "Heavy rain showers"),
        85 => (WeatherCondition.Snow, "Light snow showers"),
        86 => (WeatherCondition.Snow, "Heavy snow showers"),
        95 => (WeatherCondition.Thunderstorm, "Thunderstorm"),
        96 => (WeatherCondition.Hail, "Thunderstorm with light hail"),
        99 => (WeatherCondition.Hail, "Thunderstorm with heavy hail"),
        _ => (WeatherCondition.Unknown, "Unknown weather"),
    };
}
