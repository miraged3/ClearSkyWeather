using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Providers.Mock;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class MockWeatherProviderTests
{
    [TestMethod]
    public async Task GetWeatherAsyncReturnsCompleteStarterSnapshot()
    {
        var provider = new MockWeatherProvider();
        var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
        var result = await provider.GetWeatherAsync(new WeatherQuery(location), CancellationToken.None);

        Assert.AreEqual("mock", result.ProviderId);
        Assert.AreEqual(location, result.Location);
        Assert.AreEqual(7, result.Daily.Count);
        Assert.IsTrue(result.Hourly.Count > 0);
    }
}
