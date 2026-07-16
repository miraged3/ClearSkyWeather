using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;

namespace ClearSky.Weather.Infrastructure.Providers;

public sealed class WeatherFacade(
    IWeatherProviderRegistry registry,
    IWeatherProviderSettingsService settingsService,
    IWeatherSnapshotStore snapshotStore,
    IAirQualityStore airQualityStore,
    IWeatherAlertsStore weatherAlertsStore,
    TimeProvider timeProvider) : IWeatherFacade
{
    private static readonly TimeSpan WeatherCacheDuration = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan AirQualityCacheDuration = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan WeatherAlertsCacheDuration = TimeSpan.FromMinutes(10);

    public async Task<WeatherCacheEntry?> GetCachedWeatherAsync(
        WeatherQuery query,
        CancellationToken cancellationToken)
    {
        var provider = registry.GetRequired(query.ProviderId ?? settingsService.Load().DefaultProviderId);
        try
        {
            var weather = await snapshotStore.GetAsync(
                query.Location, provider.ProviderId, cancellationToken);
            if (weather is null)
            {
                return null;
            }

            var airQuality = provider.Capabilities.HasFlag(WeatherCapabilities.AirQuality)
                ? await TryGetCachedAirQualityAsync(query.Location, provider.ProviderId, cancellationToken)
                : null;
            var weatherAlerts = provider.Capabilities.HasFlag(WeatherCapabilities.Alerts)
                ? await TryGetCachedWeatherAlertsAsync(
                    query.Location, provider.ProviderId, cancellationToken)
                : null;
            return weather with
            {
                Snapshot = weather.Snapshot with
                {
                    AirQuality = airQuality?.AirQuality,
                    WeatherAlerts = weatherAlerts?.WeatherAlerts,
                },
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task<WeatherResult> GetWeatherAsync(
        WeatherQuery query,
        CancellationToken cancellationToken)
    {
        var provider = registry.GetRequired(query.ProviderId ?? settingsService.Load().DefaultProviderId);
        var cached = await GetCachedWeatherAsync(
            query with { ProviderId = provider.ProviderId }, cancellationToken);
        var now = timeProvider.GetUtcNow();
        WeatherSnapshot snapshot;
        var isFromCache = false;
        var isStale = false;
        if (!query.ForceRefresh && cached is not null && cached.ExpiresAt > now)
        {
            snapshot = cached.Snapshot with { AirQuality = null, WeatherAlerts = null };
            isFromCache = true;
        }
        else
        {
            try
            {
                snapshot = await provider.GetWeatherAsync(query, cancellationToken);
                try
                {
                    await snapshotStore.SaveAsync(
                        snapshot with { AirQuality = null, WeatherAlerts = null },
                        now.Add(WeatherCacheDuration),
                        cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception)
                {
                    // A local cache failure must not hide successfully downloaded weather.
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception) when (cached is not null)
            {
                snapshot = cached.Snapshot with { AirQuality = null, WeatherAlerts = null };
                isFromCache = true;
                isStale = true;
            }
        }

        var airQualityTask = ResolveAirQualityAsync(provider, query, now, cancellationToken);
        var weatherAlertsTask = ResolveWeatherAlertsAsync(provider, query, now, cancellationToken);
        await Task.WhenAll(airQualityTask, weatherAlertsTask);
        var (airQuality, airQualityStatus) = await airQualityTask;
        var (weatherAlerts, weatherAlertsStatus) = await weatherAlertsTask;
        return new WeatherResult(
            snapshot with { AirQuality = airQuality, WeatherAlerts = weatherAlerts },
            isFromCache,
            isStale,
            airQualityStatus,
            weatherAlertsStatus);
    }

    public Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
        string keyword,
        string language,
        CancellationToken cancellationToken)
    {
        var provider = registry.GetRequired(settingsService.Load().DefaultProviderId);
        if (!provider.Capabilities.HasFlag(WeatherCapabilities.LocationSearch))
        {
            return Task.FromResult<IReadOnlyList<LocationSearchResult>>([]);
        }

        return provider.SearchLocationsAsync(keyword, language, cancellationToken);
    }

    private async Task<(AirQuality? AirQuality, AirQualityStatus Status)> ResolveAirQualityAsync(
        IWeatherProvider provider,
        WeatherQuery query,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (!provider.Capabilities.HasFlag(WeatherCapabilities.AirQuality))
        {
            return (null, AirQualityStatus.NotSupported);
        }

        var cached = await TryGetCachedAirQualityAsync(
            query.Location, provider.ProviderId, cancellationToken);
        if (!query.ForceRefresh && cached is not null && cached.ExpiresAt > now)
        {
            return (cached.AirQuality, AirQualityStatus.Available);
        }

        try
        {
            var airQuality = await provider.GetAirQualityAsync(query, cancellationToken);
            if (airQuality is null)
            {
                return cached is null
                    ? (null, AirQualityStatus.Unavailable)
                    : (cached.AirQuality, AirQualityStatus.Stale);
            }

            try
            {
                await airQualityStore.SaveAirQualityAsync(
                    query.Location,
                    provider.ProviderId,
                    airQuality,
                    now.Add(AirQualityCacheDuration),
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                // Air quality remains usable even if its local cache cannot be updated.
            }

            return (airQuality, AirQualityStatus.Available);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return cached is null
                ? (null, AirQualityStatus.Unavailable)
                : (cached.AirQuality, AirQualityStatus.Stale);
        }
    }

    private async Task<AirQualityCacheEntry?> TryGetCachedAirQualityAsync(
        WeatherLocation location,
        string providerId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await airQualityStore.GetAirQualityAsync(location, providerId, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<(WeatherAlertSet? WeatherAlerts, WeatherAlertsStatus Status)>
        ResolveWeatherAlertsAsync(
            IWeatherProvider provider,
            WeatherQuery query,
            DateTimeOffset now,
            CancellationToken cancellationToken)
    {
        if (!provider.Capabilities.HasFlag(WeatherCapabilities.Alerts))
        {
            return (null, WeatherAlertsStatus.NotSupported);
        }

        var cached = await TryGetCachedWeatherAlertsAsync(
            query.Location, provider.ProviderId, cancellationToken);
        if (!query.ForceRefresh && cached is not null && cached.ExpiresAt > now)
        {
            return (cached.WeatherAlerts, WeatherAlertsStatus.Available);
        }

        try
        {
            var weatherAlerts = await provider.GetWeatherAlertsAsync(query, cancellationToken);
            if (weatherAlerts is null)
            {
                return cached is null
                    ? (null, WeatherAlertsStatus.Unavailable)
                    : (cached.WeatherAlerts, WeatherAlertsStatus.Stale);
            }

            try
            {
                await weatherAlertsStore.SaveWeatherAlertsAsync(
                    query.Location,
                    provider.ProviderId,
                    weatherAlerts,
                    now.Add(WeatherAlertsCacheDuration),
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                // Weather alerts remain usable even if their local cache cannot be updated.
            }

            return (weatherAlerts, WeatherAlertsStatus.Available);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return cached is null
                ? (null, WeatherAlertsStatus.Unavailable)
                : (cached.WeatherAlerts, WeatherAlertsStatus.Stale);
        }
    }

    private async Task<WeatherAlertsCacheEntry?> TryGetCachedWeatherAlertsAsync(
        WeatherLocation location,
        string providerId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await weatherAlertsStore.GetWeatherAlertsAsync(
                location, providerId, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
