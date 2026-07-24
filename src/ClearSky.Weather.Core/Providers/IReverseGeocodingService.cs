namespace ClearSky.Weather.Core.Providers;

public sealed record ReverseGeocodingResult(string City, string Locality)
{
    public string DisplayName => string.Join(
        ", ",
        new[] { City, Locality }
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase));
}

public interface IReverseGeocodingService
{
    Task<ReverseGeocodingResult?> ReverseGeocodeAsync(
        double latitude,
        double longitude,
        string language,
        CancellationToken cancellationToken = default);
}
