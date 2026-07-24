using ClearSky.Weather.Core.Providers;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class WeatherProviderAttributionCatalogTests
{
    [TestMethod]
    [DataRow("open-meteo", "Open-Meteo", "Open-Meteo", "https://open-meteo.com/")]
    [DataRow("qweather", "和风天气", "QWeather", "https://www.qweather.com/")]
    public void RegisteredProviderHasClickableAttribution(
        string providerId,
        string expectedChineseName,
        string expectedEnglishName,
        string expectedUri)
    {
        var attribution = WeatherProviderAttributionCatalog.GetRequired(providerId);

        Assert.AreEqual(expectedChineseName, attribution.ChineseName);
        Assert.AreEqual(expectedEnglishName, attribution.EnglishName);
        Assert.AreEqual(expectedUri, attribution.WebsiteUri.AbsoluteUri);
    }

    [TestMethod]
    public void ProviderWithoutAttributionCannotBeDisplayedSilently()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            WeatherProviderAttributionCatalog.GetRequired("unregistered-provider"));
    }
}
