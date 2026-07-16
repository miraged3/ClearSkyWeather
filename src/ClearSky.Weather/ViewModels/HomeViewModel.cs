using System.Collections.ObjectModel;
using System.Globalization;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace ClearSky.Weather.ViewModels;

public partial class HomeViewModel(
    IWeatherFacade weatherFacade,
    IWeatherLocationStore locationStore,
    IWeatherAlertNotificationService alertNotificationService,
    IAppPreferencesService preferencesService) : ObservableObject
{
    private static readonly WeatherLocation DefaultLocation = new("上海", 31.23, 121.47, "Asia/Shanghai");

    [ObservableProperty]
    public partial string LocationName { get; set; } = DefaultLocation.DisplayName;

    [ObservableProperty]
    public partial string LocationContext { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Temperature { get; set; } = "--°";

    [ObservableProperty]
    public partial string Condition { get; set; } = "正在准备天气数据";

    [ObservableProperty]
    public partial Uri CurrentIconSource { get; set; } =
        WeatherPresentation.GetIconSource(WeatherCondition.Unknown, isDaytime: true);

    [ObservableProperty]
    public partial Uri CurrentAnimationSource { get; set; } =
        WeatherPresentation.GetAnimationSource(WeatherCondition.Unknown, isDaytime: true);

    [ObservableProperty]
    public partial string CurrentIconDescription { get; set; } = "天气状况";

    [ObservableProperty]
    public partial string FeelsLikeTemperature { get; set; } = "--°";

    [ObservableProperty]
    public partial string Humidity { get; set; } = "--%";

    [ObservableProperty]
    public partial Visibility WeatherDetailsVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    public partial Visibility AirQualityVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    public partial string AirQualityAqi { get; set; } = "--";

    [ObservableProperty]
    public partial string AirQualityCategory { get; set; } = "暂时无法获取空气质量";

    [ObservableProperty]
    public partial string AirQualityPrimaryPollutant { get; set; } = "首要污染物：无";

    [ObservableProperty]
    public partial string AirQualityAdvice { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Pm25Concentration { get; set; } = "--";

    [ObservableProperty]
    public partial string Pm10Concentration { get; set; } = "--";

    [ObservableProperty]
    public partial string AirQualityMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Visibility WeatherAlertsVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    public partial string WeatherAlertsMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UpdatedAt { get; set; } = "尚未更新";

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    public partial bool IsLoading { get; set; }

    public ObservableCollection<DailyForecastItem> DailyForecasts { get; } = [];

    public ObservableCollection<HourlyForecastItem> HourlyForecasts { get; } = [];

    public ObservableCollection<WeatherDetailItem> WeatherDetails { get; } = [];

    public ObservableCollection<AirQualityAttributionItem> AirQualityAttributions { get; } = [];

    public ObservableCollection<WeatherAlertItem> WeatherAlerts { get; } = [];

    public ObservableCollection<WeatherAlertAttributionItem> WeatherAlertAttributions { get; } = [];

    private bool CanRefresh() => !IsLoading;

    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        RefreshCoreAsync(forceRefresh: false, isInitialLoad: true, cancellationToken);

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private Task RefreshAsync(CancellationToken cancellationToken) =>
        RefreshCoreAsync(forceRefresh: true, isInitialLoad: false, cancellationToken);

    private async Task RefreshCoreAsync(
        bool forceRefresh,
        bool isInitialLoad,
        CancellationToken cancellationToken)
    {
        try
        {
            IsLoading = true;
            ErrorMessage = null;
            var location = await locationStore.GetDefaultAsync(cancellationToken) ?? DefaultLocation;
            location = await ResolveLegacyDeviceLocationNameAsync(location, cancellationToken);
            var query = new WeatherQuery(location, ForceRefresh: forceRefresh);
            var cached = await weatherFacade.GetCachedWeatherAsync(query, cancellationToken);
            if (cached is not null)
            {
                ApplySnapshot(cached.Snapshot with { Location = location });
            }

            if (isInitialLoad &&
                !preferencesService.Load().RefreshOnStartup &&
                cached is not null)
            {
                return;
            }

            var result = await weatherFacade.GetWeatherAsync(query, cancellationToken);
            ApplySnapshot(result.Snapshot with { Location = location });
            ApplyAirQualityStatus(result.AirQualityStatus);
            ApplyWeatherAlertsStatus(result.WeatherAlertsStatus);
            try
            {
                await alertNotificationService.ShowNewAlertsAsync(
                    result.Snapshot.ProviderId,
                    result.Snapshot.WeatherAlerts,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                // Windows notification failures must not hide successfully loaded weather.
            }
            ErrorMessage = result.IsStale
                ? "天气暂时无法更新，当前显示上次保存的数据。"
                : null;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            ErrorMessage = "天气暂时无法更新，请稍后重试。";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task<WeatherLocation> ResolveLegacyDeviceLocationNameAsync(
        WeatherLocation location,
        CancellationToken cancellationToken)
    {
        if (!location.IsDeviceLocation ||
            !string.Equals(location.DisplayName, "当前位置", StringComparison.Ordinal))
        {
            return location;
        }

        try
        {
            var coordinates = string.Create(
                CultureInfo.InvariantCulture,
                $"{location.Longitude:0.00},{location.Latitude:0.00}");
            var results = await weatherFacade.SearchLocationsAsync(
                coordinates, "zh", cancellationToken);
            if (results.Count == 0 || string.IsNullOrWhiteSpace(results[0].Location.DisplayName))
            {
                return location;
            }

            var resolvedLocation = location with
            {
                DisplayName = results[0].Location.DisplayName,
                TimeZoneId = results[0].Location.TimeZoneId,
            };
            await locationStore.SaveAndSetDefaultAsync(resolvedLocation, cancellationToken);
            return resolvedLocation;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return location;
        }
    }

    private void ApplySnapshot(WeatherSnapshot snapshot)
    {
        var temperatureUnit = preferencesService.Load().TemperatureUnit;
        LocationName = snapshot.Location.DisplayName;
        LocationContext = snapshot.Location.IsDeviceLocation ? "当前位置" : string.Empty;
        Temperature = TemperatureFormatter.Format(
            snapshot.Current.TemperatureCelsius, temperatureUnit);
        Condition = snapshot.Current.Description;
        var isDaytime = WeatherPresentation.IsDaytime(snapshot.Current.ObservedAt);
        CurrentIconSource = WeatherPresentation.GetIconSource(
            snapshot.Current.Condition,
            isDaytime);
        CurrentAnimationSource = WeatherPresentation.GetAnimationSource(
            snapshot.Current.Condition,
            isDaytime);
        CurrentIconDescription = snapshot.Current.Description;
        FeelsLikeTemperature = TemperatureFormatter.Format(
            snapshot.Current.FeelsLikeCelsius, temperatureUnit);
        Humidity = $"{snapshot.Current.HumidityPercent}%";
        UpdatedAt = $"更新于 {snapshot.Current.ObservedAt:HH:mm}";
        ApplyWeatherDetails(snapshot.Current, temperatureUnit);
        ApplyAirQuality(snapshot.AirQuality);
        ApplyWeatherAlerts(snapshot.WeatherAlerts);

        var today = DateOnly.FromDateTime(snapshot.Current.ObservedAt.DateTime);
        HourlyForecasts.Clear();
        foreach (var forecast in snapshot.Hourly.Take(24))
        {
            HourlyForecasts.Add(new HourlyForecastItem(
                WeatherPresentation.GetHourLabel(forecast.ForecastTime, today),
                forecast.Description,
                TemperatureFormatter.Format(forecast.TemperatureCelsius, temperatureUnit),
                WeatherPresentation.GetIconSource(
                    forecast.Condition,
                    WeatherPresentation.IsDaytime(forecast.ForecastTime)),
                forecast.Description));
        }

        DailyForecasts.Clear();
        foreach (var forecast in snapshot.Daily)
        {
            DailyForecasts.Add(new DailyForecastItem(
                WeatherPresentation.GetDayLabel(forecast.Date, today),
                forecast.Date.ToString("MM月dd日", CultureInfo.InvariantCulture),
                forecast.Description,
                TemperatureFormatter.FormatRange(
                    forecast.MinimumTemperatureCelsius,
                    forecast.MaximumTemperatureCelsius,
                    temperatureUnit),
                WeatherPresentation.GetIconSource(forecast.Condition, isDaytime: true),
                forecast.Description));
        }
    }

    private void ApplyWeatherDetails(
        CurrentWeather current,
        TemperatureUnit temperatureUnit)
    {
        WeatherDetails.Clear();
        WeatherDetails.Add(new WeatherDetailItem(
            "体感", TemperatureFormatter.Format(current.FeelsLikeCelsius, temperatureUnit)));
        WeatherDetails.Add(new WeatherDetailItem("湿度", $"{current.HumidityPercent}%"));

        var details = current.Details;
        if (details is null)
        {
            WeatherDetailsVisibility = Visibility.Visible;
            return;
        }

        var windParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(details.WindDirection))
        {
            windParts.Add(details.WindDirection);
        }
        if (!string.IsNullOrWhiteSpace(details.WindScale))
        {
            windParts.Add($"{details.WindScale}级");
        }
        if (details.WindSpeedKilometersPerHour is double windSpeed)
        {
            windParts.Add($"{windSpeed:0.#} km/h");
        }
        if (windParts.Count > 0)
        {
            WeatherDetails.Add(new WeatherDetailItem("风", string.Join(" · ", windParts)));
        }

        AddMetric("降水量", details.PrecipitationMillimeters, "mm");
        AddMetric("气压", details.PressureHectopascals, "hPa");
        AddMetric("能见度", details.VisibilityKilometers, "km");

        WeatherDetailsVisibility = WeatherDetails.Count > 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        void AddMetric(string label, double? value, string unit)
        {
            if (value is double metric)
            {
                WeatherDetails.Add(new WeatherDetailItem(label, $"{metric:0.#} {unit}"));
            }
        }
    }

    private void ApplyAirQuality(AirQuality? airQuality)
    {
        if (airQuality is null)
        {
            AirQualityVisibility = Visibility.Collapsed;
            AirQualityAqi = "--";
            AirQualityCategory = "暂时无法获取空气质量";
            AirQualityPrimaryPollutant = "首要污染物：无";
            AirQualityAdvice = string.Empty;
            Pm25Concentration = "--";
            Pm10Concentration = "--";
            AirQualityAttributions.Clear();
            return;
        }

        AirQualityVisibility = Visibility.Visible;
        AirQualityAqi = string.IsNullOrWhiteSpace(airQuality.Aqi) ? "--" : airQuality.Aqi;
        AirQualityCategory = string.IsNullOrWhiteSpace(airQuality.Category)
            ? "空气质量"
            : airQuality.Category;
        AirQualityPrimaryPollutant = string.IsNullOrWhiteSpace(airQuality.PrimaryPollutant)
            ? "首要污染物：无"
            : $"首要污染物：{airQuality.PrimaryPollutant}";
        AirQualityAdvice = airQuality.HealthAdvice ?? string.Empty;
        var pollutants = airQuality.Pollutants ?? [];
        var attributionUrls = airQuality.AttributionUrls ?? [];
        Pm25Concentration = FormatPollutant(pollutants, "pm2p5");
        Pm10Concentration = FormatPollutant(pollutants, "pm10");
        AirQualityAttributions.Clear();
        if (attributionUrls.Count == 0)
        {
            AirQualityAttributions.Add(new AirQualityAttributionItem(
                $"空气质量数据来源：{airQuality.AttributionName}", null));
        }
        else
        {
            for (var index = 0; index < attributionUrls.Count; index++)
            {
                var attribution = attributionUrls[index];
                AirQualityAttributions.Add(new AirQualityAttributionItem(
                    index == 0
                        ? $"空气质量数据来源：{airQuality.AttributionName}"
                        : $"数据来源说明 {index + 1}",
                    Uri.TryCreate(attribution, UriKind.Absolute, out var attributionUri)
                        ? attributionUri
                        : null));
            }
        }
    }

    private void ApplyAirQualityStatus(AirQualityStatus status)
    {
        AirQualityMessage = status switch
        {
            AirQualityStatus.Stale => "空气质量暂时无法更新，当前显示上次保存的数据。",
            AirQualityStatus.Unavailable => "空气质量暂时无法获取，请稍后重试。",
            _ => string.Empty,
        };
        if (status == AirQualityStatus.Unavailable)
        {
            AirQualityVisibility = Visibility.Visible;
        }
    }

    private void ApplyWeatherAlerts(WeatherAlertSet? weatherAlerts)
    {
        WeatherAlerts.Clear();
        WeatherAlertAttributions.Clear();
        if (weatherAlerts is null || weatherAlerts.Alerts.Count == 0)
        {
            WeatherAlertsVisibility = Visibility.Collapsed;
            return;
        }

        WeatherAlertsVisibility = Visibility.Visible;
        foreach (var alert in weatherAlerts.Alerts)
        {
            WeatherAlerts.Add(new WeatherAlertItem(alert, weatherAlerts.Attributions));
        }

        for (var index = 0; index < weatherAlerts.Attributions.Count; index++)
        {
            var attribution = weatherAlerts.Attributions[index];
            var isLink = Uri.TryCreate(attribution, UriKind.Absolute, out var attributionUri);
            WeatherAlertAttributions.Add(new WeatherAlertAttributionItem(
                isLink ? $"查看预警数据来源{(index == 0 ? string.Empty : $" {index + 1}")}" : attribution,
                isLink ? attributionUri : null));
        }
    }

    private void ApplyWeatherAlertsStatus(WeatherAlertsStatus status)
    {
        WeatherAlertsMessage = status == WeatherAlertsStatus.Stale
            ? "预警暂时无法更新，当前显示上次保存的信息。"
            : string.Empty;
    }

    internal static string GetAlertSeverityText(WeatherAlertSeverity severity) => severity switch
    {
        WeatherAlertSeverity.Minor => "一般预警",
        WeatherAlertSeverity.Moderate => "较重预警",
        WeatherAlertSeverity.Severe => "严重预警",
        WeatherAlertSeverity.Extreme => "特别严重预警",
        _ => "天气预警",
    };

    private static string FormatPollutant(IReadOnlyList<AirPollutant> pollutants, string code)
    {
        var pollutant = pollutants.FirstOrDefault(item =>
            string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase));
        return pollutant is null
            ? "--"
            : $"{pollutant.Concentration:0.#} {pollutant.Unit.Replace("m3", "m³", StringComparison.OrdinalIgnoreCase)}";
    }
}

public sealed record HourlyForecastItem(
    string Time,
    string Description,
    string Temperature,
    Uri IconSource,
    string IconDescription);

public sealed record WeatherDetailItem(string Label, string Value);

public sealed record AirQualityAttributionItem(string Text, Uri? Uri)
{
    public Visibility LinkVisibility => Uri is null ? Visibility.Collapsed : Visibility.Visible;

    public Visibility TextVisibility => Uri is null ? Visibility.Visible : Visibility.Collapsed;
}

public sealed record WeatherAlertItem(
    WeatherAlert Alert,
    IReadOnlyList<string> Attributions)
{
    public string Headline => Alert.Headline;

    public string TypeText => GetResolvedKind() switch
    {
        WeatherAlertKind.Heat => "高温",
        WeatherAlertKind.HeavyRain => "暴雨",
        WeatherAlertKind.Hail => "冰雹",
        WeatherAlertKind.Thunderstorm => "雷暴",
        WeatherAlertKind.Wind => "大风",
        WeatherAlertKind.TropicalCyclone => "台风",
        WeatherAlertKind.ColdWave => "寒潮",
        WeatherAlertKind.Snow => "暴雪",
        WeatherAlertKind.Fog => "大雾",
        WeatherAlertKind.Haze => "霾",
        WeatherAlertKind.Flood => "洪水",
        WeatherAlertKind.Fire => "火险",
        _ => GetFallbackTypeText(),
    };

    public SolidColorBrush ForegroundBrush => new(GetAccentColor());

    private Color GetAccentColor()
    {
        var colorCode = Alert.ColorCode?.Trim().ToLowerInvariant();
        return colorCode switch
        {
            "blue" or "蓝" or "蓝色" => Blue,
            "yellow" or "黄" or "黄色" => Yellow,
            "orange" or "橙" or "橙色" => Orange,
            "red" or "红" or "红色" => Red,
            _ => Alert.Severity switch
            {
                WeatherAlertSeverity.Minor => Blue,
                WeatherAlertSeverity.Moderate => Yellow,
                WeatherAlertSeverity.Severe => Orange,
                WeatherAlertSeverity.Extreme => Red,
                _ => Gray,
            },
        };
    }

    private WeatherAlertKind GetResolvedKind()
    {
        if (Alert.Kind != WeatherAlertKind.Unknown)
        {
            return Alert.Kind;
        }

        var name = Alert.EventName.ToLowerInvariant();
        if (ContainsAny(name, "台风", "热带气旋", "飓风", "typhoon", "cyclone", "hurricane"))
        {
            return WeatherAlertKind.TropicalCyclone;
        }
        if (ContainsAny(name, "高温", "酷热", "heat")) return WeatherAlertKind.Heat;
        if (ContainsAny(name, "暴雨", "强降雨", "rainstorm", "heavy rain")) return WeatherAlertKind.HeavyRain;
        if (ContainsAny(name, "冰雹", "hail")) return WeatherAlertKind.Hail;
        if (ContainsAny(name, "雷暴", "雷电", "thunder", "lightning")) return WeatherAlertKind.Thunderstorm;
        if (ContainsAny(name, "大风", "强风", "烈风", "gale", "wind")) return WeatherAlertKind.Wind;
        if (ContainsAny(name, "寒潮", "低温", "霜冻", "冰冻", "cold", "freeze", "frost")) return WeatherAlertKind.ColdWave;
        if (ContainsAny(name, "暴雪", "大雪", "blizzard", "snow")) return WeatherAlertKind.Snow;
        if (ContainsAny(name, "大雾", "浓雾", "fog", "mist")) return WeatherAlertKind.Fog;
        if (ContainsAny(name, "霾", "沙尘", "扬沙", "haze", "sandstorm", "dust")) return WeatherAlertKind.Haze;
        if (ContainsAny(name, "洪水", "内涝", "山洪", "flood")) return WeatherAlertKind.Flood;
        if (ContainsAny(name, "火险", "野火", "森林火灾", "wildfire", "fire")) return WeatherAlertKind.Fire;
        return WeatherAlertKind.Unknown;
    }

    private string GetFallbackTypeText()
    {
        var value = Alert.EventName.Trim();
        string[] suffixes = ["预警信号", "预警", "警报", "警告", " Warning", " Alert"];
        foreach (var suffix in suffixes)
        {
            if (value.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return value[..^suffix.Length].Trim();
            }
        }

        return value;
    }

    private static bool ContainsAny(string value, params string[] candidates) =>
        candidates.Any(candidate => value.Contains(candidate, StringComparison.Ordinal));

    private static readonly Color Blue = Color.FromArgb(255, 52, 137, 199);
    private static readonly Color Yellow = Color.FromArgb(255, 214, 157, 0);
    private static readonly Color Orange = Color.FromArgb(255, 230, 112, 36);
    private static readonly Color Red = Color.FromArgb(255, 196, 43, 48);
    private static readonly Color Gray = Color.FromArgb(255, 112, 112, 112);
}

public sealed record WeatherAlertAttributionItem(string Text, Uri? Uri)
{
    public Visibility LinkVisibility => Uri is null ? Visibility.Collapsed : Visibility.Visible;

    public Visibility TextVisibility => Uri is null ? Visibility.Visible : Visibility.Collapsed;
}

public sealed record DailyForecastItem(
    string Day,
    string Date,
    string Description,
    string TemperatureRange,
    Uri IconSource,
    string IconDescription);
