using System.Globalization;
using System.Text.Json;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Geocoding.Dtos;
using Microsoft.Extensions.Options;

namespace ClearSky.Weather.Infrastructure.Geocoding;

public sealed class BigDataCloudReverseGeocodingService(
    IHttpClientFactory httpClientFactory,
    IOptions<BigDataCloudOptions> options) : IReverseGeocodingService
{
    public const string HttpClientName = "big-data-cloud-reverse-geocoding";
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly BigDataCloudOptions _options = options.Value;

    public async Task<ReverseGeocodingResult?> ReverseGeocodeAsync(
        double latitude,
        double longitude,
        string language,
        CancellationToken cancellationToken = default)
    {
        ValidateCoordinates(latitude, longitude);
        var requestUri = BuildRequestUri(latitude, longitude, language);
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = _options.RequestTimeout;
        using var response = await client.GetAsync(
            requestUri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<BigDataCloudReverseGeocodingResponse>(
            stream,
            SerializerOptions,
            cancellationToken);
        if (payload is null)
        {
            return null;
        }

        var result = new ReverseGeocodingResult(payload.City, payload.Locality);
        return string.IsNullOrWhiteSpace(result.DisplayName) ? null : result;
    }

    private Uri BuildRequestUri(double latitude, double longitude, string language)
    {
        if (!Uri.TryCreate(_options.BaseAddress, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "BigDataCloud reverse-geocoding address must be a valid HTTPS URL.");
        }

        var root = baseUri.AbsoluteUri.EndsWith('/')
            ? baseUri
            : new Uri(baseUri.AbsoluteUri + '/');
        var endpoint = new Uri(root, "data/reverse-geocode-client");
        var query = string.Join(
            '&',
            $"latitude={Uri.EscapeDataString(FormatCoordinate(latitude))}",
            $"longitude={Uri.EscapeDataString(FormatCoordinate(longitude))}",
            $"localityLanguage={Uri.EscapeDataString(NormalizeLanguage(language))}");
        return new UriBuilder(endpoint) { Query = query }.Uri;
    }

    private static string FormatCoordinate(double coordinate) =>
        coordinate.ToString("0.######", CultureInfo.InvariantCulture);

    private static string NormalizeLanguage(string language)
    {
        var normalized = language.Trim().Replace('_', '-').ToLowerInvariant();
        if (normalized.StartsWith("zh", StringComparison.Ordinal))
        {
            return "zh-Hans";
        }

        return "en";
    }

    private static void ValidateCoordinates(double latitude, double longitude)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude));
        }

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(longitude));
        }
    }
}
