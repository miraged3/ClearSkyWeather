using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Infrastructure.Providers.QWeather;

namespace ClearSky.Weather.Tests;

[TestClass]
public sealed class WeatherAlertMonitorTests
{
    private static readonly WeatherLocation Shanghai =
        new("上海", 31.23, 121.47, "Asia/Shanghai");
    private static readonly DateTimeOffset Now =
        new(2026, 7, 16, 8, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task DisabledNotificationsDoNotContactProvider()
    {
        var provider = new StubProvider(CreateAlerts());
        var monitor = CreateMonitor(provider, notificationsEnabled: false, new StubAlertsStore());

        var result = await monitor.CheckDefaultLocationAsync();

        Assert.IsNull(result);
        Assert.IsNull(provider.LastQuery);
    }

    [TestMethod]
    public async Task ChecksDefaultLocationAndCachesFreshAlerts()
    {
        var alerts = CreateAlerts();
        var provider = new StubProvider(alerts);
        var store = new StubAlertsStore();
        var monitor = CreateMonitor(provider, notificationsEnabled: true, store);

        var result = await monitor.CheckDefaultLocationAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual("qweather", result.ProviderId);
        Assert.AreSame(alerts, result.WeatherAlerts);
        Assert.AreEqual(Shanghai, provider.LastQuery?.Location);
        Assert.IsTrue(provider.LastQuery?.ForceRefresh);
        Assert.AreSame(alerts, store.SavedAlerts);
        Assert.AreEqual(Now.AddMinutes(10), store.ExpiresAt);
    }

    [TestMethod]
    public async Task EnabledNotificationsWithoutDefaultLocationDoNotContactProvider()
    {
        var provider = new StubProvider(CreateAlerts());
        var monitor = CreateMonitor(
            provider,
            notificationsEnabled: true,
            new StubAlertsStore(),
            new StubLocationStore(null));

        var result = await monitor.CheckDefaultLocationAsync();

        Assert.IsNull(result);
        Assert.IsNull(provider.LastQuery);
    }

    private static WeatherAlertMonitor CreateMonitor(
        StubProvider provider,
        bool notificationsEnabled,
        StubAlertsStore store,
        StubLocationStore? locationStore = null) =>
        new(
            new StubRegistry(provider),
            new StubSettingsService(CreateSettings(notificationsEnabled)),
            locationStore ?? new StubLocationStore(Shanghai),
            store,
            new StubTimeProvider(Now));

    private static WeatherProviderSettings CreateSettings(bool notificationsEnabled) =>
        new(
            "qweather",
            new QWeatherRuntimeSettings(
                true,
                "https://example.com",
                "key",
                "zh",
                TimeSpan.FromSeconds(10),
                "24h",
                "7d"),
            notificationsEnabled);

    private static WeatherAlertSet CreateAlerts() =>
        new(
            Now,
            [
                new WeatherAlert(
                    "alert-1",
                    "暴雨黄色预警",
                    "暴雨",
                    "上海中心气象台",
                    Now,
                    Now,
                    Now,
                    Now.AddHours(6),
                    WeatherAlertSeverity.Moderate,
                    "Yellow",
                    "预计未来六小时有强降雨。",
                    null,
                    "请注意防范。",
                    "Alert",
                    []),
            ],
            ["和风天气"]);

    private sealed class StubProvider(WeatherAlertSet alerts) : IWeatherProvider
    {
        public string ProviderId => "qweather";
        public WeatherCapabilities Capabilities => WeatherCapabilities.Alerts;
        public WeatherQuery? LastQuery { get; private set; }

        public Task<WeatherAlertSet?> GetWeatherAlertsAsync(
            WeatherQuery query,
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            return Task.FromResult<WeatherAlertSet?>(alerts);
        }

        public Task<WeatherSnapshot> GetWeatherAsync(
            WeatherQuery query,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<AirQuality?> GetAirQualityAsync(
            WeatherQuery query,
            CancellationToken cancellationToken) => Task.FromResult<AirQuality?>(null);

        public Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
            string keyword,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LocationSearchResult>>([]);
    }

    private sealed class StubRegistry(IWeatherProvider provider) : IWeatherProviderRegistry
    {
        public IWeatherProvider GetRequired(string providerId) => provider;
    }

    private sealed class StubSettingsService(WeatherProviderSettings settings)
        : IWeatherProviderSettingsService
    {
        public WeatherProviderSettings Load() => settings;
        public void Save(WeatherProviderSettings newSettings) => settings = newSettings;
    }

    private sealed class StubLocationStore(WeatherLocation? defaultLocation) : IWeatherLocationStore
    {
        public Task<WeatherLocation?> GetDefaultAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(defaultLocation);

        public Task<IReadOnlyList<WeatherLocation>> GetSavedAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WeatherLocation>>(
                defaultLocation is null ? [] : [defaultLocation]);

        public Task SaveAndSetDefaultAsync(
            WeatherLocation location,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SetDefaultAsync(
            WeatherLocation location,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RemoveAsync(
            WeatherLocation location,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubAlertsStore : IWeatherAlertsStore
    {
        public WeatherAlertSet? SavedAlerts { get; private set; }
        public DateTimeOffset? ExpiresAt { get; private set; }

        public Task<WeatherAlertsCacheEntry?> GetWeatherAlertsAsync(
            WeatherLocation location,
            string providerId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<WeatherAlertsCacheEntry?>(null);

        public Task SaveWeatherAlertsAsync(
            WeatherLocation location,
            string providerId,
            WeatherAlertSet weatherAlerts,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default)
        {
            SavedAlerts = weatherAlerts;
            ExpiresAt = expiresAt;
            return Task.CompletedTask;
        }

        public Task<WeatherAlertDetails?> FindWeatherAlertAsync(
            string providerId,
            string alertId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<WeatherAlertDetails?>(null);
    }

    private sealed class StubTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
