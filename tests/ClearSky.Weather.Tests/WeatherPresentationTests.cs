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
        Assert.AreEqual("☀", WeatherPresentation.GetIconGlyph(WeatherCondition.Clear, true));
        Assert.AreEqual("☾", WeatherPresentation.GetIconGlyph(WeatherCondition.Clear, false));
        Assert.AreEqual("☂", WeatherPresentation.GetIconGlyph(WeatherCondition.Rain, true));
        Assert.AreNotEqual(
            WeatherPresentation.GetIconGlyph(WeatherCondition.PartlyCloudy, true),
            WeatherPresentation.GetIconGlyph(WeatherCondition.PartlyCloudy, false));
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
    public void HourLabelMarksForecastsAfterToday()
    {
        var today = new DateOnly(2026, 7, 15);
        var tonight = new DateTimeOffset(2026, 7, 15, 23, 0, 0, TimeSpan.FromHours(8));
        var tomorrow = tonight.AddHours(2);

        Assert.AreEqual("23:00", WeatherPresentation.GetHourLabel(tonight, today));
        Assert.AreEqual("明天 01:00", WeatherPresentation.GetHourLabel(tomorrow, today));
    }
}
