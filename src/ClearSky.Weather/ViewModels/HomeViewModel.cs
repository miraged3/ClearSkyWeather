using System.Collections.ObjectModel;
using System.Globalization;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;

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
    public partial string Temperature { get; set; } = "--°";

    [ObservableProperty]
    public partial string Condition { get; set; } = "正在准备天气数据";

    [ObservableProperty]
    public partial string CurrentIconGlyph { get; set; } = "?";

    [ObservableProperty]
    public partial string CurrentIconDescription { get; set; } = "天气状况";

    [ObservableProperty]
    public partial string FeelsLikeTemperature { get; set; } = "--°";

    [ObservableProperty]
    public partial string Humidity { get; set; } = "--%";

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
            var query = new WeatherQuery(location, ForceRefresh: forceRefresh);
            var cached = await weatherFacade.GetCachedWeatherAsync(query, cancellationToken);
            if (cached is not null)
            {
                ApplySnapshot(cached.Snapshot);
            }

            if (isInitialLoad &&
                !preferencesService.Load().RefreshOnStartup &&
                cached is not null)
            {
                return;
            }

            var result = await weatherFacade.GetWeatherAsync(query, cancellationToken);
            ApplySnapshot(result.Snapshot);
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

    private void ApplySnapshot(WeatherSnapshot snapshot)
    {
        var temperatureUnit = preferencesService.Load().TemperatureUnit;
        LocationName = snapshot.Location.DisplayName;
        Temperature = TemperatureFormatter.Format(
            snapshot.Current.TemperatureCelsius, temperatureUnit);
        Condition = snapshot.Current.Description;
        CurrentIconGlyph = WeatherPresentation.GetIconGlyph(
            snapshot.Current.Condition,
            WeatherPresentation.IsDaytime(snapshot.Current.ObservedAt));
        CurrentIconDescription = snapshot.Current.Description;
        FeelsLikeTemperature = TemperatureFormatter.Format(
            snapshot.Current.FeelsLikeCelsius, temperatureUnit);
        Humidity = $"{snapshot.Current.HumidityPercent}%";
        UpdatedAt = $"更新于 {snapshot.Current.ObservedAt:HH:mm}";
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
                WeatherPresentation.GetIconGlyph(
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
                WeatherPresentation.GetIconGlyph(forecast.Condition, isDaytime: true),
                forecast.Description));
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
    string IconGlyph,
    string IconDescription);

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

    public string SeverityAndType =>
        $"{HomeViewModel.GetAlertSeverityText(Alert.Severity)} · {Alert.EventName}";

    public string IssuedAt => $"发布于 {Alert.IssuedAt:MM-dd HH:mm}";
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
    string IconGlyph,
    string IconDescription);
