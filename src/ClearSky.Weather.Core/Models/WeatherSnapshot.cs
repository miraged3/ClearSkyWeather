namespace ClearSky.Weather.Core.Models;

public sealed record CurrentWeather(DateTimeOffset ObservedAt, double TemperatureCelsius,
    double FeelsLikeCelsius, int HumidityPercent, WeatherCondition Condition, string Description,
    CurrentWeatherDetails? Details = null);

public sealed record CurrentWeatherDetails(
    string? WindDirection,
    double? WindDirectionDegrees,
    string? WindScale,
    double? WindSpeedKilometersPerHour,
    double? PrecipitationMillimeters,
    double? PressureHectopascals,
    double? VisibilityKilometers,
    int? CloudCoverPercent,
    double? DewPointCelsius);

public sealed record HourlyForecast(DateTimeOffset ForecastTime, double TemperatureCelsius,
    WeatherCondition Condition, string Description);

public sealed record DailyForecast(DateOnly Date, double MinimumTemperatureCelsius,
    double MaximumTemperatureCelsius, WeatherCondition Condition, string Description);

public sealed record AirPollutant(
    string Code,
    string Name,
    double Concentration,
    string Unit);

public sealed record AirQuality(
    DateTimeOffset FetchedAt,
    string Aqi,
    string Category,
    string? PrimaryPollutant,
    string? HealthAdvice,
    IReadOnlyList<AirPollutant> Pollutants,
    string AttributionName,
    IReadOnlyList<string> AttributionUrls);

public enum WeatherAlertSeverity
{
    Unknown,
    Minor,
    Moderate,
    Severe,
    Extreme,
}

public enum WeatherAlertKind
{
    Unknown,
    Heat,
    HeavyRain,
    Hail,
    Thunderstorm,
    Wind,
    TropicalCyclone,
    ColdWave,
    Snow,
    Fog,
    Haze,
    Flood,
    Fire,
}

public sealed record WeatherAlert(
    string Id,
    string Headline,
    string EventName,
    string? SenderName,
    DateTimeOffset IssuedAt,
    DateTimeOffset? EffectiveAt,
    DateTimeOffset? OnsetAt,
    DateTimeOffset? ExpiresAt,
    WeatherAlertSeverity Severity,
    string? ColorCode,
    string Description,
    string? Criteria,
    string? Instruction,
    string MessageType,
    IReadOnlyList<string> Supersedes,
    WeatherAlertKind Kind = WeatherAlertKind.Unknown);

public sealed record WeatherAlertSet(
    DateTimeOffset FetchedAt,
    IReadOnlyList<WeatherAlert> Alerts,
    IReadOnlyList<string> Attributions);

public sealed record WeatherAlertDetails(
    WeatherAlert Alert,
    IReadOnlyList<string> Attributions);

public sealed record WeatherSnapshot(string ProviderId, WeatherLocation Location, DateTimeOffset FetchedAt,
    CurrentWeather Current, IReadOnlyList<HourlyForecast> Hourly, IReadOnlyList<DailyForecast> Daily,
    AirQuality? AirQuality = null,
    WeatherAlertSet? WeatherAlerts = null);

public sealed record WeatherCacheEntry(WeatherSnapshot Snapshot, DateTimeOffset ExpiresAt);

public enum AirQualityStatus
{
    NotSupported,
    Available,
    Stale,
    Unavailable,
}

public sealed record WeatherResult(
    WeatherSnapshot Snapshot,
    bool IsFromCache,
    bool IsStale,
    AirQualityStatus AirQualityStatus = AirQualityStatus.NotSupported,
    WeatherAlertsStatus WeatherAlertsStatus = WeatherAlertsStatus.NotSupported);

public sealed record AirQualityCacheEntry(AirQuality AirQuality, DateTimeOffset ExpiresAt);

public enum WeatherAlertsStatus
{
    NotSupported,
    Available,
    Stale,
    Unavailable,
}

public sealed record WeatherAlertsCacheEntry(
    WeatherAlertSet WeatherAlerts,
    DateTimeOffset ExpiresAt);
