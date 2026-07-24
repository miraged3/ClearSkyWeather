using ClearSky.Weather.Infrastructure.Providers.QWeather;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace ClearSky.Weather.Infrastructure.Providers;

public sealed class ConfigurationWeatherProviderSettingsService(
    IConfiguration configuration,
    IOptions<QWeatherOptions> qWeatherOptions) : IWeatherProviderSettingsService
{
    public WeatherProviderSettings Load()
    {
        var options = qWeatherOptions.Value;
        return new WeatherProviderSettings(
            NormalizeProviderId(configuration["WeatherProviders:DefaultProvider"]),
            new QWeatherRuntimeSettings(
                options.Enabled,
                options.BaseAddress,
                options.ApiKey,
                options.Language,
                options.RequestTimeout,
                options.HourlyForecastHours,
                options.DailyForecastDays),
            false);
    }

    public void Save(WeatherProviderSettings settings) =>
        throw new NotSupportedException("The configuration-backed weather settings are read-only.");

    private static string NormalizeProviderId(string? providerId) =>
        string.IsNullOrWhiteSpace(providerId) ||
        string.Equals(providerId, "mock", StringComparison.OrdinalIgnoreCase)
            ? "open-meteo"
            : providerId;
}
