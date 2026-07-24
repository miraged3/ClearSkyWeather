using System.Net;
using System.Text;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Geocoding;
using Microsoft.Extensions.Options;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class BigDataCloudReverseGeocodingServiceTests
{
    [TestMethod]
    public async Task ReverseGeocodeAsyncReturnsCityAndLocalityDisplayName()
    {
        var handler = new StubHandler("""
            {
              "city": "上海市",
              "locality": "黄浦区"
            }
            """);
        var service = CreateService(handler);

        var result = await service.ReverseGeocodeAsync(
            31.23,
            121.47,
            "zh-CN",
            CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.AreEqual("上海市, 黄浦区", result.DisplayName);
        Assert.IsNotNull(handler.LastRequestUri);
        Assert.AreEqual("api.bigdatacloud.net", handler.LastRequestUri.Host);
        Assert.AreEqual("/data/reverse-geocode-client", handler.LastRequestUri.AbsolutePath);
        Assert.Contains("latitude=31.23", handler.LastRequestUri.Query);
        Assert.Contains("longitude=121.47", handler.LastRequestUri.Query);
        Assert.Contains("localityLanguage=zh-Hans", handler.LastRequestUri.Query);
    }

    [TestMethod]
    public async Task ReverseGeocodeAsyncReturnsNullWhenResponseHasNoPlaceName()
    {
        var service = CreateService(new StubHandler("""{ "city": "", "locality": "" }"""));

        var result = await service.ReverseGeocodeAsync(
            31.23,
            121.47,
            "zh",
            CancellationToken.None);

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task ReverseGeocodeAsyncMapsEnglishLanguageTag()
    {
        var handler = new StubHandler("""{ "city": "Shanghai", "locality": "Huangpu" }""");
        var service = CreateService(handler);

        var result = await service.ReverseGeocodeAsync(31.23, 121.47, "en-US");

        Assert.AreEqual("Shanghai, Huangpu", result?.DisplayName);
        Assert.IsNotNull(handler.LastRequestUri);
        Assert.Contains("localityLanguage=en", handler.LastRequestUri.Query);
    }

    [TestMethod]
    public void DisplayNameOmitsMissingOrDuplicateComponents()
    {
        Assert.AreEqual("黄浦区", new ReverseGeocodingResult("", "黄浦区").DisplayName);
        Assert.AreEqual("上海市", new ReverseGeocodingResult("上海市", "上海市").DisplayName);
    }

    [TestMethod]
    public async Task ReverseGeocodeAsyncRejectsInvalidCoordinates()
    {
        var service = CreateService(new StubHandler("{}"));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.ReverseGeocodeAsync(91, 121.47, "zh"));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.ReverseGeocodeAsync(31.23, 181, "zh"));
    }

    private static BigDataCloudReverseGeocodingService CreateService(
        HttpMessageHandler handler) => new(
        new StubHttpClientFactory(handler),
        Options.Create(new BigDataCloudOptions()));

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubHandler(string json) : HttpMessageHandler
    {
        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }
}
