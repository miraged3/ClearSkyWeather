using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;

namespace ClearSky.Weather.Infrastructure.Providers;

public sealed class WeatherAlertMonitor(
    IWeatherProviderRegistry registry,
    IWeatherProviderSettingsService settingsService,
    IWeatherLocationStore locationStore,
    IWeatherAlertsStore alertsStore,
    TimeProvider timeProvider) : IWeatherAlertMonitor
{
    private static readonly WeatherLocation FallbackLocation =
        new("上海", 31.23, 121.47, "Asia/Shanghai");
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    public async Task<WeatherAlertCheckResult?> CheckDefaultLocationAsync(
        CancellationToken cancellationToken = default)
    {
        var settings = settingsService.Load();
        if (!settings.WeatherAlertNotificationsEnabled)
        {
            return null;
        }

        var provider = registry.GetRequired(settings.DefaultProviderId);
        if (!provider.Capabilities.HasFlag(WeatherCapabilities.Alerts))
        {
            return null;
        }

        var location = await locationStore.GetDefaultAsync(cancellationToken) ?? FallbackLocation;
        var weatherAlerts = await provider.GetWeatherAlertsAsync(
            new WeatherQuery(
                location,
                settings.QWeather.Language,
                provider.ProviderId,
                ForceRefresh: true),
            cancellationToken);
        if (weatherAlerts is null)
        {
            return null;
        }

        try
        {
            await alertsStore.SaveWeatherAlertsAsync(
                location,
                provider.ProviderId,
                weatherAlerts,
                timeProvider.GetUtcNow().Add(CacheDuration),
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // A cache failure must not prevent a valid alert notification.
        }

        return new WeatherAlertCheckResult(provider.ProviderId, weatherAlerts);
    }
}
