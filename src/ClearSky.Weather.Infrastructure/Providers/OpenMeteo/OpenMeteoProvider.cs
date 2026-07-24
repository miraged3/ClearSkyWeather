using System.Globalization;
using System.Text.Json;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Providers.OpenMeteo.Dtos;
using Microsoft.Extensions.Options;

namespace ClearSky.Weather.Infrastructure.Providers.OpenMeteo;

public sealed class OpenMeteoProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<OpenMeteoOptions> options) : IWeatherProvider
{
    public const string HttpClientName = "open-meteo";
    private const string AttributionUrl = "https://open-meteo.com/";
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly OpenMeteoOptions _options = options.Value;

    public string ProviderId => "open-meteo";

    public WeatherCapabilities Capabilities => WeatherCapabilities.Current |
        WeatherCapabilities.HourlyForecast | WeatherCapabilities.DailyForecast |
        WeatherCapabilities.LocationSearch | WeatherCapabilities.AirQuality;

    public async Task<WeatherSnapshot> GetWeatherAsync(
        WeatherQuery query,
        CancellationToken cancellationToken)
    {
        var requestUri = BuildUri(
            _options.ForecastBaseAddress,
            "v1/forecast",
            ("latitude", FormatCoordinate(query.Location.Latitude)),
            ("longitude", FormatCoordinate(query.Location.Longitude)),
            ("current", "temperature_2m,relative_humidity_2m,apparent_temperature," +
                "precipitation,weather_code,cloud_cover,pressure_msl,wind_speed_10m," +
                "wind_direction_10m,visibility,dew_point_2m"),
            ("hourly", "temperature_2m,weather_code"),
            ("daily", "weather_code,temperature_2m_max,temperature_2m_min"),
            ("timezone", "auto"),
            ("timeformat", "unixtime"),
            ("forecast_hours", "24"),
            ("forecast_days", "7"),
            ("temperature_unit", "celsius"),
            ("wind_speed_unit", "kmh"),
            ("precipitation_unit", "mm"));
        var response = await GetAsync<OpenMeteoForecastResponse>(requestUri, cancellationToken);
        var current = response.Current
            ?? throw new OpenMeteoException("Open-Meteo 响应缺少当前天气。");
        var hourly = response.Hourly
            ?? throw new OpenMeteoException("Open-Meteo 响应缺少逐小时预报。");
        var daily = response.Daily
            ?? throw new OpenMeteoException("Open-Meteo 响应缺少每日预报。");
        ValidateParallelArrays(
            "逐小时预报",
            hourly.Times.Count,
            hourly.Temperatures.Count,
            hourly.WeatherCodes.Count);
        ValidateParallelArrays(
            "每日预报",
            daily.Times.Count,
            daily.MinimumTemperatures.Count,
            daily.MaximumTemperatures.Count,
            daily.WeatherCodes.Count);

        var language = NormalizeLanguage(query.Language);
        var currentCondition = OpenMeteoConditionMapper.Map(current.WeatherCode, language);
        var offset = GetUtcOffset(response.UtcOffsetSeconds);
        var fetchedAt = DateTimeOffset.UtcNow;
        return new WeatherSnapshot(
            ProviderId,
            query.Location,
            fetchedAt,
            new CurrentWeather(
                DateTimeOffset.FromUnixTimeSeconds(current.Time).ToOffset(offset),
                current.Temperature,
                current.ApparentTemperature,
                Math.Clamp(current.RelativeHumidity, 0, 100),
                currentCondition.Condition,
                currentCondition.Description,
                new CurrentWeatherDetails(
                    GetWindDirection(current.WindDirection, language),
                    current.WindDirection,
                    GetWindScale(current.WindSpeed),
                    current.WindSpeed,
                    current.Precipitation,
                    current.SeaLevelPressure,
                    current.VisibilityMeters / 1000d,
                    current.CloudCover,
                    current.DewPoint)),
            Enumerable.Range(0, hourly.Times.Count)
                .Select(index =>
                {
                    var condition = OpenMeteoConditionMapper.Map(
                        hourly.WeatherCodes[index], language);
                    return new HourlyForecast(
                        DateTimeOffset.FromUnixTimeSeconds(hourly.Times[index]).ToOffset(offset),
                        hourly.Temperatures[index],
                        condition.Condition,
                        condition.Description);
                })
                .ToArray(),
            Enumerable.Range(0, daily.Times.Count)
                .Select(index =>
                {
                    var condition = OpenMeteoConditionMapper.Map(
                        daily.WeatherCodes[index], language);
                    var date = DateOnly.FromDateTime(
                        DateTimeOffset.FromUnixTimeSeconds(daily.Times[index])
                            .ToOffset(offset)
                            .DateTime);
                    return new DailyForecast(
                        date,
                        daily.MinimumTemperatures[index],
                        daily.MaximumTemperatures[index],
                        condition.Condition,
                        condition.Description);
                })
                .ToArray());
    }

