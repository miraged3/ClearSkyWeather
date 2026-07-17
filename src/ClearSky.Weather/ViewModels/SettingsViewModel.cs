using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Infrastructure.Providers.QWeather;
using ClearSky.Weather.Services;
using ClearSky.Weather.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;

namespace ClearSky.Weather.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IWeatherProviderSettingsService _settingsService;
    private readonly IWeatherAlertBackgroundTaskService _backgroundTaskService;
    private readonly IAppPreferencesService _preferencesService;
    private readonly IAppThemeService _themeService;
    private readonly QWeatherRuntimeSettings _runtimeDefaults;

    public SettingsViewModel(
        IWeatherProviderSettingsService settingsService,
        IWeatherAlertNotificationService alertNotificationService,
        IWeatherAlertBackgroundTaskService backgroundTaskService,
        IAppPreferencesService preferencesService,
        IAppThemeService themeService)
    {
        _settingsService = settingsService;
        _backgroundTaskService = backgroundTaskService;
        _preferencesService = preferencesService;
        _themeService = themeService;
        var settings = settingsService.Load();
        _runtimeDefaults = settings.QWeather;
        SelectedProviderIndex = string.Equals(settings.DefaultProviderId, "qweather", StringComparison.OrdinalIgnoreCase)
            ? 1
            : 0;
        BaseAddress = settings.QWeather.BaseAddress;
        ApiKey = settings.QWeather.ApiKey;
        WeatherAlertNotificationsEnabled = settings.WeatherAlertNotificationsEnabled;
        NotificationAvailabilityMessage = alertNotificationService.AvailabilityMessage;
        var preferences = preferencesService.Load();
        SelectedTemperatureUnitIndex = (int)preferences.TemperatureUnit;
        SelectedThemeIndex = (int)preferences.Theme;
        SelectedBackgroundModeIndex = (int)BackgroundMode.Wallpaper;
        SelectedWeatherRenderQualityIndex = (int)preferences.WeatherRenderQuality;
        RefreshOnStartup = preferences.RefreshOnStartup;
    }

    [ObservableProperty]
    public partial int SelectedProviderIndex { get; set; }

    [ObservableProperty]
    public partial string BaseAddress { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ApiKey { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool WeatherAlertNotificationsEnabled { get; set; }

    [ObservableProperty]
    public partial string NotificationAvailabilityMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int SelectedTemperatureUnitIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedThemeIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedBackgroundModeIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedWeatherRenderQualityIndex { get; set; }

    [ObservableProperty]
    public partial bool RefreshOnStartup { get; set; }

    public bool IsQWeatherSelected => SelectedProviderIndex == 1;

    public Visibility QWeatherSettingsVisibility =>
        IsQWeatherSelected ? Visibility.Visible : Visibility.Collapsed;

    public bool AreNotificationsAvailable =>
        string.IsNullOrEmpty(NotificationAvailabilityMessage);

    public Visibility NotificationAvailabilityVisibility =>
        AreNotificationsAvailable ? Visibility.Collapsed : Visibility.Visible;

    partial void OnSelectedProviderIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsQWeatherSelected));
        OnPropertyChanged(nameof(QWeatherSettingsVisibility));
        StatusMessage = string.Empty;
    }

    public AppPreferences SaveBackgroundPreferences()
    {
        var preferences = _preferencesService.Load() with
        {
            BackgroundMode = BackgroundMode.Wallpaper,
            WeatherRenderQuality = SelectedWeatherRenderQualityIndex switch
            {
                (int)WeatherRenderQuality.Low => WeatherRenderQuality.Low,
                (int)WeatherRenderQuality.High => WeatherRenderQuality.High,
                _ => WeatherRenderQuality.Auto,
            },
        };
        _preferencesService.Save(preferences);
        return preferences;
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        var isQWeather = IsQWeatherSelected;
        var normalizedAddress = BaseAddress.Trim();
        if (isQWeather && !QWeatherHostNormalizer.TryNormalize(BaseAddress, out normalizedAddress))
        {
            StatusMessage = "请输入有效的服务地址。";
            return;
        }

        if (isQWeather && string.IsNullOrWhiteSpace(ApiKey))
        {
            StatusMessage = "请输入访问密钥。";
            return;
        }

        var qWeatherSettings = _runtimeDefaults with
        {
            Enabled = isQWeather,
            BaseAddress = isQWeather ? normalizedAddress : BaseAddress.Trim(),
            ApiKey = ApiKey.Trim(),
        };
        _settingsService.Save(new WeatherProviderSettings(
            isQWeather ? "qweather" : "mock",
            qWeatherSettings,
            WeatherAlertNotificationsEnabled));
        var preferences = _preferencesService.Load() with
        {
            TemperatureUnit = SelectedTemperatureUnitIndex == (int)TemperatureUnit.Fahrenheit
                ? TemperatureUnit.Fahrenheit
                : TemperatureUnit.Celsius,
            Theme = SelectedThemeIndex switch
            {
                (int)AppThemePreference.Light => AppThemePreference.Light,
                (int)AppThemePreference.Dark => AppThemePreference.Dark,
                _ => AppThemePreference.System,
            },
            RefreshOnStartup = RefreshOnStartup,
            BackgroundMode = BackgroundMode.Wallpaper,
            WeatherRenderQuality = SelectedWeatherRenderQualityIndex switch
            {
                (int)WeatherRenderQuality.Low => WeatherRenderQuality.Low,
                (int)WeatherRenderQuality.High => WeatherRenderQuality.High,
                _ => WeatherRenderQuality.Auto,
            },
        };
        _preferencesService.Save(preferences);
        _themeService.Apply(preferences.Theme);
        BaseAddress = qWeatherSettings.BaseAddress;
        var backgroundMessage = await _backgroundTaskService.SynchronizeAsync(
            WeatherAlertNotificationsEnabled,
            cancellationToken);
        StatusMessage = string.IsNullOrEmpty(backgroundMessage)
            ? "设置已保存。"
            : backgroundMessage;
    }
}
