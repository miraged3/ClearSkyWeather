using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Core.Providers;

[Flags]
public enum WeatherCapabilities
{
    None = 0,
    Current = 1,
    HourlyForecast = 2,
    DailyForecast = 4,
    Alerts = 8,
    AirQuality = 16,
    LocationSearch = 32,
}

public sealed record WeatherQuery(
    WeatherLocation Location,
    string Language = "zh",
    string? ProviderId = null,
    bool ForceRefresh = false);

public interface IWeatherProvider
{
    string ProviderId { get; }
    WeatherCapabilities Capabilities { get; }
    Task<WeatherSnapshot> GetWeatherAsync(WeatherQuery query, CancellationToken cancellationToken);
    Task<AirQuality?> GetAirQualityAsync(WeatherQuery query, CancellationToken cancellationToken);
    Task<WeatherAlertSet?> GetWeatherAlertsAsync(
        WeatherQuery query,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
        string keyword,
        string language,
        CancellationToken cancellationToken);
}

public interface IWeatherProviderRegistry
{
    IWeatherProvider GetRequired(string providerId);
}

public interface IWeatherFacade
{
    Task<WeatherCacheEntry?> GetCachedWeatherAsync(
        WeatherQuery query,
        CancellationToken cancellationToken);
    Task<WeatherResult> GetWeatherAsync(WeatherQuery query, CancellationToken cancellationToken);
    Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
        string keyword,
        string language,
        CancellationToken cancellationToken);
}

public interface IWeatherSnapshotStore
{
    Task<WeatherCacheEntry?> GetAsync(
        WeatherLocation location,
        string providerId,
        CancellationToken cancellationToken = default);
    Task SaveAsync(
        WeatherSnapshot snapshot,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}

public interface IAirQualityStore
{
    Task<AirQualityCacheEntry?> GetAirQualityAsync(
        WeatherLocation location,
        string providerId,
        CancellationToken cancellationToken = default);
    Task SaveAirQualityAsync(
        WeatherLocation location,
        string providerId,
        AirQuality airQuality,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}

public interface IWeatherAlertsStore
{
    Task<WeatherAlertsCacheEntry?> GetWeatherAlertsAsync(
        WeatherLocation location,
        string providerId,
        CancellationToken cancellationToken = default);
    Task SaveWeatherAlertsAsync(
        WeatherLocation location,
        string providerId,
        WeatherAlertSet weatherAlerts,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
    Task<WeatherAlertDetails?> FindWeatherAlertAsync(
        string providerId,
        string alertId,
        CancellationToken cancellationToken = default);
}

public interface IWeatherAlertNotificationStore
{
    Task<bool> TryMarkNotifiedAsync(
        string providerId,
        string alertId,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken = default);
}

public sealed record WeatherAlertCheckResult(
    string ProviderId,
    WeatherAlertSet WeatherAlerts);

public interface IWeatherAlertMonitor
{
    Task<WeatherAlertCheckResult?> CheckDefaultLocationAsync(
        CancellationToken cancellationToken = default);
}

public enum DeviceLocationStatus
{
    Success,
    AccessDenied,
    Unavailable,
}

public sealed record DeviceLocationResult(
    DeviceLocationStatus Status,
    WeatherLocation? Location = null);

public interface IDeviceLocationService
{
    Task<DeviceLocationResult> GetCurrentLocationAsync(
        CancellationToken cancellationToken = default);
}

public interface IWeatherLocationStore
{
    Task<WeatherLocation?> GetDefaultAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WeatherLocation>> GetSavedAsync(CancellationToken cancellationToken = default);
    Task SaveAndSetDefaultAsync(WeatherLocation location, CancellationToken cancellationToken = default);
    Task SetDefaultAsync(WeatherLocation location, CancellationToken cancellationToken = default);
    Task RemoveAsync(WeatherLocation location, CancellationToken cancellationToken = default);
}
