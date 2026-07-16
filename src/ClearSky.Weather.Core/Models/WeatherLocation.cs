namespace ClearSky.Weather.Core.Models;

public sealed record WeatherLocation(
    string DisplayName,
    double Latitude,
    double Longitude,
    string TimeZoneId,
    string? ProviderLocationId = null,
    bool IsDeviceLocation = false);

public sealed record LocationSearchResult(
    WeatherLocation Location,
    string AdministrativeArea,
    string Country,
    string ProviderId);
