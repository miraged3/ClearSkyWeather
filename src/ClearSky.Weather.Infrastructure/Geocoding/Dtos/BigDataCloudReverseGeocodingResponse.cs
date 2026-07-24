using System.Text.Json.Serialization;

namespace ClearSky.Weather.Infrastructure.Geocoding.Dtos;

internal sealed class BigDataCloudReverseGeocodingResponse
{
    [JsonPropertyName("city")]
    public string City { get; init; } = string.Empty;

    [JsonPropertyName("locality")]
    public string Locality { get; init; } = string.Empty;
}
