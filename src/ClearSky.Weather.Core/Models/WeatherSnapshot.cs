namespace ClearSky.Weather.Core.Models;

public sealed record CurrentWeather(DateTimeOffset ObservedAt, double TemperatureCelsius,
    double FeelsLikeCelsius, int HumidityPercent, WeatherCondition Condition, string Description);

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

public sealed record WeatherSnapshot(string ProviderId, WeatherLocation Location, DateTimeOffset FetchedAt,
    CurrentWeather Current, IReadOnlyList<HourlyForecast> Hourly, IReadOnlyList<DailyForecast> Daily,
    AirQuality? AirQuality = null);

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
    AirQualityStatus AirQualityStatus = AirQualityStatus.NotSupported);

public sealed record AirQualityCacheEntry(AirQuality AirQuality, DateTimeOffset ExpiresAt);
