namespace ClearSky.Weather.Infrastructure.Providers.OpenMeteo;

public sealed class OpenMeteoOptions
{
    public const string SectionName = "WeatherProviders:OpenMeteo";

    public string ForecastBaseAddress { get; set; } = "https://api.open-meteo.com/";

    public string GeocodingBaseAddress { get; set; } = "https://geocoding-api.open-meteo.com/";

    public string AirQualityBaseAddress { get; set; } = "https://air-quality-api.open-meteo.com/";

    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(10);
}
