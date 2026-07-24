using System.Collections.ObjectModel;
using System.Globalization;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Localization;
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
    IDeviceLocationService deviceLocationService,
    IReverseGeocodingService reverseGeocodingService,
    IWeatherAlertNotificationService alertNotificationService,
    IAppPreferencesService preferencesService,
    IAppLanguageService languageService,
    IWeatherBackgroundStateService backgroundStateService) : ObservableObject
{
    private static readonly (double Temperature, Color Color)[] TemperatureColorStops =
    [
        (-20, Color.FromArgb(255, 97, 87, 217)),
        (0, Color.FromArgb(255, 74, 131, 227)),
        (10, Color.FromArgb(255, 67, 183, 212)),
        (20, Color.FromArgb(255, 107, 197, 139)),
        (25, Color.FromArgb(255, 232, 196, 79)),
        (30, Color.FromArgb(255, 244, 154, 62)),
        (40, Color.FromArgb(255, 235, 85, 78)),
    ];

    [ObservableProperty]
    public partial string LocationName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LocationContext { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Visibility LocationContextVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    public partial string Temperature { get; set; } = "--°";

    [ObservableProperty]
    public partial string Condition { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Uri CurrentIconSource { get; set; } =
        WeatherPresentation.GetIconSource(WeatherCondition.Unknown, isDaytime: true);

    [ObservableProperty]
    public partial Uri CurrentAnimationSource { get; set; } =
        WeatherPresentation.GetAnimationSource(WeatherCondition.Unknown, isDaytime: true);

    [ObservableProperty]
    public partial string CurrentIconDescription { get; set; } = string.Empty;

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
    public partial string AirQualityCategory { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AirQualityPrimaryPollutant { get; set; } = string.Empty;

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
    public partial string UpdatedAt { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string WeatherAttributionText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Uri? WeatherAttributionUri { get; set; }

    [ObservableProperty]
    public partial Visibility WeatherAttributionVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    public partial int WeatherDataVersion { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LocationSetupVisibility))]
    [NotifyPropertyChangedFor(nameof(WeatherContentVisibility))]
    [NotifyCanExecuteChangedFor(nameof(UseCurrentLocationCommand))]
    public partial bool NeedsLocationSetup { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LocationSetupMessageVisibility))]
    public partial string LocationSetupMessage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LocationSettingsVisibility))]
    public partial bool ShowLocationSettings { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UseCurrentLocationText))]
    [NotifyPropertyChangedFor(nameof(LocationProgressVisibility))]
    [NotifyPropertyChangedFor(nameof(LocationIconVisibility))]
    [NotifyCanExecuteChangedFor(nameof(UseCurrentLocationCommand))]
    public partial bool IsLocating { get; set; }

    public Visibility LocationSetupVisibility =>
        NeedsLocationSetup ? Visibility.Visible : Visibility.Collapsed;

    public Visibility WeatherContentVisibility =>
        NeedsLocationSetup ? Visibility.Collapsed : Visibility.Visible;

    public Visibility LocationSetupMessageVisibility =>
        string.IsNullOrWhiteSpace(LocationSetupMessage)
            ? Visibility.Collapsed
            : Visibility.Visible;

    public Visibility LocationSettingsVisibility =>
        ShowLocationSettings ? Visibility.Visible : Visibility.Collapsed;

    public Visibility LocationProgressVisibility =>
        IsLocating ? Visibility.Visible : Visibility.Collapsed;

    public Visibility LocationIconVisibility =>
        IsLocating ? Visibility.Collapsed : Visibility.Visible;

    public string UseCurrentLocationText => IsLocating
        ? T("正在获取位置…", "Getting location…")
        : T("使用当前位置", "Use my location");

    public ObservableCollection<DailyForecastItem> DailyForecasts { get; } = [];

    public ObservableCollection<HourlyForecastItem> HourlyForecasts { get; } = [];

    public ObservableCollection<WeatherDetailItem> WeatherDetails { get; } = [];

    public ObservableCollection<AirQualityAttributionItem> AirQualityAttributions { get; } = [];

    public ObservableCollection<WeatherAlertItem> WeatherAlerts { get; } = [];

    public ObservableCollection<WeatherAlertAttributionItem> WeatherAlertAttributions { get; } = [];

    public bool IsDailyForecastChartView =>
        preferencesService.Load().DailyForecastView == DailyForecastViewMode.Chart;

    public void SaveDailyForecastView(bool showChart)
    {
        var viewMode = showChart
            ? DailyForecastViewMode.Chart
            : DailyForecastViewMode.List;
        var preferences = preferencesService.Load();
        if (preferences.DailyForecastView != viewMode)
        {
            preferencesService.Save(preferences with { DailyForecastView = viewMode });
        }
    }

    private bool CanRefresh() => !IsLoading;

    public Task LoadAsync(CancellationToken cancellationToken = default) =>
        RefreshCoreAsync(forceRefresh: false, isInitialLoad: true, cancellationToken);

    public Task ForceRefreshAsync(CancellationToken cancellationToken = default) =>
        RefreshCoreAsync(forceRefresh: true, isInitialLoad: false, cancellationToken);

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private Task RefreshAsync(CancellationToken cancellationToken) =>
        ForceRefreshAsync(cancellationToken);

    private bool CanUseCurrentLocation() => NeedsLocationSetup && !IsLocating;

    [RelayCommand(CanExecute = nameof(CanUseCurrentLocation), IncludeCancelCommand = true)]
    private async Task UseCurrentLocationAsync(CancellationToken cancellationToken)
    {
        try
        {
            IsLocating = true;
            ShowLocationSettings = false;
            LocationSetupMessage = T(
                "正在获取当前位置…",
                "Getting your current location…");
            var result = await deviceLocationService.GetCurrentLocationAsync(cancellationToken);
            if (result.Status == DeviceLocationStatus.AccessDenied)
            {
                ShowLocationSettings = true;
                LocationSetupMessage = T(
                    "无法使用当前位置。请搜索城市，或在 Windows 设置中开启位置权限。",
                    "Current location is unavailable. Search for a city or enable location access in Windows Settings.");
                return;
            }

            if (result.Status != DeviceLocationStatus.Success || result.Location is null)
            {
                LocationSetupMessage = T(
                    "暂时无法获取当前位置，请重试或搜索城市。",
                    "Could not get your location. Try again or search for a city.");
                return;
            }

            var location = await ResolveDeviceLocationNameAsync(
                result.Location,
                cancellationToken);
            await locationStore.SaveAndSetDefaultAsync(location, cancellationToken);
            NeedsLocationSetup = false;
            ShowLocationSettings = false;
            LocationSetupMessage = string.Empty;
            await RefreshCoreAsync(
                forceRefresh: true,
                isInitialLoad: false,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            LocationSetupMessage = T(
                "暂时无法获取当前位置，请重试或搜索城市。",
                "Could not get your location. Try again or search for a city.");
        }
        finally
        {
            IsLocating = false;
        }
    }

    private async Task RefreshCoreAsync(
        bool forceRefresh,
        bool isInitialLoad,
        CancellationToken cancellationToken)
    {
        try
        {
            IsLoading = true;
            ErrorMessage = null;
            var location = await locationStore.GetDefaultAsync(cancellationToken);
            if (location is null)
            {
                NeedsLocationSetup = true;
                return;
            }

            NeedsLocationSetup = false;
            ShowLocationSettings = false;
            LocationSetupMessage = string.Empty;
            LocationName = location.DisplayName;
            LocationContext = location.IsDeviceLocation
                ? T("当前位置", "Current location")
                : string.Empty;
            LocationContextVisibility = location.IsDeviceLocation
                ? Visibility.Visible
                : Visibility.Collapsed;
            var cachedQuery = new WeatherQuery(
                location, languageService.WeatherApiLanguage, ForceRefresh: forceRefresh);
            var cached = await weatherFacade.GetCachedWeatherAsync(cachedQuery, cancellationToken);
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

            location = await RefreshDeviceLocationAsync(location, cancellationToken);
            var query = new WeatherQuery(
                location, languageService.WeatherApiLanguage, ForceRefresh: forceRefresh);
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
                ? T("天气暂时无法更新，当前显示上次保存的数据。",
                    "Weather could not be updated. Showing the last saved data.")
                : null;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            ErrorMessage = T("天气暂时无法更新，请稍后重试。",
                "Weather could not be updated. Please try again later.");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task<WeatherLocation> RefreshDeviceLocationAsync(
        WeatherLocation location,
        CancellationToken cancellationToken)
    {
        if (!location.IsDeviceLocation)
        {
            return location;
        }

        try
        {
            var result = await deviceLocationService.GetCurrentLocationAsync(cancellationToken);
            if (result.Status != DeviceLocationStatus.Success || result.Location is null)
            {
                return location;
            }

            var detectedLocation = result.Location with
            {
                ProviderLocationId = null,
                IsDeviceLocation = true,
            };
            var refreshedLocation = await ResolveDeviceLocationNameAsync(
                detectedLocation, cancellationToken);
            await locationStore.SaveAndSetDefaultAsync(refreshedLocation, cancellationToken);
            return refreshedLocation;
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

    private async Task<WeatherLocation> ResolveDeviceLocationNameAsync(
        WeatherLocation location,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await reverseGeocodingService.ReverseGeocodeAsync(
                location.Latitude,
                location.Longitude,
                languageService.ReverseGeocodingLanguage,
                cancellationToken);
            if (result is null || string.IsNullOrWhiteSpace(result.DisplayName))
            {
                return location;
            }

            return location with
            {
                DisplayName = result.DisplayName,
            };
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
        NeedsLocationSetup = false;
        backgroundStateService.Publish(WeatherBackgroundState.FromSnapshot(snapshot));
        var temperatureUnit = preferencesService.Load().TemperatureUnit;
        LocationName = snapshot.Location.DisplayName;
        var isDeviceLocation = snapshot.Location.IsDeviceLocation;
        LocationContext = isDeviceLocation ? T("当前位置", "Current location") : string.Empty;
        LocationContextVisibility = isDeviceLocation
            ? Visibility.Visible
            : Visibility.Collapsed;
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
        UpdatedAt = T(
            $"更新于 {snapshot.Current.ObservedAt:HH:mm}",
            $"Updated at {snapshot.Current.ObservedAt:HH:mm}");
        ApplyWeatherAttribution(snapshot.ProviderId);
        ApplyWeatherDetails(snapshot.Current, temperatureUnit);
        ApplyAirQuality(snapshot.AirQuality);
        ApplyWeatherAlerts(snapshot.WeatherAlerts);

        var today = DateOnly.FromDateTime(snapshot.Current.ObservedAt.DateTime);
        var hourlyForecasts = snapshot.Hourly.Take(24).ToArray();
        var minimumHourlyTemperature = hourlyForecasts.Length == 0
            ? 0
            : hourlyForecasts.Min(item => item.TemperatureCelsius);
        var maximumHourlyTemperature = hourlyForecasts.Length == 0
            ? 0
            : hourlyForecasts.Max(item => item.TemperatureCelsius);
        var hourlyTemperatureRange = maximumHourlyTemperature - minimumHourlyTemperature;

        HourlyForecasts.Clear();
        foreach (var forecast in hourlyForecasts)
        {
            var chartPointY = hourlyTemperatureRange < 0.1
                ? 31.5
                : 39 - ((forecast.TemperatureCelsius - minimumHourlyTemperature) /
                    hourlyTemperatureRange * 15);
            HourlyForecasts.Add(new HourlyForecastItem(
                WeatherPresentation.GetHourLabel(forecast.ForecastTime),
                forecast.Description,
                TemperatureFormatter.Format(forecast.TemperatureCelsius, temperatureUnit),
                WeatherPresentation.GetIconSource(
                    forecast.Condition,
                    WeatherPresentation.IsDaytime(forecast.ForecastTime)),
                forecast.Description,
                chartPointY));
        }

        var dailyForecasts = snapshot.Daily.ToArray();
        var minimumDailyTemperature = dailyForecasts.Length == 0
            ? 0
            : dailyForecasts.Min(item => item.MinimumTemperatureCelsius);
        var maximumDailyTemperature = dailyForecasts.Length == 0
            ? 0
            : dailyForecasts.Max(item => item.MaximumTemperatureCelsius);
        var dailyTemperatureRange = maximumDailyTemperature - minimumDailyTemperature;

        DailyForecasts.Clear();
        for (var index = 0; index < dailyForecasts.Length; index++)
        {
            var forecast = dailyForecasts[index];
            var maximumChartPointY = GetDailyChartPoint(forecast.MaximumTemperatureCelsius);
            var minimumChartPointY = GetDailyChartPoint(forecast.MinimumTemperatureCelsius);
            var (temperatureBarStart, temperatureBarSpan) = GetDailyTemperatureBar(
                forecast.MinimumTemperatureCelsius,
                forecast.MaximumTemperatureCelsius);
            var currentTemperaturePosition = dailyTemperatureRange < 0.1
                ? 0.5
                : Math.Clamp(
                    (snapshot.Current.TemperatureCelsius - minimumDailyTemperature) /
                    dailyTemperatureRange,
                    0,
                    1);
            DailyForecasts.Add(new DailyForecastItem(
                WeatherPresentation.GetDayLabel(
                    forecast.Date, today, languageService.WeatherApiLanguage),
                forecast.Date.ToString(
                    languageService.WeatherApiLanguage == "zh" ? "MM月dd日" : "MMM dd",
                    languageService.WeatherApiLanguage == "zh"
                        ? CultureInfo.GetCultureInfo("zh-CN")
                        : CultureInfo.GetCultureInfo("en-US")),
                forecast.Description,
                TemperatureFormatter.FormatRange(
                    forecast.MinimumTemperatureCelsius,
                    forecast.MaximumTemperatureCelsius,
                    temperatureUnit),
                TemperatureFormatter.Format(forecast.MinimumTemperatureCelsius, temperatureUnit),
                TemperatureFormatter.Format(forecast.MaximumTemperatureCelsius, temperatureUnit),
                WeatherPresentation.GetIconSource(forecast.Condition, isDaytime: true),
                forecast.Description,
                minimumChartPointY,
                maximumChartPointY,
                temperatureBarStart,
                temperatureBarSpan,
                GetTemperatureColor(forecast.MinimumTemperatureCelsius),
                GetTemperatureColor(forecast.MaximumTemperatureCelsius),
                currentTemperaturePosition,
                forecast.Date == today ? Visibility.Visible : Visibility.Collapsed,
                index == dailyForecasts.Length - 1
                    ? Visibility.Collapsed
                    : Visibility.Visible));
        }

        WeatherDataVersion++;

        double GetDailyChartPoint(double temperature) => dailyTemperatureRange < 0.1
            ? 41
            : 56 - ((temperature - minimumDailyTemperature) / dailyTemperatureRange * 30);

        (double Start, double Span) GetDailyTemperatureBar(double minimum, double maximum)
        {
            if (dailyTemperatureRange < 0.1)
            {
                return (0.25, 0.5);
            }

            var start = (minimum - minimumDailyTemperature) / dailyTemperatureRange;
            var span = (maximum - minimum) / dailyTemperatureRange;
            const double minimumVisibleSpan = 0.06;
            if (span < minimumVisibleSpan)
            {
                start = Math.Clamp(start - ((minimumVisibleSpan - span) / 2), 0, 1 - minimumVisibleSpan);
                span = minimumVisibleSpan;
            }

            return (start, span);
        }
    }

    private void ApplyWeatherAttribution(string providerId)
    {
        var attribution = WeatherProviderAttributionCatalog.GetRequired(providerId);
        WeatherAttributionText = T(
            $"天气数据：{attribution.ChineseName}",
            $"Weather data: {attribution.EnglishName}");
        WeatherAttributionUri = attribution.WebsiteUri;
        WeatherAttributionVisibility = Visibility.Visible;
    }

    private void ApplyWeatherDetails(
        CurrentWeather current,
        TemperatureUnit temperatureUnit)
    {
        WeatherDetails.Clear();
        WeatherDetails.Add(new WeatherDetailItem(
            T("体感", "Feels like"),
            TemperatureFormatter.Format(current.FeelsLikeCelsius, temperatureUnit),
            "\uE9CA"));
        WeatherDetails.Add(new WeatherDetailItem(
            T("湿度", "Humidity"),
            $"{current.HumidityPercent}%",
            "\uEB42"));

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
            windParts.Add(T($"{details.WindScale}级", $"Force {details.WindScale}"));
        }
        if (details.WindSpeedKilometersPerHour is double windSpeed)
        {
            windParts.Add($"{windSpeed:0.#} km/h");
        }
        if (windParts.Count > 0)
        {
            WeatherDetails.Add(new WeatherDetailItem(
                T("风", "Wind"),
                string.Join(" · ", windParts),
                "\uEBE6"));
        }

        AddMetric(T("降水量", "Precipitation"), details.PrecipitationMillimeters, "mm", "\uE753");
        AddMetric(T("气压", "Pressure"), details.PressureHectopascals, "hPa", "\uEC4A");
        AddMetric(T("能见度", "Visibility"), details.VisibilityKilometers, "km", "\uE890");

        WeatherDetailsVisibility = WeatherDetails.Count > 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        void AddMetric(string label, double? value, string unit, string iconGlyph)
        {
            if (value is double metric)
            {
                WeatherDetails.Add(new WeatherDetailItem(
                    label,
                    $"{metric:0.#} {unit}",
                    iconGlyph));
            }
        }
    }

    private void ApplyAirQuality(AirQuality? airQuality)
    {
        if (airQuality is null)
        {
            AirQualityVisibility = Visibility.Collapsed;
            AirQualityAqi = "--";
            AirQualityCategory = T("暂时无法获取空气质量", "Air quality is unavailable");
            AirQualityPrimaryPollutant = T("首要污染物：无", "Primary pollutant: None");
            AirQualityAdvice = string.Empty;
            Pm25Concentration = "--";
            Pm10Concentration = "--";
            AirQualityAttributions.Clear();
            return;
        }

        AirQualityVisibility = Visibility.Visible;
        AirQualityAqi = string.IsNullOrWhiteSpace(airQuality.Aqi) ? "--" : airQuality.Aqi;
        AirQualityCategory = string.IsNullOrWhiteSpace(airQuality.Category)
            ? T("空气质量", "Air quality")
            : airQuality.Category;
        AirQualityPrimaryPollutant = string.IsNullOrWhiteSpace(airQuality.PrimaryPollutant)
            ? T("首要污染物：无", "Primary pollutant: None")
            : T($"首要污染物：{airQuality.PrimaryPollutant}",
                $"Primary pollutant: {airQuality.PrimaryPollutant}");
        AirQualityAdvice = airQuality.HealthAdvice ?? string.Empty;
        var pollutants = airQuality.Pollutants ?? [];
        var attributionUrls = airQuality.AttributionUrls ?? [];
        Pm25Concentration = FormatPollutant(pollutants, "pm2p5");
        Pm10Concentration = FormatPollutant(pollutants, "pm10");
        AirQualityAttributions.Clear();
        if (attributionUrls.Count == 0)
        {
            AirQualityAttributions.Add(new AirQualityAttributionItem(
                T($"空气质量数据来源：{airQuality.AttributionName}",
                    $"Air quality data: {airQuality.AttributionName}"), null));
        }
        else
        {
            for (var index = 0; index < attributionUrls.Count; index++)
            {
                var attribution = attributionUrls[index];
                AirQualityAttributions.Add(new AirQualityAttributionItem(
                    index == 0
                        ? T($"空气质量数据来源：{airQuality.AttributionName}",
                            $"Air quality data: {airQuality.AttributionName}")
                        : T($"数据来源说明 {index + 1}", $"Data source {index + 1}"),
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
            AirQualityStatus.Stale => T("空气质量暂时无法更新，当前显示上次保存的数据。",
                "Air quality could not be updated. Showing the last saved data."),
            AirQualityStatus.Unavailable => T("空气质量暂时无法获取，请稍后重试。",
                "Air quality is unavailable. Please try again later."),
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
            WeatherAlerts.Add(new WeatherAlertItem(
                alert, weatherAlerts.Attributions, languageService.WeatherApiLanguage));
        }

        for (var index = 0; index < weatherAlerts.Attributions.Count; index++)
        {
            var attribution = weatherAlerts.Attributions[index];
            var isLink = Uri.TryCreate(attribution, UriKind.Absolute, out var attributionUri);
            WeatherAlertAttributions.Add(new WeatherAlertAttributionItem(
                isLink
                    ? T($"查看预警数据来源{(index == 0 ? string.Empty : $" {index + 1}")}",
                        $"View alert data source{(index == 0 ? string.Empty : $" {index + 1}")}")
                    : attribution,
                isLink ? attributionUri : null));
        }
    }

    private void ApplyWeatherAlertsStatus(WeatherAlertsStatus status)
    {
        WeatherAlertsMessage = status == WeatherAlertsStatus.Stale
            ? T("预警暂时无法更新，当前显示上次保存的信息。",
                "Alerts could not be updated. Showing the last saved information.")
            : string.Empty;
    }

    internal static string GetAlertSeverityText(
        WeatherAlertSeverity severity,
        string language = "zh") => (severity, language == "zh") switch
    {
        (WeatherAlertSeverity.Minor, true) => "一般预警",
        (WeatherAlertSeverity.Moderate, true) => "较重预警",
        (WeatherAlertSeverity.Severe, true) => "严重预警",
        (WeatherAlertSeverity.Extreme, true) => "特别严重预警",
        (WeatherAlertSeverity.Minor, false) => "Minor alert",
        (WeatherAlertSeverity.Moderate, false) => "Moderate alert",
        (WeatherAlertSeverity.Severe, false) => "Severe alert",
        (WeatherAlertSeverity.Extreme, false) => "Extreme alert",
        _ => language == "zh" ? "天气预警" : "Weather alert",
    };

    private string T(string simplifiedChinese, string english) =>
        languageService.Localize(simplifiedChinese, english);

    private static string FormatPollutant(IReadOnlyList<AirPollutant> pollutants, string code)
    {
        var pollutant = pollutants.FirstOrDefault(item =>
            string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase));
        return pollutant is null
            ? "--"
            : $"{pollutant.Concentration:0.#} {pollutant.Unit.Replace("m3", "m³", StringComparison.OrdinalIgnoreCase)}";
    }

    private static Color GetTemperatureColor(double temperature)
    {
        if (temperature <= TemperatureColorStops[0].Temperature)
        {
            return TemperatureColorStops[0].Color;
        }

        for (var index = 1; index < TemperatureColorStops.Length; index++)
        {
            var upper = TemperatureColorStops[index];
            if (temperature > upper.Temperature)
            {
                continue;
            }

            var lower = TemperatureColorStops[index - 1];
            var progress = (temperature - lower.Temperature) /
                (upper.Temperature - lower.Temperature);
            return Color.FromArgb(
                255,
                Interpolate(lower.Color.R, upper.Color.R, progress),
                Interpolate(lower.Color.G, upper.Color.G, progress),
                Interpolate(lower.Color.B, upper.Color.B, progress));
        }

        return TemperatureColorStops[^1].Color;

        static byte Interpolate(byte start, byte end, double progress) =>
            (byte)Math.Round(start + ((end - start) * progress));
    }
}

public sealed record HourlyForecastItem(
    string Time,
    string Description,
    string Temperature,
    Uri IconSource,
    string IconDescription,
    double ChartPointY)
{
    public double TemperatureLabelOffset => ChartPointY - 22;

    public double ChartNodeOffset => ChartPointY - 3;
}

public sealed record WeatherDetailItem(string Label, string Value, string IconGlyph);

public sealed record AirQualityAttributionItem(string Text, Uri? Uri)
{
    public Visibility LinkVisibility => Uri is null ? Visibility.Collapsed : Visibility.Visible;

    public Visibility TextVisibility => Uri is null ? Visibility.Visible : Visibility.Collapsed;
}

public sealed record WeatherAlertItem(
    WeatherAlert Alert,
    IReadOnlyList<string> Attributions,
    string Language = "zh")
{
    public string Headline => Alert.Headline;

    public string TypeText => GetResolvedKind() switch
    {
        WeatherAlertKind.Heat => T("高温", "Heat"),
        WeatherAlertKind.HeavyRain => T("暴雨", "Heavy rain"),
        WeatherAlertKind.Hail => T("冰雹", "Hail"),
        WeatherAlertKind.Thunderstorm => T("雷暴", "Thunderstorm"),
        WeatherAlertKind.Wind => T("大风", "Strong wind"),
        WeatherAlertKind.TropicalCyclone => T("台风", "Tropical cyclone"),
        WeatherAlertKind.ColdWave => T("寒潮", "Cold wave"),
        WeatherAlertKind.Snow => T("暴雪", "Heavy snow"),
        WeatherAlertKind.Fog => T("大雾", "Fog"),
        WeatherAlertKind.Haze => T("霾", "Haze"),
        WeatherAlertKind.Flood => T("洪水", "Flood"),
        WeatherAlertKind.Fire => T("火险", "Fire risk"),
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

    private string T(string simplifiedChinese, string english) =>
        string.Equals(Language, "zh", StringComparison.OrdinalIgnoreCase)
            ? simplifiedChinese
            : english;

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
    string MinimumTemperature,
    string MaximumTemperature,
    Uri IconSource,
    string IconDescription,
    double MinimumChartPointY,
    double MaximumChartPointY,
    double TemperatureBarStart,
    double TemperatureBarSpan,
    Color TemperatureBarMinimumColor,
    Color TemperatureBarMaximumColor,
    double CurrentTemperaturePosition,
    Visibility CurrentTemperatureMarkerVisibility,
    Visibility SeparatorVisibility)
{
    public GridLength TemperatureBarLeadingWidth =>
        new(TemperatureBarStart, GridUnitType.Star);

    public GridLength TemperatureBarRangeWidth =>
        new(TemperatureBarSpan, GridUnitType.Star);

    public GridLength TemperatureBarTrailingWidth =>
        new(Math.Max(0, 1 - TemperatureBarStart - TemperatureBarSpan), GridUnitType.Star);

    public LinearGradientBrush TemperatureBarBrush => new()
    {
        StartPoint = new(0, 0.5),
        EndPoint = new(1, 0.5),
        GradientStops =
        {
            new GradientStop { Color = TemperatureBarMinimumColor, Offset = 0 },
            new GradientStop { Color = TemperatureBarMaximumColor, Offset = 1 },
        },
    };

    public GridLength CurrentTemperatureLeadingWidth =>
        new(CurrentTemperaturePosition, GridUnitType.Star);

    public GridLength CurrentTemperatureTrailingWidth =>
        new(Math.Max(0, 1 - CurrentTemperaturePosition), GridUnitType.Star);

    public double MinimumLabelOffset => MinimumChartPointY + 4;

    public double MaximumLabelOffset => MaximumChartPointY - 22;

    public double MinimumNodeOffset => MinimumChartPointY - 3;

    public double MaximumNodeOffset => MaximumChartPointY - 3;
}
