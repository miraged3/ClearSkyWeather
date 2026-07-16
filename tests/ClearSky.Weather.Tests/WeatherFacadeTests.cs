using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Infrastructure.Providers.QWeather;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class WeatherFacadeTests
{
    [TestMethod]
    public async Task SavedProviderSelectionTakesEffectOnNextRequest()
    {
        var settingsService = new MutableSettingsService(CreateSettings("mock"));
        var registry = new WeatherProviderRegistry([
            new StubProvider("mock"),
            new StubProvider("qweather"),
        ]);
        var facade = new WeatherFacade(
            registry,
            settingsService,
            new StubSnapshotStore(),
            new StubAirQualityStore(),
            new StubWeatherAlertsStore(),
            TimeProvider.System);
        var query = new WeatherQuery(new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai"));

        var first = await facade.GetWeatherAsync(query, CancellationToken.None);
        settingsService.Save(CreateSettings("qweather"));
        var second = await facade.GetWeatherAsync(query, CancellationToken.None);

        Assert.AreEqual("mock", first.Snapshot.ProviderId);
        Assert.AreEqual("qweather", second.Snapshot.ProviderId);
    }

    [TestMethod]
    public async Task FreshCacheAvoidsProviderRequest()
    {
        var provider = new StubProvider("mock");
        var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
        var cachedSnapshot = CreateSnapshot("mock", location, 18);
        var store = new StubSnapshotStore
        {
            Entry = new WeatherCacheEntry(cachedSnapshot, DateTimeOffset.UtcNow.AddMinutes(5)),
        };
        var facade = new WeatherFacade(
            new WeatherProviderRegistry([provider]),
            new MutableSettingsService(CreateSettings("mock")),
            store,
            new StubAirQualityStore(),
            new StubWeatherAlertsStore(),
            TimeProvider.System);

        var result = await facade.GetWeatherAsync(new WeatherQuery(location), CancellationToken.None);

        Assert.IsTrue(result.IsFromCache);
        Assert.IsFalse(result.IsStale);
        Assert.AreEqual(18, result.Snapshot.Current.TemperatureCelsius);
        Assert.AreEqual(0, provider.RequestCount);
    }

    [TestMethod]
    public async Task ExpiredCacheIsReturnedWhenProviderFails()
    {
        var provider = new StubProvider("mock") { ShouldFail = true };
        var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
        var store = new StubSnapshotStore
        {
            Entry = new WeatherCacheEntry(
                CreateSnapshot("mock", location, 18),
                DateTimeOffset.UtcNow.AddMinutes(-1)),
        };
        var facade = new WeatherFacade(
            new WeatherProviderRegistry([provider]),
            new MutableSettingsService(CreateSettings("mock")),
            store,
            new StubAirQualityStore(),
            new StubWeatherAlertsStore(),
            TimeProvider.System);

        var result = await facade.GetWeatherAsync(new WeatherQuery(location), CancellationToken.None);

        Assert.IsTrue(result.IsFromCache);
        Assert.IsTrue(result.IsStale);
        Assert.AreEqual(18, result.Snapshot.Current.TemperatureCelsius);
        Assert.AreEqual(1, provider.RequestCount);
    }

    [TestMethod]
    public async Task AirQualityFailureDoesNotHideWeather()
    {
        var provider = new StubProvider("mock")
        {
            SupportsAirQuality = true,
            ShouldFailAirQuality = true,
        };
        var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
        var facade = new WeatherFacade(
            new WeatherProviderRegistry([provider]),
            new MutableSettingsService(CreateSettings("mock")),
            new StubSnapshotStore(),
            new StubAirQualityStore(),
            new StubWeatherAlertsStore(),
            TimeProvider.System);

        var result = await facade.GetWeatherAsync(new WeatherQuery(location), CancellationToken.None);

        Assert.AreEqual(20, result.Snapshot.Current.TemperatureCelsius);
        Assert.IsNull(result.Snapshot.AirQuality);
        Assert.AreEqual(AirQualityStatus.Unavailable, result.AirQualityStatus);
        Assert.AreEqual(1, provider.AirQualityRequestCount);
    }

    [TestMethod]
    public async Task WeatherAlertsFailureDoesNotHideWeather()
    {
        var provider = new StubProvider("mock")
        {
            SupportsWeatherAlerts = true,
            ShouldFailWeatherAlerts = true,
        };
        var location = new WeatherLocation("上海", 31.23, 121.47, "Asia/Shanghai");
        var facade = new WeatherFacade(
            new WeatherProviderRegistry([provider]),
            new MutableSettingsService(CreateSettings("mock")),
            new StubSnapshotStore(),
            new StubAirQualityStore(),
            new StubWeatherAlertsStore(),
            TimeProvider.System);

        var result = await facade.GetWeatherAsync(new WeatherQuery(location), CancellationToken.None);

        Assert.AreEqual(20, result.Snapshot.Current.TemperatureCelsius);
        Assert.IsNull(result.Snapshot.WeatherAlerts);
        Assert.AreEqual(WeatherAlertsStatus.Unavailable, result.WeatherAlertsStatus);
        Assert.AreEqual(1, provider.WeatherAlertsRequestCount);
    }

    private static WeatherProviderSettings CreateSettings(string providerId) => new(
        providerId,
        new QWeatherRuntimeSettings(false, string.Empty, string.Empty,
            "zh", TimeSpan.FromSeconds(10), "24h", "7d"));

    private sealed class MutableSettingsService(WeatherProviderSettings settings)
        : IWeatherProviderSettingsService
    {
        public WeatherProviderSettings Load() => settings;

        public void Save(WeatherProviderSettings newSettings) => settings = newSettings;
    }

    private static WeatherSnapshot CreateSnapshot(
        string providerId,
        WeatherLocation location,
        double temperature)
    {
        var now = DateTimeOffset.UtcNow;
        return new WeatherSnapshot(providerId, location, now,
            new CurrentWeather(now, temperature, temperature, 50, WeatherCondition.Clear, "晴"), [], []);
    }

    private sealed class StubProvider(string providerId) : IWeatherProvider
    {
        public int RequestCount { get; private set; }

        public int AirQualityRequestCount { get; private set; }

        public int WeatherAlertsRequestCount { get; private set; }

        public bool ShouldFail { get; init; }

        public bool SupportsAirQuality { get; init; }

        public bool ShouldFailAirQuality { get; init; }

        public bool SupportsWeatherAlerts { get; init; }

        public bool ShouldFailWeatherAlerts { get; init; }

        public string ProviderId => providerId;

        public WeatherCapabilities Capabilities => WeatherCapabilities.Current |
            (SupportsAirQuality ? WeatherCapabilities.AirQuality : WeatherCapabilities.None) |
            (SupportsWeatherAlerts ? WeatherCapabilities.Alerts : WeatherCapabilities.None);

        public Task<WeatherSnapshot> GetWeatherAsync(WeatherQuery query, CancellationToken cancellationToken)
        {
            RequestCount++;
            return ShouldFail
                ? Task.FromException<WeatherSnapshot>(new HttpRequestException("offline"))
                : Task.FromResult(CreateSnapshot(ProviderId, query.Location, 20));
        }

        public Task<AirQuality?> GetAirQualityAsync(
            WeatherQuery query,
            CancellationToken cancellationToken)
        {
            AirQualityRequestCount++;
            return ShouldFailAirQuality
                ? Task.FromException<AirQuality?>(new HttpRequestException("offline"))
                : Task.FromResult<AirQuality?>(new AirQuality(
                    DateTimeOffset.UtcNow,
                    "42",
                    "优",
                    null,
                    "适合户外活动。",
                    [],
                    "测试数据",
                    []));
        }

        public Task<WeatherAlertSet?> GetWeatherAlertsAsync(
            WeatherQuery query,
            CancellationToken cancellationToken)
        {
            WeatherAlertsRequestCount++;
            return ShouldFailWeatherAlerts
                ? Task.FromException<WeatherAlertSet?>(new HttpRequestException("offline"))
                : Task.FromResult<WeatherAlertSet?>(new WeatherAlertSet(
                    DateTimeOffset.UtcNow,
                    [],
                    []));
        }

        public Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
            string keyword,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LocationSearchResult>>([]);
    }

    private sealed class StubSnapshotStore : IWeatherSnapshotStore
    {
        public WeatherCacheEntry? Entry { get; init; }

        public Task<WeatherCacheEntry?> GetAsync(
            WeatherLocation location,
            string providerId,
            CancellationToken cancellationToken = default) => Task.FromResult(Entry);

        public Task SaveAsync(
            WeatherSnapshot snapshot,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubAirQualityStore : IAirQualityStore
    {
        public AirQualityCacheEntry? Entry { get; init; }

        public Task<AirQualityCacheEntry?> GetAirQualityAsync(
            WeatherLocation location,
            string providerId,
            CancellationToken cancellationToken = default) => Task.FromResult(Entry);

        public Task SaveAirQualityAsync(
            WeatherLocation location,
            string providerId,
            AirQuality airQuality,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubWeatherAlertsStore : IWeatherAlertsStore
    {
        public WeatherAlertsCacheEntry? Entry { get; init; }

        public Task<WeatherAlertsCacheEntry?> GetWeatherAlertsAsync(
            WeatherLocation location,
            string providerId,
            CancellationToken cancellationToken = default) => Task.FromResult(Entry);

        public Task SaveWeatherAlertsAsync(
            WeatherLocation location,
            string providerId,
            WeatherAlertSet weatherAlerts,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<WeatherAlertDetails?> FindWeatherAlertAsync(
            string providerId,
            string alertId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<WeatherAlertDetails?>(null);
    }
}
