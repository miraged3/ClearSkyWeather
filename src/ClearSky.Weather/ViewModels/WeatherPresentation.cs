using ClearSky.Weather.Core.Models;
using System.Globalization;

namespace ClearSky.Weather.ViewModels;

public static class WeatherPresentation
{
    private const string MeteoconsRoot = "ms-appx:///Assets/Meteocons/";
    private const string MeteoconsLottieRoot = MeteoconsRoot + "Lottie/";

    private static readonly string[] ChineseWeekdayNames =
        ["周日", "周一", "周二", "周三", "周四", "周五", "周六"];

    private static readonly string[] EnglishWeekdayNames =
        ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

    public static Uri GetIconSource(WeatherCondition condition, bool isDaytime) => new(
        MeteoconsRoot + GetIconFileName(condition, isDaytime, ".svg"), UriKind.Absolute);

    public static Uri GetAnimationSource(WeatherCondition condition, bool isDaytime) => new(
        MeteoconsLottieRoot + GetIconFileName(condition, isDaytime, ".json"), UriKind.Absolute);

    private static string GetIconFileName(
        WeatherCondition condition,
        bool isDaytime,
        string extension) => (condition switch
    {
        WeatherCondition.Clear => isDaytime ? "clear-day" : "clear-night",
        WeatherCondition.PartlyCloudy => isDaytime
            ? "partly-cloudy-day"
            : "partly-cloudy-night",
        WeatherCondition.Cloudy => "cloudy",
        WeatherCondition.Overcast => "overcast",
        WeatherCondition.Rain => "rain",
        WeatherCondition.Thunderstorm => "thunderstorms",
        WeatherCondition.Snow => "snow",
        WeatherCondition.Fog => "fog",
        WeatherCondition.Haze => "haze",
        WeatherCondition.Hail => "thunderstorms",
        WeatherCondition.FreezingRain => "rain",
        WeatherCondition.Sleet => "snow",
        WeatherCondition.SandDust => "haze",
        WeatherCondition.Hot => "clear-day",
        WeatherCondition.Cold => "snow",
        _ => "not-available",
    }) + extension;

    public static bool IsDaytime(DateTimeOffset time) => time.Hour is >= 6 and < 18;

    public static string GetDayLabel(
        DateOnly date,
        DateOnly today,
        string language = "zh")
    {
        var isChinese = string.Equals(language, "zh", StringComparison.OrdinalIgnoreCase);
        return (date.DayNumber - today.DayNumber) switch
        {
            0 => isChinese ? "今天" : "Today",
            1 => isChinese ? "明天" : "Tomorrow",
            2 => isChinese ? "后天" : "Day after tomorrow",
            _ => (isChinese ? ChineseWeekdayNames : EnglishWeekdayNames)[(int)date.DayOfWeek],
        };
    }

    public static string GetHourLabel(DateTimeOffset forecastTime) =>
        forecastTime.ToString("HH:mm", CultureInfo.InvariantCulture);
}
