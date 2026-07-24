namespace ClearSky.Weather.Core.Providers;

public sealed record WeatherProviderAttribution(
    string ChineseName,
    string EnglishName,
    Uri WebsiteUri);

public static class WeatherProviderAttributionCatalog
{
    private static readonly Dictionary<string, WeatherProviderAttribution> Attributions =
        new Dictionary<string, WeatherProviderAttribution>(StringComparer.OrdinalIgnoreCase)
        {
            ["open-meteo"] = new(
                "Open-Meteo",
                "Open-Meteo",
                new Uri("https://open-meteo.com/")),
            ["qweather"] = new(
                "和风天气",
                "QWeather",
                new Uri("https://www.qweather.com/")),
        };

    public static WeatherProviderAttribution GetRequired(string providerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        return Attributions.TryGetValue(providerId, out var attribution)
            ? attribution
            : throw new InvalidOperationException(
                $"Weather provider '{providerId}' does not declare an attribution.");
    }
}
