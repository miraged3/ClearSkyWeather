using System.Collections.ObjectModel;
using System.Globalization;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;

namespace ClearSky.Weather.ViewModels;

public partial class HomeViewModel(
    IWeatherFacade weatherFacade,
    IWeatherLocationStore locationStore) : ObservableObject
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
    public partial string UpdatedAt { get; set; } = "尚未更新";

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    public partial bool IsLoading { get; set; }

    public ObservableCollection<DailyForecastItem> DailyForecasts { get; } = [];

    public ObservableCollection<HourlyForecastItem> HourlyForecasts { get; } = [];

    public ObservableCollection<AirQualityAttributionItem> AirQualityAttributions { get; } = [];

    private bool CanRefresh() => !IsLoading;

    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        RefreshCoreAsync(forceRefresh: false, cancellationToken);

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private Task RefreshAsync(CancellationToken cancellationToken) =>
        RefreshCoreAsync(forceRefresh: true, cancellationToken);

    private async Task RefreshCoreAsync(bool forceRefresh, CancellationToken cancellationToken)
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

            var result = await weatherFacade.GetWeatherAsync(query, cancellationToken);
            ApplySnapshot(result.Snapshot);
            ApplyAirQualityStatus(result.AirQualityStatus);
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
        LocationName = snapshot.Location.DisplayName;
        Temperature = $"{snapshot.Current.TemperatureCelsius:0}°";
        Condition = snapshot.Current.Description;
        CurrentIconGlyph = WeatherPresentation.GetIconGlyph(
            snapshot.Current.Condition,
            WeatherPresentation.IsDaytime(snapshot.Current.ObservedAt));
        CurrentIconDescription = snapshot.Current.Description;
        FeelsLikeTemperature = $"{snapshot.Current.FeelsLikeCelsius:0}°";
        Humidity = $"{snapshot.Current.HumidityPercent}%";
        UpdatedAt = $"更新于 {snapshot.Current.ObservedAt:HH:mm}";
        ApplyAirQuality(snapshot.AirQuality);

        var today = DateOnly.FromDateTime(snapshot.Current.ObservedAt.DateTime);
        HourlyForecasts.Clear();
        foreach (var forecast in snapshot.Hourly.Take(24))
        {
            HourlyForecasts.Add(new HourlyForecastItem(
                WeatherPresentation.GetHourLabel(forecast.ForecastTime, today),
                forecast.Description,
                $"{forecast.TemperatureCelsius:0}°",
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
                $"{forecast.MinimumTemperatureCelsius:0}° / {forecast.MaximumTemperatureCelsius:0}°",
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
        AirQualityAqi = airQuality.Aqi;
        AirQualityCategory = string.IsNullOrWhiteSpace(airQuality.Category)
            ? "空气质量"
            : airQuality.Category;
        AirQualityPrimaryPollutant = string.IsNullOrWhiteSpace(airQuality.PrimaryPollutant)
            ? "首要污染物：无"
            : $"首要污染物：{airQuality.PrimaryPollutant}";
        AirQualityAdvice = airQuality.HealthAdvice ?? string.Empty;
        Pm25Concentration = FormatPollutant(airQuality.Pollutants, "pm2p5");
        Pm10Concentration = FormatPollutant(airQuality.Pollutants, "pm10");
        AirQualityAttributions.Clear();
        if (airQuality.AttributionUrls.Count == 0)
        {
            AirQualityAttributions.Add(new AirQualityAttributionItem(
                $"空气质量数据来源：{airQuality.AttributionName}", null));
        }
        else
        {
            for (var index = 0; index < airQuality.AttributionUrls.Count; index++)
            {
                var attribution = airQuality.AttributionUrls[index];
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

public sealed record AirQualityAttributionItem(string Text, Uri? Uri);

public sealed record DailyForecastItem(
    string Day,
    string Date,
    string Description,
    string TemperatureRange,
    string IconGlyph,
    string IconDescription);
