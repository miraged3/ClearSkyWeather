using ClearSky.Weather.Core.Models;
using System.Globalization;

namespace ClearSky.Weather.ViewModels;

public static class WeatherPresentation
{
    private static readonly string[] WeekdayNames =
        ["周日", "周一", "周二", "周三", "周四", "周五", "周六"];

    public static string GetIconGlyph(WeatherCondition condition, bool isDaytime) => condition switch
    {
        WeatherCondition.Clear => isDaytime ? "☀" : "☾",
        WeatherCondition.PartlyCloudy => isDaytime ? "⛅" : "☾ ☁",
        WeatherCondition.Cloudy or WeatherCondition.Overcast => "☁",
        WeatherCondition.Rain => "☂",
        WeatherCondition.Thunderstorm => "⚡",
        WeatherCondition.Snow => "❄",
        WeatherCondition.Fog or WeatherCondition.Haze => "≋",
        _ => "?",
    };

    public static bool IsDaytime(DateTimeOffset time) => time.Hour is >= 6 and < 18;

    public static string GetDayLabel(DateOnly date, DateOnly today) => (date.DayNumber - today.DayNumber) switch
    {
        0 => "今天",
        1 => "明天",
        2 => "后天",
        _ => WeekdayNames[(int)date.DayOfWeek],
    };

    public static string GetHourLabel(DateTimeOffset forecastTime, DateOnly today)
    {
        var date = DateOnly.FromDateTime(forecastTime.DateTime);
        var time = forecastTime.ToString("HH:mm", CultureInfo.InvariantCulture);
        return date == today ? time : $"{GetDayLabel(date, today)} {time}";
    }
}