    public async Task<AirQuality?> GetAirQualityAsync(
        WeatherQuery query,
        CancellationToken cancellationToken)
    {
        var requestUri = BuildUri(
            _options.AirQualityBaseAddress,
            "v1/air-quality",
            ("latitude", FormatCoordinate(query.Location.Latitude)),
            ("longitude", FormatCoordinate(query.Location.Longitude)),
            ("current", "us_aqi,us_aqi_pm2_5,us_aqi_pm10,pm2_5,pm10"),
            ("timezone", "auto"),
            ("timeformat", "unixtime"));
        var response = await GetAsync<OpenMeteoAirQualityResponse>(requestUri, cancellationToken);
        var current = response.Current;
        if (current?.UnitedStatesAqi is not double aqi)
        {
            return null;
        }

        var pollutants = new List<AirPollutant>();
        if (current.Pm25 is double pm25)
        {
            pollutants.Add(new AirPollutant("pm2p5", "PM2.5", pm25, response.Units.Pm25));
        }
        if (current.Pm10 is double pm10)
        {
            pollutants.Add(new AirPollutant("pm10", "PM10", pm10, response.Units.Pm10));
        }

        var roundedAqi = Math.Max(0, (int)Math.Round(aqi, MidpointRounding.AwayFromZero));
        var language = NormalizeLanguage(query.Language);
        var (category, advice) = GetAirQualityGuidance(roundedAqi, language);
        var primaryPollutant = GetPrimaryPollutant(current);
        return new AirQuality(
            DateTimeOffset.FromUnixTimeSeconds(current.Time)
                .ToOffset(GetUtcOffset(response.UtcOffsetSeconds)),
            roundedAqi.ToString(CultureInfo.InvariantCulture),
            category,
            primaryPollutant,
            advice,
            pollutants,
            "Open-Meteo / CAMS",
            [AttributionUrl]);
    }

    public Task<WeatherAlertSet?> GetWeatherAlertsAsync(
        WeatherQuery query,
        CancellationToken cancellationToken) => Task.FromResult<WeatherAlertSet?>(null);

