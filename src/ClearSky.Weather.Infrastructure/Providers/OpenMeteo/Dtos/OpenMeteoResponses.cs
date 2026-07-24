using System.Text.Json.Serialization;

namespace ClearSky.Weather.Infrastructure.Providers.OpenMeteo.Dtos;

internal sealed class OpenMeteoForecastResponse
{
    [JsonPropertyName("utc_offset_seconds")]
    public int UtcOffsetSeconds { get; init; }

    [JsonPropertyName("timezone")]
    public string TimeZone { get; init; } = "UTC";

    [JsonPropertyName("current")]
    public OpenMeteoCurrentWeather? Current { get; init; }

    [JsonPropertyName("hourly")]
    public OpenMeteoHourlyWeather? Hourly { get; init; }

    [JsonPropertyName("daily")]
    public OpenMeteoDailyWeather? Daily { get; init; }
}

internal sealed class OpenMeteoCurrentWeather
{
    [JsonPropertyName("time")]
    public long Time { get; init; }

    [JsonPropertyName("temperature_2m")]
    public double Temperature { get; init; }

    [JsonPropertyName("relative_humidity_2m")]
    public int RelativeHumidity { get; init; }

    [JsonPropertyName("apparent_temperature")]
    public double ApparentTemperature { get; init; }

    [JsonPropertyName("precipitation")]
    public double? Precipitation { get; init; }

    [JsonPropertyName("weather_code")]
    public int WeatherCode { get; init; }

    [JsonPropertyName("cloud_cover")]
    public int? CloudCover { get; init; }

    [JsonPropertyName("pressure_msl")]
    public double? SeaLevelPressure { get; init; }

    [JsonPropertyName("wind_speed_10m")]
    public double? WindSpeed { get; init; }

    [JsonPropertyName("wind_direction_10m")]
    public double? WindDirection { get; init; }

    [JsonPropertyName("visibility")]
    public double? VisibilityMeters { get; init; }

    [JsonPropertyName("dew_point_2m")]
    public double? DewPoint { get; init; }
}

internal sealed class OpenMeteoHourlyWeather
{
    [JsonPropertyName("time")]
    public IReadOnlyList<long> Times { get; init; } = [];

    [JsonPropertyName("temperature_2m")]
    public IReadOnlyList<double> Temperatures { get; init; } = [];

    [JsonPropertyName("weather_code")]
    public IReadOnlyList<int> WeatherCodes { get; init; } = [];
}

internal sealed class OpenMeteoDailyWeather
{
    [JsonPropertyName("time")]
    public IReadOnlyList<long> Times { get; init; } = [];

    [JsonPropertyName("temperature_2m_min")]
    public IReadOnlyList<double> MinimumTemperatures { get; init; } = [];

    [JsonPropertyName("temperature_2m_max")]
    public IReadOnlyList<double> MaximumTemperatures { get; init; } = [];

    [JsonPropertyName("weather_code")]
    public IReadOnlyList<int> WeatherCodes { get; init; } = [];
}

internal sealed class OpenMeteoGeocodingResponse
{
    [JsonPropertyName("results")]
    public IReadOnlyList<OpenMeteoLocation> Results { get; init; } = [];
}

internal sealed class OpenMeteoLocation
{
    [JsonPropertyName("id")]
    public long Id { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("latitude")]
    public double Latitude { get; init; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; init; }

    [JsonPropertyName("timezone")]
    public string TimeZone { get; init; } = "UTC";

    [JsonPropertyName("country")]
    public string Country { get; init; } = string.Empty;

    [JsonPropertyName("admin1")]
    public string AdministrativeArea1 { get; init; } = string.Empty;

    [JsonPropertyName("admin2")]
    public string AdministrativeArea2 { get; init; } = string.Empty;
}

internal sealed class OpenMeteoAirQualityResponse
{
    [JsonPropertyName("utc_offset_seconds")]
    public int UtcOffsetSeconds { get; init; }

    [JsonPropertyName("current_units")]
    public OpenMeteoAirQualityUnits Units { get; init; } = new();

    [JsonPropertyName("current")]
    public OpenMeteoCurrentAirQuality? Current { get; init; }
}

internal sealed class OpenMeteoAirQualityUnits
{
    [JsonPropertyName("pm2_5")]
    public string Pm25 { get; init; } = "μg/m³";

    [JsonPropertyName("pm10")]
    public string Pm10 { get; init; } = "μg/m³";
}

internal sealed class OpenMeteoCurrentAirQuality
{
    [JsonPropertyName("time")]
    public long Time { get; init; }

    [JsonPropertyName("us_aqi")]
    public double? UnitedStatesAqi { get; init; }

    [JsonPropertyName("us_aqi_pm2_5")]
    public double? Pm25Aqi { get; init; }

    [JsonPropertyName("us_aqi_pm10")]
    public double? Pm10Aqi { get; init; }

    [JsonPropertyName("pm2_5")]
    public double? Pm25 { get; init; }

    [JsonPropertyName("pm10")]
    public double? Pm10 { get; init; }
}
