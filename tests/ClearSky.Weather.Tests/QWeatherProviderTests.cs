using System.Net;
using System.Text;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Providers.QWeather;
using ClearSky.Weather.Infrastructure.Providers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class QWeatherProviderTests
{
    [TestMethod]
    public void HostNormalizerAcceptsBareHttpAndHttpsAddresses()
    {
        Assert.IsTrue(QWeatherHostNormalizer.TryNormalize("abc.qweatherapi.com", out var bare));
        Assert.IsTrue(QWeatherHostNormalizer.TryNormalize("http://abc.qweatherapi.com", out var http));
        Assert.IsTrue(QWeatherHostNormalizer.TryNormalize("https://abc.qweatherapi.com", out var https));

        Assert.AreEqual("https://abc.qweatherapi.com/", bare);
        Assert.AreEqual(bare, http);
        Assert.AreEqual(bare, https);
    }

    [TestMethod]
    public async Task GetWeatherAsyncMapsResponsesAndAddsApiKey()
    {
        var handler = new QWeatherStubHandler();
        var provider = new QWeatherProvider(
            new StubHttpClientFactory(handler),
            new StubSettingsService(new WeatherProviderSettings(
                "qweather",
                new QWeatherRuntimeSettings(
                    true,
                    "https://example.qweatherapi.com/",
                    "test-key",
                    "zh",
                    TimeSpan.FromSeconds(10),
                    "24h",
                    "7d"))));
        var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");

        var result = await provider.GetWeatherAsync(new WeatherQuery(location), CancellationToken.None);

        Assert.AreEqual("qweather", result.ProviderId);
        Assert.AreEqual(26d, result.Current.TemperatureCelsius);
        Assert.AreEqual(WeatherCondition.Cloudy, result.Current.Condition);
        Assert.IsNotNull(result.Current.Details);
        Assert.AreEqual("东南风", result.Current.Details.WindDirection);
        Assert.AreEqual(123d, result.Current.Details.WindDirectionDegrees);
        Assert.AreEqual("1", result.Current.Details.WindScale);
        Assert.AreEqual(3d, result.Current.Details.WindSpeedKilometersPerHour);
        Assert.AreEqual(0d, result.Current.Details.PrecipitationMillimeters);
        Assert.AreEqual(1003d, result.Current.Details.PressureHectopascals);
        Assert.AreEqual(16d, result.Current.Details.VisibilityKilometers);
        Assert.AreEqual(10, result.Current.Details.CloudCoverPercent);
        Assert.AreEqual(21d, result.Current.Details.DewPointCelsius);
        Assert.AreEqual(2, result.Hourly.Count);
        Assert.AreEqual(2, result.Daily.Count);
        Assert.AreEqual(3, handler.RequestCount);
        Assert.IsTrue(handler.AllRequestsAuthenticated);
    }

    [TestMethod]
    [DataRow("100", WeatherCondition.Clear)]
    [DataRow("101", WeatherCondition.Cloudy)]
    [DataRow("103", WeatherCondition.PartlyCloudy)]
    [DataRow("104", WeatherCondition.Overcast)]
    [DataRow("302", WeatherCondition.Thunderstorm)]
    [DataRow("304", WeatherCondition.Hail)]
    [DataRow("305", WeatherCondition.Rain)]
    [DataRow("313", WeatherCondition.FreezingRain)]
    [DataRow("404", WeatherCondition.Sleet)]
    [DataRow("400", WeatherCondition.Snow)]
    [DataRow("509", WeatherCondition.Fog)]
    [DataRow("502", WeatherCondition.Haze)]
    [DataRow("507", WeatherCondition.SandDust)]
    [DataRow("900", WeatherCondition.Hot)]
    [DataRow("901", WeatherCondition.Cold)]
    [DataRow("999", WeatherCondition.Unknown)]
    public void WeatherIconCodesMapToSpecificConditions(
        string icon,
        WeatherCondition expected) =>
        Assert.AreEqual(expected, QWeatherConditionMapper.Map(icon));

    [TestMethod]
    public async Task SearchLocationsAsyncMapsCityResultsAndAddsApiKey()
    {
        var handler = new QWeatherStubHandler();
        var provider = new QWeatherProvider(
            new StubHttpClientFactory(handler),
            new StubSettingsService(new WeatherProviderSettings(
                "qweather",
                new QWeatherRuntimeSettings(
                    true,
                    "example.qweatherapi.com",
                    "test-key",
                    "zh",
                    TimeSpan.FromSeconds(10),
                    "24h",
                    "7d"))));

        var results = await provider.SearchLocationsAsync("上海", "zh", CancellationToken.None);

        Assert.HasCount(1, results);
        Assert.AreEqual("上海", results[0].Location.DisplayName);
        Assert.AreEqual("101020100", results[0].Location.ProviderLocationId);
        Assert.AreEqual(31.23, results[0].Location.Latitude, 0.001);
        Assert.AreEqual("上海", results[0].AdministrativeArea);
        Assert.IsTrue(handler.AllRequestsAuthenticated);
    }

    [TestMethod]
    public async Task GetAirQualityAsyncMapsLocalIndexPollutantsAndAttribution()
    {
        var handler = new QWeatherStubHandler();
        var provider = new QWeatherProvider(
            new StubHttpClientFactory(handler),
            new StubSettingsService(new WeatherProviderSettings(
                "qweather",
                new QWeatherRuntimeSettings(
                    true,
                    "https://example.qweatherapi.com/",
                    "test-key",
                    "zh",
                    TimeSpan.FromSeconds(10),
                    "24h",
                    "7d"))));
        var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");

        var result = await provider.GetAirQualityAsync(
            new WeatherQuery(location), CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.AreEqual("42", result.Aqi);
        Assert.AreEqual("优", result.Category);
        Assert.AreEqual("PM2.5", result.PrimaryPollutant);
        Assert.HasCount(2, result.Pollutants);
        Assert.AreEqual(
            "https://developer.qweather.com/attribution.html",
            result.AttributionUrls[0]);
        Assert.IsTrue(handler.AllRequestsAuthenticated);
    }

    [TestMethod]
    public async Task GetWeatherAlertsAsyncMapsAndRemovesSupersededAlerts()
    {
        var handler = new QWeatherStubHandler();
        var provider = new QWeatherProvider(
            new StubHttpClientFactory(handler),
            new StubSettingsService(new WeatherProviderSettings(
                "qweather",
                new QWeatherRuntimeSettings(
                    true,
                    "https://example.qweatherapi.com/",
                    "test-key",
                    "zh",
                    TimeSpan.FromSeconds(10),
                    "24h",
                    "7d"))));
        var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");

        var result = await provider.GetWeatherAlertsAsync(
            new WeatherQuery(location), CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.HasCount(1, result.Alerts);
        Assert.AreEqual("alert-new", result.Alerts[0].Id);
        Assert.AreEqual(WeatherAlertSeverity.Minor, result.Alerts[0].Severity);
        Assert.AreEqual(WeatherAlertKind.Wind, result.Alerts[0].Kind);
        Assert.AreEqual("update", result.Alerts[0].MessageType);
        Assert.AreEqual("alert-old", result.Alerts[0].Supersedes[0]);
        Assert.HasCount(2, result.Attributions);
        Assert.IsTrue(handler.AllRequestsAuthenticated);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubSettingsService(WeatherProviderSettings settings)
        : IWeatherProviderSettingsService
    {
        public WeatherProviderSettings Load() => settings;

        public void Save(WeatherProviderSettings newSettings) => settings = newSettings;
    }

    private sealed class QWeatherStubHandler : HttpMessageHandler
    {
        private int _requestCount;
        private int _authenticatedRequestCount;

        public int RequestCount => _requestCount;

        public bool AllRequestsAuthenticated => _requestCount == _authenticatedRequestCount;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requestCount);
            if (request.Headers.TryGetValues("X-QW-Api-Key", out var values) && values.Single() == "test-key")
            {
                Interlocked.Increment(ref _authenticatedRequestCount);
            }

            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path switch
            {
                "/v7/weather/now" => NowJson,
                "/v7/weather/24h" => HourlyJson,
                "/v7/weather/7d" => DailyJson,
                "/geo/v2/city/lookup" => LocationJson,
                "/airquality/v1/current/31.23/121.47" => AirQualityJson,
                "/weatheralert/v1/current/31.23/121.47" => WeatherAlertsJson,
                _ => throw new InvalidOperationException($"Unexpected QWeather path: {path}"),
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }

        private const string NowJson = """
            {
              "code": "200",
              "updateTime": "2026-07-15T16:00+08:00",
              "now": {
                "obsTime": "2026-07-15T15:50+08:00",
                "temp": "26",
                "feelsLike": "28",
                "icon": "101",
                "text": "多云",
                "humidity": "72",
                "wind360": "123",
                "windDir": "东南风",
                "windScale": "1",
                "windSpeed": "3",
                "precip": "0.0",
                "pressure": "1003",
                "vis": "16",
                "cloud": "10",
                "dew": "21"
              }
            }
            """;

        private const string HourlyJson = """
            {
              "code": "200",
              "hourly": [
                { "fxTime": "2026-07-15T17:00+08:00", "temp": "25", "icon": "101", "text": "多云" },
                { "fxTime": "2026-07-15T18:00+08:00", "temp": "24", "icon": "305", "text": "小雨" }
              ]
            }
            """;

        private const string DailyJson = """
            {
              "code": "200",
              "daily": [
                { "fxDate": "2026-07-15", "tempMax": "30", "tempMin": "23", "iconDay": "101", "textDay": "多云" },
                { "fxDate": "2026-07-16", "tempMax": "29", "tempMin": "22", "iconDay": "305", "textDay": "小雨" }
              ]
            }
            """;

        private const string LocationJson = """
            {
              "code": "200",
              "location": [
                {
                  "name": "上海",
                  "id": "101020100",
                  "lat": "31.23",
                  "lon": "121.47",
                  "adm1": "上海",
                  "adm2": "上海",
                  "country": "中国",
                  "tz": "Asia/Shanghai"
                }
              ]
            }
            """;

        private const string AirQualityJson = """
            {
              "metadata": {
                "attributions": ["https://developer.qweather.com/attribution.html"]
              },
              "indexes": [
                {
                  "code": "cn-mee",
                  "aqiDisplay": "42",
                  "level": "1",
                  "category": "优",
                  "primaryPollutant": { "code": "pm2p5", "name": "PM2.5" },
                  "health": {
                    "advice": { "generalPopulation": "适合户外活动。" }
                  }
                },
                {
                  "code": "qaqi",
                  "aqiDisplay": "0.8",
                  "category": "优"
                }
              ],
              "pollutants": [
                {
                  "code": "pm2p5",
                  "name": "PM2.5",
                  "concentration": { "value": 18.0, "unit": "μg/m3" }
                },
                {
                  "code": "pm10",
                  "name": "PM10",
                  "concentration": { "value": 36.0, "unit": "μg/m3" }
                }
              ]
            }
            """;

        private const string WeatherAlertsJson = """
            {
              "metadata": {
                "zeroResult": false,
                "attributions": [
                  "https://developer.qweather.com/attribution.html",
                  "请以官方发布为准。"
                ]
              },
              "alerts": [
                {
                  "id": "alert-old",
                  "senderName": "上海中心气象台",
                  "issuedTime": "2026-07-16T09:00+08:00",
                  "messageType": { "code": "alert", "supersedes": [] },
                  "eventType": { "name": "大风", "code": "1006" },
                  "severity": "minor",
                  "color": { "code": "blue" },
                  "effectiveTime": "2026-07-16T09:00+08:00",
                  "onsetTime": "2026-07-16T10:00+08:00",
                  "expireTime": "2026-07-16T20:00+08:00",
                  "headline": "大风蓝色预警",
                  "description": "预计出现较强阵风。",
                  "criteria": "阵风达到预警标准。",
                  "instruction": "注意出行安全。"
                },
                {
                  "id": "alert-new",
                  "senderName": "上海中心气象台",
                  "issuedTime": "2026-07-16T10:00+08:00",
                  "messageType": { "code": "update", "supersedes": ["alert-old"] },
                  "eventType": { "name": "大风", "code": "1006" },
                  "severity": "minor",
                  "color": { "code": "blue" },
                  "effectiveTime": "2026-07-16T10:00+08:00",
                  "onsetTime": "2026-07-16T11:00+08:00",
                  "expireTime": "2026-07-16T22:00+08:00",
                  "headline": "更新大风蓝色预警",
                  "description": "大风预警信息已更新。",
                  "criteria": "阵风达到预警标准。",
                  "instruction": "关好门窗，注意出行安全。"
                }
              ]
            }
            """;
    }
}