    public async Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
        string keyword,
        string language,
        CancellationToken cancellationToken)
    {
        var searchTerm = keyword.Trim();
        if (searchTerm.Length < 2)
        {
            return [];
        }

        var requestUri = BuildUri(
            _options.GeocodingBaseAddress,
            "v1/search",
            ("name", searchTerm),
            ("count", "10"),
            ("language", NormalizeLanguage(language)),
            ("format", "json"));
        var response = await GetAsync<OpenMeteoGeocodingResponse>(requestUri, cancellationToken);
        return response.Results
            .Where(item => !string.IsNullOrWhiteSpace(item.Name))
            .Select(item => new LocationSearchResult(
                new WeatherLocation(
                    item.Name,
                    item.Latitude,
                    item.Longitude,
                    string.IsNullOrWhiteSpace(item.TimeZone) ? "UTC" : item.TimeZone,
                    item.Id.ToString(CultureInfo.InvariantCulture)),
                GetAdministrativeArea(item),
                item.Country,
                ProviderId))
            .ToArray();
    }

    private async Task<T> GetAsync<T>(Uri requestUri, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = _options.RequestTimeout;
        using var response = await client.GetAsync(
            requestUri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new OpenMeteoException(
                $"Open-Meteo 请求失败，HTTP 状态码为 {(int)response.StatusCode}。",
                response.StatusCode);
        }

        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<T>(
                stream,
                SerializerOptions,
                cancellationToken)
                ?? throw new OpenMeteoException("Open-Meteo 返回了空响应。");
        }
        catch (JsonException exception)
        {
            throw new OpenMeteoException("Open-Meteo 返回的数据格式无效。", innerException: exception);
        }
    }

    private static Uri BuildUri(
        string baseAddress,
        string relativePath,
        params (string Name, string Value)[] parameters)
    {
        if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new OpenMeteoException("Open-Meteo 服务地址必须是有效的 HTTPS 地址。");
        }

        var root = baseUri.AbsoluteUri.EndsWith('/') ? baseUri : new Uri(baseUri.AbsoluteUri + '/');
        var endpoint = new Uri(root, relativePath);
        var query = string.Join('&', parameters.Select(parameter =>
            $"{Uri.EscapeDataString(parameter.Name)}={Uri.EscapeDataString(parameter.Value)}"));
        return new UriBuilder(endpoint) { Query = query }.Uri;
    }

    private static string FormatCoordinate(double coordinate) =>
        coordinate.ToString("0.######", CultureInfo.InvariantCulture);

    private static string NormalizeLanguage(string language)
    {
        var normalized = language.Trim().ToLowerInvariant();
        var separator = normalized.IndexOfAny(['-', '_']);
        return separator > 0 ? normalized[..separator] : normalized.Length > 0 ? normalized : "zh";
    }

    private static TimeSpan GetUtcOffset(int seconds)
    {
        if (seconds is < -50400 or > 50400)
        {
            throw new OpenMeteoException("Open-Meteo 返回了无效的时区偏移量。");
        }

        return TimeSpan.FromSeconds(seconds);
    }

    private static void ValidateParallelArrays(
        string name,
        int expectedCount,
        params int[] actualCounts)
    {
        if (expectedCount == 0 || actualCounts.Any(count => count != expectedCount))
        {
            throw new OpenMeteoException($"Open-Meteo {name}字段数量不一致。");
        }
    }

    private static string GetAdministrativeArea(OpenMeteoLocation location) =>
        !string.IsNullOrWhiteSpace(location.AdministrativeArea2)
            ? location.AdministrativeArea2
            : location.AdministrativeArea1;

    private static string? GetWindDirection(double? degrees, string language)
    {
        if (degrees is not double value)
        {
            return null;
        }

        var normalized = ((value % 360) + 360) % 360;
        string[] directions = string.Equals(language, "zh", StringComparison.OrdinalIgnoreCase)
            ? ["北风", "东北风", "东风", "东南风", "南风", "西南风", "西风", "西北风"]
            : ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
        return directions[(int)Math.Round(normalized / 45d, MidpointRounding.AwayFromZero) % 8];
    }

    private static string? GetWindScale(double? kilometersPerHour)
    {
        if (kilometersPerHour is not double speed)
        {
            return null;
        }

        double[] upperBounds = [1, 6, 12, 20, 29, 39, 50, 62, 75, 89, 103, 118];
        var scale = Array.FindIndex(upperBounds, upperBound => speed < upperBound);
        return (scale < 0 ? 12 : scale).ToString(CultureInfo.InvariantCulture);
    }

    private static string? GetPrimaryPollutant(OpenMeteoCurrentAirQuality current)
    {
        if (current.Pm25Aqi is not double pm25Aqi)
        {
            return current.Pm10Aqi is double ? "PM10" : null;
        }

        return pm25Aqi >= (current.Pm10Aqi ?? double.MinValue) ? "PM2.5" : "PM10";
    }

    private static (string Category, string Advice) GetAirQualityGuidance(
        int aqi,
        string language) => string.Equals(language, "zh", StringComparison.OrdinalIgnoreCase)
        ? GetChineseAirQualityGuidance(aqi)
        : GetEnglishAirQualityGuidance(aqi);

    private static (string Category, string Advice) GetChineseAirQualityGuidance(int aqi) => aqi switch
    {
        <= 50 => ("优", "空气质量很好，适合户外活动。"),
        <= 100 => ("良", "空气质量尚可，敏感人群可酌情减少长时间户外活动。"),
        <= 150 => ("对敏感人群不健康", "敏感人群应减少长时间或高强度户外活动。"),
        <= 200 => ("不健康", "建议减少长时间或高强度户外活动。"),
        <= 300 => ("非常不健康", "建议避免户外活动，并注意健康防护。"),
        _ => ("危险", "建议留在室内并关闭门窗，必要时遵循当地健康部门指引。"),
    };

    private static (string Category, string Advice) GetEnglishAirQualityGuidance(int aqi) => aqi switch
    {
        <= 50 => ("Good", "Air quality is good and suitable for outdoor activities."),
        <= 100 => ("Moderate", "Sensitive people may reduce prolonged outdoor activity."),
        <= 150 => ("Unhealthy for sensitive groups", "Sensitive people should reduce prolonged or strenuous outdoor activity."),
        <= 200 => ("Unhealthy", "Reduce prolonged or strenuous outdoor activity."),
        <= 300 => ("Very unhealthy", "Avoid outdoor activity and take health precautions."),
        _ => ("Hazardous", "Stay indoors, close windows, and follow local health guidance."),
    };
}
