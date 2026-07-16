using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;

namespace ClearSky.Weather.Infrastructure.Providers.Mock;

public sealed class MockWeatherProvider : IWeatherProvider
{
    private static readonly WeatherLocation[] Locations =
    [
        new("上海", 31.23, 121.47, "Asia/Shanghai"),
        new("北京", 39.90, 116.41, "Asia/Shanghai"),
        new("广州", 23.13, 113.26, "Asia/Shanghai"),
        new("深圳", 22.54, 114.06, "Asia/Shanghai"),
        new("成都", 30.57, 104.07, "Asia/Shanghai"),
    ];

    public string ProviderId => "mock";

    public WeatherCapabilities Capabilities => WeatherCapabilities.Current |
        WeatherCapabilities.HourlyForecast | WeatherCapabilities.DailyForecast |
        WeatherCapabilities.LocationSearch | WeatherCapabilities.AirQuality |
        WeatherCapabilities.Alerts;

    public Task<WeatherAlertSet?> GetWeatherAlertsAsync(
        WeatherQuery query,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var now = DateTimeOffset.Now;
        var issuedAt = new DateTimeOffset(
            now.Year,
            now.Month,
            now.Day,
            0,
            0,
            0,
            now.Offset);
        IReadOnlyList<WeatherAlert> alerts = string.Equals(
            query.Location.DisplayName, "上海", StringComparison.OrdinalIgnoreCase)
            ?
            [
                new WeatherAlert(
                    "mock-wind-alert-v2",
                    "大风蓝色预警",
                    "大风",
                    "示例气象台",
                    issuedAt,
                    issuedAt,
                    issuedAt,
                    issuedAt.AddDays(1),
                    WeatherAlertSeverity.Minor,
                    "blue",
                    "预计未来数小时可能出现较强阵风，请注意出行安全。",
                    null,
                    "关好门窗，远离临时搭建物和高空悬挂物。",
                    "alert",
                    [],
                    WeatherAlertKind.Wind),
            ]
            : [];
        return Task.FromResult<WeatherAlertSet?>(new WeatherAlertSet(
            now,
            alerts,
            ["示例预警数据，仅用于界面演示。"]));
    }

    public Task<AirQuality?> GetAirQualityAsync(
        WeatherQuery query,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        AirQuality airQuality = new(
            DateTimeOffset.Now,
            "42",
            "优",
            null,
            "空气质量很好，适合户外活动。",
            [
                new AirPollutant("pm2p5", "PM2.5", 18, "μg/m³"),
                new AirPollutant("pm10", "PM10", 36, "μg/m³"),
            ],
            "示例数据",
            []);
        return Task.FromResult<AirQuality?>(airQuality);
    }

    public Task<WeatherSnapshot> GetWeatherAsync(WeatherQuery query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var now = DateTimeOffset.Now;
        var hourly = Enumerable.Range(1, 8)
            .Select(offset => new HourlyForecast(now.AddHours(offset), 23 + Math.Sin(offset / 2d) * 3,
                offset < 5 ? WeatherCondition.PartlyCloudy : WeatherCondition.Cloudy,
                offset < 5 ? "晴间多云" : "多云"))
            .ToArray();
        var daily = Enumerable.Range(0, 7)
            .Select(offset => new DailyForecast(DateOnly.FromDateTime(now.Date.AddDays(offset)),
                18 + offset % 2, 27 + offset % 3,
                offset == 2 ? WeatherCondition.Rain : WeatherCondition.PartlyCloudy,
                offset == 2 ? "阵雨" : "晴间多云"))
            .ToArray();
        return Task.FromResult(new WeatherSnapshot(ProviderId, query.Location, now,
            new CurrentWeather(
                now.AddMinutes(-8), 26, 27, 58, WeatherCondition.PartlyCloudy, "晴间多云",
                new CurrentWeatherDetails("东南风", 135, "3", 14, 0, 1008, 18, 35, 17)),
            hourly, daily));
    }

    public Task<IReadOnlyList<LocationSearchResult>> SearchLocationsAsync(
        string keyword,
        string language,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<LocationSearchResult> results = Locations
            .Where(location => location.DisplayName.Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(location => new LocationSearchResult(location, location.DisplayName, "中国", ProviderId))
            .ToArray();
        return Task.FromResult(results);
    }
}
