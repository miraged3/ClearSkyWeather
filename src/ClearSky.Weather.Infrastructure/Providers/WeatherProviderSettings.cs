using ClearSky.Weather.Infrastructure.Providers.QWeather;

namespace ClearSky.Weather.Infrastructure.Providers;

public sealed record WeatherProviderSettings(
    string DefaultProviderId,
    QWeatherRuntimeSettings QWeather,
    bool WeatherAlertNotificationsEnabled = false);

public sealed record QWeatherRuntimeSettings(
    bool Enabled,
    string BaseAddress,
    string ApiKey,
    string Language,
    TimeSpan RequestTimeout,
    string HourlyForecastHours,
    string DailyForecastDays);

public interface IWeatherProviderSettingsService
{
    WeatherProviderSettings Load();

    void Save(WeatherProviderSettings settings);
}
