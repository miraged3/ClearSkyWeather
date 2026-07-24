using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Services;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class WeatherBackgroundStateServiceTests
{
    [TestMethod]
    public void PublishUpdatesCurrentBackgroundAndRaisesEvent()
    {
        var service = new WeatherBackgroundStateService();
        var state = new WeatherBackgroundState(
            WeatherCondition.Rain,
            new DateTimeOffset(2026, 7, 24, 14, 0, 0, TimeSpan.FromHours(8)));
        WeatherBackgroundState? published = null;
        service.BackgroundChanged += (_, value) => published = value;

        service.Publish(state);

        Assert.AreEqual(state, service.Current);
        Assert.AreEqual(state, published);
    }
}
