namespace ClearSky.Weather.Infrastructure.Providers.QWeather;

public sealed class QWeatherOptions
{
    public const string SectionName = "WeatherProviders:QWeather";

    public bool Enabled { get; init; }

    public string BaseAddress { get; init; } = string.Empty;

    public string ApiKey { get; init; } = string.Empty;

    public string Language { get; init; } = "zh";

    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(10);

    public string HourlyForecastHours { get; init; } = "24h";

    public string DailyForecastDays { get; init; } = "7d";
}
