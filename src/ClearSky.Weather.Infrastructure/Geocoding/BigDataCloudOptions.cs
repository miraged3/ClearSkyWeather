namespace ClearSky.Weather.Infrastructure.Geocoding;

public sealed class BigDataCloudOptions
{
    public const string SectionName = "ReverseGeocoding:BigDataCloud";

    public string BaseAddress { get; set; } = "https://api.bigdatacloud.net/";

    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(10);
}
