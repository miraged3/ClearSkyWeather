using System.Text.Json.Serialization;

namespace ClearSky.Weather.Infrastructure.Providers.QWeather.Dtos;

internal sealed class QWeatherAlertsResponse
{
    [JsonPropertyName("metadata")]
    public QWeatherAlertsMetadata Metadata { get; init; } = new();

    [JsonPropertyName("alerts")]
    public IReadOnlyList<QWeatherAlert> Alerts { get; init; } = [];
}

internal sealed class QWeatherAlertsMetadata
{
    [JsonPropertyName("zeroResult")]
    public bool ZeroResult { get; init; }

    [JsonPropertyName("attributions")]
    public IReadOnlyList<string> Attributions { get; init; } = [];
}

internal sealed class QWeatherAlert
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("senderName")]
    public string? SenderName { get; init; }

    [JsonPropertyName("issuedTime")]
    public string IssuedTime { get; init; } = string.Empty;

    [JsonPropertyName("messageType")]
    public QWeatherAlertMessageType MessageType { get; init; } = new();

    [JsonPropertyName("eventType")]
    public QWeatherAlertEventType EventType { get; init; } = new();

    [JsonPropertyName("severity")]
    public string Severity { get; init; } = string.Empty;

    [JsonPropertyName("color")]
    public QWeatherAlertColor? Color { get; init; }

    [JsonPropertyName("effectiveTime")]
    public string? EffectiveTime { get; init; }

    [JsonPropertyName("onsetTime")]
    public string? OnsetTime { get; init; }

    [JsonPropertyName("expireTime")]
    public string? ExpireTime { get; init; }

    [JsonPropertyName("headline")]
    public string Headline { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    [JsonPropertyName("criteria")]
    public string? Criteria { get; init; }

    [JsonPropertyName("instruction")]
    public string? Instruction { get; init; }
}

internal sealed class QWeatherAlertMessageType
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("supersedes")]
    public IReadOnlyList<string> Supersedes { get; init; } = [];
}

internal sealed class QWeatherAlertEventType
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
}

internal sealed class QWeatherAlertColor
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;
}

internal sealed class QWeatherAirQualityResponse
{
    [JsonPropertyName("metadata")]
    public QWeatherAirQualityMetadata Metadata { get; init; } = new();

    [JsonPropertyName("indexes")]
    public IReadOnlyList<QWeatherAirQualityIndex> Indexes { get; init; } = [];

    [JsonPropertyName("pollutants")]
    public IReadOnlyList<QWeatherAirPollutant> Pollutants { get; init; } = [];
}

internal sealed class QWeatherAirQualityMetadata
{
    [JsonPropertyName("attributions")]
    public IReadOnlyList<string> Attributions { get; init; } = [];
}

internal sealed class QWeatherAirQualityIndex
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("aqiDisplay")]
    public string AqiDisplay { get; init; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; init; } = string.Empty;

    [JsonPropertyName("primaryPollutant")]
    public QWeatherPrimaryPollutant? PrimaryPollutant { get; init; }

    [JsonPropertyName("health")]
    public QWeatherAirQualityHealth? Health { get; init; }
}

internal sealed class QWeatherPrimaryPollutant
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
}

internal sealed class QWeatherAirQualityHealth
{
    [JsonPropertyName("advice")]
    public QWeatherAirQualityAdvice? Advice { get; init; }
}

internal sealed class QWeatherAirQualityAdvice
{
    [JsonPropertyName("generalPopulation")]
    public string GeneralPopulation { get; init; } = string.Empty;
}

internal sealed class QWeatherAirPollutant
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("concentration")]
    public QWeatherPollutantConcentration? Concentration { get; init; }
}

internal sealed class QWeatherPollutantConcentration
{
    [JsonPropertyName("value")]
    public double Value { get; init; }

    [JsonPropertyName("unit")]
    public string Unit { get; init; } = string.Empty;
}

internal sealed class QWeatherLocationResponse
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("location")]
    public IReadOnlyList<QWeatherLocation> Locations { get; init; } = [];
}

internal sealed class QWeatherLocation
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("lat")]
    public string Latitude { get; init; } = string.Empty;

    [JsonPropertyName("lon")]
    public string Longitude { get; init; } = string.Empty;

    [JsonPropertyName("adm1")]
    public string AdministrativeArea1 { get; init; } = string.Empty;

    [JsonPropertyName("adm2")]
    public string AdministrativeArea2 { get; init; } = string.Empty;

    [JsonPropertyName("country")]
    public string Country { get; init; } = string.Empty;

    [JsonPropertyName("tz")]
    public string TimeZoneId { get; init; } = string.Empty;
}

internal sealed class QWeatherNowResponse
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("updateTime")]
    public string UpdateTime { get; init; } = string.Empty;

    [JsonPropertyName("now")]
    public QWeatherNow? Now { get; init; }
}

internal sealed class QWeatherNow
{
    [JsonPropertyName("obsTime")]
    public string ObservationTime { get; init; } = string.Empty;

    [JsonPropertyName("temp")]
    public string Temperature { get; init; } = string.Empty;

    [JsonPropertyName("feelsLike")]
    public string FeelsLike { get; init; } = string.Empty;

    [JsonPropertyName("icon")]
    public string Icon { get; init; } = string.Empty;

    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    [JsonPropertyName("humidity")]
    public string Humidity { get; init; } = string.Empty;

    [JsonPropertyName("wind360")]
    public string WindDirectionDegrees { get; init; } = string.Empty;

    [JsonPropertyName("windDir")]
    public string WindDirection { get; init; } = string.Empty;

    [JsonPropertyName("windScale")]
    public string WindScale { get; init; } = string.Empty;

    [JsonPropertyName("windSpeed")]
    public string WindSpeed { get; init; } = string.Empty;

    [JsonPropertyName("precip")]
    public string Precipitation { get; init; } = string.Empty;

    [JsonPropertyName("pressure")]
    public string Pressure { get; init; } = string.Empty;

    [JsonPropertyName("vis")]
    public string Visibility { get; init; } = string.Empty;

    [JsonPropertyName("cloud")]
    public string CloudCover { get; init; } = string.Empty;

    [JsonPropertyName("dew")]
    public string DewPoint { get; init; } = string.Empty;
}

internal sealed class QWeatherHourlyResponse
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("hourly")]
    public IReadOnlyList<QWeatherHourly> Hourly { get; init; } = [];
}

internal sealed class QWeatherHourly
{
    [JsonPropertyName("fxTime")]
    public string ForecastTime { get; init; } = string.Empty;

    [JsonPropertyName("temp")]
    public string Temperature { get; init; } = string.Empty;

    [JsonPropertyName("icon")]
    public string Icon { get; init; } = string.Empty;

    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;
}

internal sealed class QWeatherDailyResponse
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("daily")]
    public IReadOnlyList<QWeatherDaily> Daily { get; init; } = [];
}

internal sealed class QWeatherDaily
{
    [JsonPropertyName("fxDate")]
    public string ForecastDate { get; init; } = string.Empty;

    [JsonPropertyName("tempMax")]
    public string MaximumTemperature { get; init; } = string.Empty;

    [JsonPropertyName("tempMin")]
    public string MinimumTemperature { get; init; } = string.Empty;

    [JsonPropertyName("iconDay")]
    public string DayIcon { get; init; } = string.Empty;

    [JsonPropertyName("textDay")]
    public string DayText { get; init; } = string.Empty;
}
