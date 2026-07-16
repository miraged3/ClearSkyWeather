using System.Globalization;
using System.Text.Json;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Providers.QWeather.Dtos;

namespace ClearSky.Weather.Infrastructure.Providers.QWeather;

public sealed class QWeatherProvider(
    IHttpClientFactory httpClientFactory,
    IWeatherProviderSettingsService settingsService)
    : IWeatherProvider
{
    public const string HttpClientName = "qweather";
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public string ProviderId => "qweather";

    public WeatherCapabilities Capabilities => WeatherCapabilities.Current |
        WeatherCapabilities.HourlyForecast | WeatherCapabilities.DailyForecast |
        WeatherCapabilities.LocationSearch | WeatherCapabilities.AirQuality |
        WeatherCapabilities.Alerts;

    public async Task<WeatherAlertSet?> GetWeatherAlertsAsync(
        WeatherQuery query,
        CancellationToken cancellationToken)
    {
        var settings = settingsService.Load().QWeather;
        ValidateConfiguration(settings);
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = settings.RequestTimeout;

        var baseAddress = NormalizeBaseAddress(settings.BaseAddress);
        var latitude = query.Location.Latitude.ToString("0.##", CultureInfo.InvariantCulture);
        var longitude = query.Location.Longitude.ToString("0.##", CultureInfo.InvariantCulture);
        var language = string.IsNullOrWhiteSpace(query.Language) ? settings.Language : query.Language;
        var response = await GetAsync<QWeatherAlertsResponse>(client,
            new Uri(baseAddress,
                $"weatheralert/v1/current/{latitude}/{longitude}?localTime=true&lang={Uri.EscapeDataString(language)}"),
            settings,
            cancellationToken);

        var mappedAlerts = response.Alerts
            .Where(item => !string.IsNullOrWhiteSpace(item.Id))
            .Select(MapAlert)
            .ToArray();
        var supersededIds = mappedAlerts
            .SelectMany(item => item.Supersedes)
            .ToHashSet(StringComparer.Ordinal);
        var activeAlerts = mappedAlerts
            .Where(item => !supersededIds.Contains(item.Id))
            .GroupBy(item => item.Id, StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(item => item.IssuedAt).First())
            .OrderByDescending(item => item.Severity)
            .ThenByDescending(item => item.IssuedAt)
            .ToArray();
        return new WeatherAlertSet(
            DateTimeOffset.UtcNow,
            activeAlerts,
            response.Metadata.Attributions);
    }

    public async Task<AirQuality?> GetAirQualityAsync(
        WeatherQuery query,
        CancellationToken cancellationToken)
    {
        var settings = settingsService.Load().QWeather;
        ValidateConfiguration(settings);
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = settings.RequestTimeout;

        var baseAddress = NormalizeBaseAddress(settings.BaseAddress);
        var latitude = query.Location.Latitude.ToString("0.##", CultureInfo.InvariantCulture);
        var longitude = query.Location.Longitude.ToString("0.##", CultureInfo.InvariantCulture);
        var language = string.IsNullOrWhiteSpace(query.Language) ? settings.Language : query.Language;
        var response = await GetAsync<QWeatherAirQualityResponse>(client,
            new Uri(baseAddress,
                $"airquality/v1/current/{latitude}/{longitude}?lang={Uri.EscapeDataString(language)}"),
            settings,
            cancellationToken);

        var index = response.Indexes.FirstOrDefault(item =>
                !string.Equals(item.Code, "qaqi", StringComparison.OrdinalIgnoreCase))
            ?? (response.Indexes.Count > 0 ? response.Indexes[0] : null);
        if (index is null || string.IsNullOrWhiteSpace(index.AqiDisplay))
        {
            return null;
        }

        var pollutants = response.Pollutants
            .Where(item => item.Concentration is not null)
            .Select(item => new AirPollutant(
                item.Code,
                item.Name,
                item.Concentration!.Value,
                item.Concentration.Unit))
            .ToArray();
        return new AirQuality(
            DateTimeOffset.UtcNow,
            index.AqiDisplay,
            index.Category,
            string.IsNullOrWhiteSpace(index.PrimaryPollutant?.Name) ? null : index.PrimaryPollutant.Name,
            string.IsNullOrWhiteSpace(index.Health?.Advice?.GeneralPopulation)
                ? null
                : index.Health.Advice.GeneralPopulation,
            pollutants,
            "和风天气",
            response.Metadata.Attributions);
    }

    public async Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
        string keyword,
        string language,
        CancellationToken cancellationToken)
    {
        var settings = settingsService.Load().QWeather;
        ValidateConfiguration(settings);
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = settings.RequestTimeout;

        var baseAddress = NormalizeBaseAddress(settings.BaseAddress);
        var normalizedLanguage = string.IsNullOrWhiteSpace(language) ? settings.Language : language;
        var queryString = $"location={Uri.EscapeDataString(keyword.Trim())}&number=10&lang={Uri.EscapeDataString(normalizedLanguage)}";
        var response = await GetAsync<QWeatherLocationResponse>(client,
            new Uri(baseAddress, $"geo/v2/city/lookup?{queryString}"), settings, cancellationToken);
        EnsureSuccessful(response.Code, "城市搜索");

        return response.Locations.Select(location => new LocationSearchResult(
            new WeatherLocation(
                location.Name,
                ParseDouble(location.Latitude, "location.lat"),
                ParseDouble(location.Longitude, "location.lon"),
                location.TimeZoneId,
                location.Id),
            string.IsNullOrWhiteSpace(location.AdministrativeArea2)
                ? location.AdministrativeArea1
                : location.AdministrativeArea2,
            location.Country,
            ProviderId)).ToArray();
    }

    public async Task<WeatherSnapshot> GetWeatherAsync(
        WeatherQuery query,
        CancellationToken cancellationToken)
    {
        var settings = settingsService.Load().QWeather;
        ValidateConfiguration(settings);
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = settings.RequestTimeout;

        var baseAddress = NormalizeBaseAddress(settings.BaseAddress);
        var location = GetLocationParameter(query.Location);
        var language = string.IsNullOrWhiteSpace(query.Language) ? settings.Language : query.Language;
        var queryString = $"location={Uri.EscapeDataString(location)}&lang={Uri.EscapeDataString(language)}&unit=m";

        var nowTask = GetAsync<QWeatherNowResponse>(client,
            new Uri(baseAddress, $"v7/weather/now?{queryString}"), settings, cancellationToken);
        var hourlyTask = GetAsync<QWeatherHourlyResponse>(client,
            new Uri(baseAddress, $"v7/weather/{settings.HourlyForecastHours}?{queryString}"), settings, cancellationToken);
        var dailyTask = GetAsync<QWeatherDailyResponse>(client,
            new Uri(baseAddress, $"v7/weather/{settings.DailyForecastDays}?{queryString}"), settings, cancellationToken);

        await Task.WhenAll(nowTask, hourlyTask, dailyTask);
        var nowResponse = await nowTask;
        var hourlyResponse = await hourlyTask;
        var dailyResponse = await dailyTask;

        EnsureSuccessful(nowResponse.Code, "实时天气");
        EnsureSuccessful(hourlyResponse.Code, "逐小时天气");
        EnsureSuccessful(dailyResponse.Code, "逐日天气");

        var now = nowResponse.Now ?? throw new QWeatherException("和风天气实时天气响应缺少 now 数据。");
        return new WeatherSnapshot(
            ProviderId,
            query.Location,
            DateTimeOffset.UtcNow,
            new CurrentWeather(
                ParseDateTimeOffset(now.ObservationTime, "now.obsTime"),
                ParseDouble(now.Temperature, "now.temp"),
                ParseDouble(now.FeelsLike, "now.feelsLike"),
                ParseInt32(now.Humidity, "now.humidity"),
                MapCondition(now.Icon),
                now.Text,
                new CurrentWeatherDetails(
                    NormalizeOptionalText(now.WindDirection),
                    ParseNullableDouble(now.WindDirectionDegrees),
                    NormalizeOptionalText(now.WindScale),
                    ParseNullableDouble(now.WindSpeed),
                    ParseNullableDouble(now.Precipitation),
                    ParseNullableDouble(now.Pressure),
                    ParseNullableDouble(now.Visibility),
                    ParseNullableInt32(now.CloudCover),
                    ParseNullableDouble(now.DewPoint))),
            hourlyResponse.Hourly.Select(MapHourly).ToArray(),
            dailyResponse.Daily.Select(MapDaily).ToArray());
    }

    private static async Task<T> GetAsync<T>(
        HttpClient client,
        Uri requestUri,
        QWeatherRuntimeSettings settings,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        ApplyAuthentication(request, settings);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new QWeatherException(
                $"和风天气请求失败，HTTP 状态码为 {(int)response.StatusCode}。",
                response.StatusCode);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(stream, SerializerOptions, cancellationToken)
            ?? throw new QWeatherException("和风天气返回了空响应。");
    }

    private static void ApplyAuthentication(HttpRequestMessage request, QWeatherRuntimeSettings settings)
    {
        request.Headers.Add("X-QW-Api-Key", settings.ApiKey);
    }

    private static void ValidateConfiguration(QWeatherRuntimeSettings settings)
    {
        if (!settings.Enabled)
        {
            throw new QWeatherException("和风天气供应商尚未启用。");
        }

        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new QWeatherException("和风天气 API Key 尚未配置。");
        }
    }

    private static Uri NormalizeBaseAddress(string baseAddress) =>
        QWeatherHostNormalizer.TryNormalize(baseAddress, out var normalizedAddress)
            ? new Uri(normalizedAddress, UriKind.Absolute)
            : throw new QWeatherException("和风天气 API Host 格式无效。");

    private static string GetLocationParameter(WeatherLocation location) =>
        !string.IsNullOrWhiteSpace(location.ProviderLocationId)
            ? location.ProviderLocationId
            : FormattableString.Invariant($"{location.Longitude:0.##},{location.Latitude:0.##}");

    private static HourlyForecast MapHourly(QWeatherHourly item) => new(
        ParseDateTimeOffset(item.ForecastTime, "hourly.fxTime"),
        ParseDouble(item.Temperature, "hourly.temp"),
        MapCondition(item.Icon),
        item.Text);

    private static DailyForecast MapDaily(QWeatherDaily item) => new(
        ParseDateOnly(item.ForecastDate, "daily.fxDate"),
        ParseDouble(item.MinimumTemperature, "daily.tempMin"),
        ParseDouble(item.MaximumTemperature, "daily.tempMax"),
        MapCondition(item.DayIcon),
        item.DayText);

    private static WeatherAlert MapAlert(QWeatherAlert item) => new(
        item.Id,
        item.Headline,
        item.EventType.Name,
        item.SenderName,
        ParseDateTimeOffset(item.IssuedTime, "alert.issuedTime"),
        ParseNullableDateTimeOffset(item.EffectiveTime, "alert.effectiveTime"),
        ParseNullableDateTimeOffset(item.OnsetTime, "alert.onsetTime"),
        ParseNullableDateTimeOffset(item.ExpireTime, "alert.expireTime"),
        MapAlertSeverity(item.Severity),
        string.IsNullOrWhiteSpace(item.Color?.Code) ? null : item.Color.Code,
        item.Description,
        string.IsNullOrWhiteSpace(item.Criteria) ? null : item.Criteria,
        string.IsNullOrWhiteSpace(item.Instruction) ? null : item.Instruction,
        item.MessageType.Code,
        item.MessageType.Supersedes,
        MapAlertKind(item.EventType.Name));

    private static WeatherAlertKind MapAlertKind(string eventName)
    {
        var name = eventName.Trim().ToLowerInvariant();
        if (ContainsAny(name, "台风", "热带气旋", "飓风", "typhoon", "cyclone", "hurricane"))
        {
            return WeatherAlertKind.TropicalCyclone;
        }
        if (ContainsAny(name, "高温", "酷热", "heat", "hot temperature"))
        {
            return WeatherAlertKind.Heat;
        }
        if (ContainsAny(name, "暴雨", "强降雨", "rainstorm", "heavy rain"))
        {
            return WeatherAlertKind.HeavyRain;
        }
        if (ContainsAny(name, "冰雹", "hail"))
        {
            return WeatherAlertKind.Hail;
        }
        if (ContainsAny(name, "雷暴", "雷电", "thunderstorm", "lightning"))
        {
            return WeatherAlertKind.Thunderstorm;
        }
        if (ContainsAny(name, "大风", "强风", "烈风", "gale", "strong wind", "wind"))
        {
            return WeatherAlertKind.Wind;
        }
        if (ContainsAny(name, "寒潮", "低温", "霜冻", "冰冻", "cold wave", "freeze", "frost"))
        {
            return WeatherAlertKind.ColdWave;
        }
        if (ContainsAny(name, "暴雪", "大雪", "blizzard", "heavy snow", "snow"))
        {
            return WeatherAlertKind.Snow;
        }
        if (ContainsAny(name, "大雾", "浓雾", "fog", "mist"))
        {
            return WeatherAlertKind.Fog;
        }
        if (ContainsAny(name, "霾", "沙尘", "扬沙", "haze", "sandstorm", "dust"))
        {
            return WeatherAlertKind.Haze;
        }
        if (ContainsAny(name, "洪水", "内涝", "山洪", "flood"))
        {
            return WeatherAlertKind.Flood;
        }
        if (ContainsAny(name, "火险", "野火", "森林火灾", "wildfire", "fire weather"))
        {
            return WeatherAlertKind.Fire;
        }

        return WeatherAlertKind.Unknown;
    }

    private static bool ContainsAny(string value, params string[] candidates) =>
        candidates.Any(candidate => value.Contains(candidate, StringComparison.Ordinal));

    private static WeatherAlertSeverity MapAlertSeverity(string severity) => severity.ToLowerInvariant() switch
    {
        "minor" => WeatherAlertSeverity.Minor,
        "moderate" => WeatherAlertSeverity.Moderate,
        "severe" => WeatherAlertSeverity.Severe,
        "extreme" => WeatherAlertSeverity.Extreme,
        _ => WeatherAlertSeverity.Unknown,
    };

    private static WeatherCondition MapCondition(string icon) => icon switch
    {
        "100" or "150" => WeatherCondition.Clear,
        "101" or "102" or "151" or "152" => WeatherCondition.PartlyCloudy,
        "103" or "153" => WeatherCondition.Cloudy,
        "104" => WeatherCondition.Overcast,
        "302" or "303" or "304" => WeatherCondition.Thunderstorm,
        _ when icon.StartsWith('3') => WeatherCondition.Rain,
        _ when icon.StartsWith('4') => WeatherCondition.Snow,
        "500" or "501" => WeatherCondition.Fog,
        _ when icon.StartsWith('5') => WeatherCondition.Haze,
        _ => WeatherCondition.Unknown,
    };

    private static double ParseDouble(string value, string fieldName) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw new QWeatherException($"和风天气字段 {fieldName} 不是有效数值。");

    private static int ParseInt32(string value, string fieldName) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw new QWeatherException($"和风天气字段 {fieldName} 不是有效整数。");

    private static double? ParseNullableDouble(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;

    private static int? ParseNullableInt32(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DateTimeOffset ParseDateTimeOffset(string value, string fieldName) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
            ? result
            : throw new QWeatherException($"和风天气字段 {fieldName} 不是有效时间。");

    private static DateTimeOffset? ParseNullableDateTimeOffset(string? value, string fieldName) =>
        string.IsNullOrWhiteSpace(value) ? null : ParseDateTimeOffset(value, fieldName);

    private static DateOnly ParseDateOnly(string value, string fieldName) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
            ? result
            : throw new QWeatherException($"和风天气字段 {fieldName} 不是有效日期。");

    private static void EnsureSuccessful(string code, string operation)
    {
        if (!string.Equals(code, "200", StringComparison.Ordinal))
        {
            throw new QWeatherException($"和风天气{operation}请求失败，供应商代码为 {code}。", providerCode: code);
        }
    }
}
