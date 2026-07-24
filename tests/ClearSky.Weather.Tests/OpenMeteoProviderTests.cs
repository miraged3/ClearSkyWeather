using System.Net;
using System.Text;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Providers.OpenMeteo;
using Microsoft.Extensions.Options;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class OpenMeteoProviderTests
{
    private static readonly WeatherLocation Shanghai =
        new("上海", 31.23, 121.47, "Asia/Shanghai");

    [TestMethod]
    public async Task GetWeatherAsyncMapsCurrentHourlyAndDailyData()
    {
        var handler = new OpenMeteoStubHandler();
        var provider = CreateProvider(handler);

        var result = await provider.GetWeatherAsync(
            new WeatherQuery(Shanghai),
            CancellationToken.None);

        Assert.AreEqual("open-meteo", result.ProviderId);
        Assert.AreEqual(26.5, result.Current.TemperatureCelsius);
        Assert.AreEqual(28.1, result.Current.FeelsLikeCelsius);
        Assert.AreEqual(72, result.Current.HumidityPercent);
        Assert.AreEqual(WeatherCondition.PartlyCloudy, result.Current.Condition);
        Assert.AreEqual(new DateTimeOffset(2026, 7, 15, 16, 0, 0, TimeSpan.FromHours(8)),
            result.Current.ObservedAt);
        Assert.IsNotNull(result.Current.Details);
        Assert.AreEqual("东南风", result.Current.Details.WindDirection);
        Assert.AreEqual("3", result.Current.Details.WindScale);
        Assert.AreEqual(16, result.Current.Details.VisibilityKilometers);
        Assert.HasCount(2, result.Hourly);
        Assert.AreEqual(WeatherCondition.Rain, result.Hourly[1].Condition);
        Assert.HasCount(2, result.Daily);
        Assert.AreEqual(new DateOnly(2026, 7, 15), result.Daily[0].Date);
        Assert.AreEqual(18, result.Daily[0].MinimumTemperatureCelsius);
        Assert.AreEqual(29, result.Daily[0].MaximumTemperatureCelsius);
        Assert.IsNotNull(handler.LastForecastUri);
        Assert.Contains("forecast_hours=24", handler.LastForecastUri.Query);
        Assert.Contains("timeformat=unixtime", handler.LastForecastUri.Query);
    }

    [TestMethod]
    public async Task GetWeatherAsyncLocalizesGeneratedDescriptionsInEnglish()
    {
        var provider = CreateProvider(new OpenMeteoStubHandler());

        var weather = await provider.GetWeatherAsync(
            new WeatherQuery(Shanghai, "en"), CancellationToken.None);
        var airQuality = await provider.GetAirQualityAsync(
            new WeatherQuery(Shanghai, "en"), CancellationToken.None);

        Assert.AreEqual("Partly cloudy", weather.Current.Description);
        Assert.AreEqual("SE", weather.Current.Details?.WindDirection);
        Assert.AreEqual("Unhealthy for sensitive groups", airQuality?.Category);
    }

    [TestMethod]
    public async Task SearchLocationsAsyncMapsLocalizedLocation()
    {
        var handler = new OpenMeteoStubHandler();
        var provider = CreateProvider(handler);

        var results = await provider.SearchLocationsAsync(
            "上海",
            "zh-CN",
            CancellationToken.None);

        Assert.HasCount(1, results);
        Assert.AreEqual("上海", results[0].Location.DisplayName);
        Assert.AreEqual("1796236", results[0].Location.ProviderLocationId);
        Assert.AreEqual("Asia/Shanghai", results[0].Location.TimeZoneId);
        Assert.AreEqual("上海市", results[0].AdministrativeArea);
        Assert.AreEqual("中国", results[0].Country);
        Assert.AreEqual("open-meteo", results[0].ProviderId);
        Assert.IsNotNull(handler.LastGeocodingUri);
        Assert.Contains("language=zh", handler.LastGeocodingUri.Query);
    }

    [TestMethod]
    public async Task GetAirQualityAsyncMapsAqiPollutantsAndAttribution()
    {
        var provider = CreateProvider(new OpenMeteoStubHandler());

        var result = await provider.GetAirQualityAsync(
            new WeatherQuery(Shanghai),
            CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.AreEqual("118", result.Aqi);
        Assert.AreEqual("对敏感人群不健康", result.Category);
        Assert.AreEqual("PM2.5", result.PrimaryPollutant);
        Assert.HasCount(2, result.Pollutants);
        Assert.AreEqual("Open-Meteo / CAMS", result.AttributionName);
        Assert.AreEqual("https://open-meteo.com/", result.AttributionUrls[0]);
    }

    [TestMethod]
    public async Task HttpErrorsExposeStatusCodeWithoutResponseBody()
    {
        var provider = CreateProvider(new OpenMeteoStubHandler
        {
            ResponseStatusCode = HttpStatusCode.TooManyRequests,
        });

        var exception = await Assert.ThrowsAsync<OpenMeteoException>(() =>
            provider.GetWeatherAsync(new WeatherQuery(Shanghai), CancellationToken.None));

        Assert.AreEqual(HttpStatusCode.TooManyRequests, exception.StatusCode);
        Assert.DoesNotContain("private response", exception.Message);
    }

    [TestMethod]
    [DataRow(0, WeatherCondition.Clear)]
    [DataRow(2, WeatherCondition.PartlyCloudy)]
    [DataRow(3, WeatherCondition.Overcast)]
    [DataRow(45, WeatherCondition.Fog)]
    [DataRow(56, WeatherCondition.FreezingRain)]
    [DataRow(65, WeatherCondition.Rain)]
    [DataRow(75, WeatherCondition.Snow)]
    [DataRow(95, WeatherCondition.Thunderstorm)]
    [DataRow(99, WeatherCondition.Hail)]
    [DataRow(100, WeatherCondition.Unknown)]
    public void WmoCodesMapToDomainConditions(int code, WeatherCondition expected) =>
        Assert.AreEqual(expected, OpenMeteoConditionMapper.Map(code).Condition);

    private static OpenMeteoProvider CreateProvider(HttpMessageHandler handler) => new(
        new StubHttpClientFactory(handler),
        Options.Create(new OpenMeteoOptions()));

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class OpenMeteoStubHandler : HttpMessageHandler
    {
        public HttpStatusCode ResponseStatusCode { get; init; } = HttpStatusCode.OK;

        public Uri? LastForecastUri { get; private set; }

        public Uri? LastGeocodingUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var uri = request.RequestUri ?? throw new InvalidOperationException("Missing request URI.");
            string json;
            if (uri.Host == "api.open-meteo.com")
            {
                LastForecastUri = uri;
                json = ForecastJson;
            }
            else if (uri.Host == "geocoding-api.open-meteo.com")
            {
                LastGeocodingUri = uri;
                json = GeocodingJson;
            }
            else if (uri.Host == "air-quality-api.open-meteo.com")
            {
                json = AirQualityJson;
            }
            else
            {
                throw new InvalidOperationException($"Unexpected Open-Meteo host: {uri.Host}");
            }

            return Task.FromResult(new HttpResponseMessage(ResponseStatusCode)
            {
                Content = new StringContent(
                    ResponseStatusCode == HttpStatusCode.OK ? json : "private response",
                    Encoding.UTF8,
                    "application/json"),
            });
        }

        private const string ForecastJson = """
            {
              "utc_offset_seconds": 28800,
              "timezone": "Asia/Shanghai",
              "current": {
                "time": 1784102400,
                "temperature_2m": 26.5,
                "relative_humidity_2m": 72,
                "apparent_temperature": 28.1,
                "precipitation": 0.0,
                "weather_code": 2,
                "cloud_cover": 42,
                "pressure_msl": 1003.2,
                "wind_speed_10m": 14.0,
                "wind_direction_10m": 135,
                "visibility": 16000,
                "dew_point_2m": 21.0
              },
              "hourly": {
                "time": [1784102400, 1784106000],
                "temperature_2m": [26.5, 25.2],
                "weather_code": [2, 61]
              },
              "daily": {
                "time": [1784044800, 1784131200],
                "temperature_2m_min": [18.0, 19.0],
                "temperature_2m_max": [29.0, 30.0],
                "weather_code": [2, 95]
              }
            }
            """;

        private const string GeocodingJson = """
            {
              "results": [
                {
                  "id": 1796236,
                  "name": "上海",
                  "latitude": 31.22222,
                  "longitude": 121.45806,
                  "timezone": "Asia/Shanghai",
                  "country": "中国",
                  "admin1": "上海市",
                  "admin2": "上海市"
                }
              ]
            }
            """;

        private const string AirQualityJson = """
            {
              "utc_offset_seconds": 28800,
              "current_units": {
                "pm2_5": "μg/m³",
                "pm10": "μg/m³"
              },
              "current": {
                "time": 1784102400,
                "us_aqi": 118,
                "us_aqi_pm2_5": 118,
                "us_aqi_pm10": 42,
                "pm2_5": 43.3,
                "pm10": 48.0
              }
            }
            """;
    }
}
