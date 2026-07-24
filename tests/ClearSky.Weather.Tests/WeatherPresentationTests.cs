using ClearSky.Weather.Core.Models;
using ClearSky.Weather.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class WeatherPresentationTests
{
    [TestMethod]
    public void WeatherIconsDistinguishDayNightAndConditions()
    {
        Assert.AreEqual("clear-day.svg", GetIconName(WeatherCondition.Clear, true));
        Assert.AreEqual("clear-night.svg", GetIconName(WeatherCondition.Clear, false));
        Assert.AreEqual("rain.svg", GetIconName(WeatherCondition.Rain, true));
        Assert.AreNotEqual(
            GetIconName(WeatherCondition.PartlyCloudy, true),
            GetIconName(WeatherCondition.PartlyCloudy, false));
        Assert.AreEqual(
            "thunderstorms.json",
            Path.GetFileName(WeatherPresentation.GetAnimationSource(
                WeatherCondition.Thunderstorm, true).AbsolutePath));
    }

    [TestMethod]
    public void ForecastLabelsUseRelativeDaysAndWeekdays()
    {
        var today = new DateOnly(2026, 7, 15);

        Assert.AreEqual("今天", WeatherPresentation.GetDayLabel(today, today));
        Assert.AreEqual("明天", WeatherPresentation.GetDayLabel(today.AddDays(1), today));
        Assert.AreEqual("后天", WeatherPresentation.GetDayLabel(today.AddDays(2), today));
        Assert.AreEqual("周六", WeatherPresentation.GetDayLabel(today.AddDays(3), today));
    }

    [TestMethod]
    public void ForecastLabelsSupportEnglish()
    {
        var today = new DateOnly(2026, 7, 15);

        Assert.AreEqual("Today", WeatherPresentation.GetDayLabel(today, today, "en"));
        Assert.AreEqual("Tomorrow", WeatherPresentation.GetDayLabel(today.AddDays(1), today, "en"));
        Assert.AreEqual("Sat", WeatherPresentation.GetDayLabel(today.AddDays(3), today, "en"));
    }

    [TestMethod]
    public void HourLabelAlwaysUsesCompactTime()
    {
        var tonight = new DateTimeOffset(2026, 7, 15, 23, 0, 0, TimeSpan.FromHours(8));
        var tomorrow = tonight.AddHours(2);

        Assert.AreEqual("23:00", WeatherPresentation.GetHourLabel(tonight));
        Assert.AreEqual("01:00", WeatherPresentation.GetHourLabel(tomorrow));
    }

    private static string GetIconName(WeatherCondition condition, bool isDaytime) =>
        Path.GetFileName(WeatherPresentation.GetIconSource(condition, isDaytime).AbsolutePath);
}
