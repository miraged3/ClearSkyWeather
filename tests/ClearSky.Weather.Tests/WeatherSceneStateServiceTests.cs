using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Rendering;
using ClearSky.Weather.Services;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class WeatherSceneStateServiceTests
{
    [TestMethod]
    public void ClearPreviewRestoresLatestLiveScene()
    {
        var service = new WeatherSceneStateService();
        var firstLive = CreateScene(WeatherCondition.Clear, hour: 9);
        var preview = CreateScene(WeatherCondition.Snow, hour: 22);
        var latestLive = CreateScene(WeatherCondition.Rain, hour: 14);

        service.Publish(firstLive);
        service.SetPreview(preview);
        service.Publish(latestLive);

        Assert.IsTrue(service.IsPreviewing);
        Assert.AreEqual(preview, service.Current);
        Assert.AreEqual(latestLive, service.Live);

        service.ClearPreview();

        Assert.IsFalse(service.IsPreviewing);
        Assert.AreEqual(latestLive, service.Current);
    }

    private static WeatherSceneInput CreateScene(
        WeatherCondition condition,
        int hour) => WeatherSceneInput.Neutral with
        {
            Condition = condition,
            LocalTime = new DateTimeOffset(2026, 7, 17, hour, 0, 0, TimeSpan.FromHours(8)),
        };
}
