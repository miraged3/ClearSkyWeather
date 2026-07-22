using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Infrastructure.Providers.QWeather;
using ClearSky.Weather.Services;
using ClearSky.Weather.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;

namespace ClearSky.Weather.ViewModels;

public partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly IWeatherProviderSettingsService _settingsService;
    private readonly IWeatherAlertBackgroundTaskService _backgroundTaskService;
    private readonly IAppPreferencesService _preferencesService;
    private readonly IAppThemeService _themeService;
    private readonly QWeatherRuntimeSettings _runtimeDefaults;
    private CancellationTokenSource? _providerSaveCancellation;
    private CancellationTokenSource? _notificationSyncCancellation;
    private bool _isInitialized;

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
        _isInitialized = true;
    }

    [ObservableProperty]
    public partial int SelectedProviderIndex { get; set; }

    [ObservableProperty]
    public partial string BaseAddress { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ApiKey { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusMessageVisibility))]
    public partial string StatusMessage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ServiceStatusMessageVisibility))]
    public partial string ServiceStatusMessage { get; set; } = string.Empty;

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

    public Visibility StatusMessageVisibility =>
        string.IsNullOrWhiteSpace(StatusMessage)
            ? Visibility.Collapsed
            : Visibility.Visible;

    public Visibility ServiceStatusMessageVisibility =>
        string.IsNullOrWhiteSpace(ServiceStatusMessage)
            ? Visibility.Collapsed
            : Visibility.Visible;

    partial void OnSelectedProviderIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsQWeatherSelected));
        OnPropertyChanged(nameof(QWeatherSettingsVisibility));
        if (!_isInitialized)
        {
            return;
        }

        _providerSaveCancellation?.Cancel();
        SaveProviderSettings();
    }

    partial void OnBaseAddressChanged(string value) => ScheduleProviderSave();

    partial void OnApiKeyChanged(string value) => ScheduleProviderSave();

    partial void OnSelectedTemperatureUnitIndexChanged(int value) =>
        SavePreferences();

    partial void OnSelectedThemeIndexChanged(int value)
    {
        var preferences = SavePreferences();
        if (_isInitialized)
        {
            _themeService.Apply(preferences.Theme);
        }
    }

    partial void OnRefreshOnStartupChanged(bool value) => SavePreferences();

    partial void OnSelectedBackgroundModeIndexChanged(int value) =>
        SavePreferences();

    partial void OnSelectedWeatherRenderQualityIndexChanged(int value) =>
        SavePreferences();

    partial void OnWeatherAlertNotificationsEnabledChanged(bool value)
    {
        if (!_isInitialized)
        {
            return;
        }

        try
        {
            var settings = _settingsService.Load();
            _settingsService.Save(settings with
            {
                WeatherAlertNotificationsEnabled = value,
            });
        }
        catch (Exception)
        {
            StatusMessage = "暂时无法保存通知设置，请稍后重试。";
            return;
        }

        _notificationSyncCancellation?.Cancel();
        _notificationSyncCancellation = new CancellationTokenSource();
        _ = SynchronizeNotificationsAsync(value, _notificationSyncCancellation.Token);
    }

    public AppPreferences SaveBackgroundPreferences()
        => SavePreferences();

    private AppPreferences SavePreferences()
    {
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
        if (_isInitialized)
        {
            _preferencesService.Save(preferences);
        }

        return preferences;
    }

    private void ScheduleProviderSave()
    {
        if (!_isInitialized || !IsQWeatherSelected)
        {
            return;
        }

        _providerSaveCancellation?.Cancel();
        _providerSaveCancellation = new CancellationTokenSource();
        _ = SaveProviderSettingsAfterDelayAsync(_providerSaveCancellation.Token);
    }

    private async Task SaveProviderSettingsAfterDelayAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(600), cancellationToken);
            SaveProviderSettings();
        }
        catch (OperationCanceledException)
        {
            // A newer edit will perform the save.
        }
    }

    private void SaveProviderSettings()
    {
        try
        {
            var current = _settingsService.Load();
            if (!IsQWeatherSelected)
            {
                _settingsService.Save(current with
                {
                    DefaultProviderId = "mock",
                    QWeather = current.QWeather with { Enabled = false },
                    WeatherAlertNotificationsEnabled = WeatherAlertNotificationsEnabled,
                });
                ServiceStatusMessage = string.Empty;
                return;
            }

            if (!QWeatherHostNormalizer.TryNormalize(BaseAddress, out var normalizedAddress))
            {
                ServiceStatusMessage = "服务地址无效，请检查后重试。";
                return;
            }

            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                ServiceStatusMessage = "请输入访问密钥。";
                return;
            }

            var qWeatherSettings = _runtimeDefaults with
            {
                Enabled = true,
                BaseAddress = normalizedAddress,
                ApiKey = ApiKey.Trim(),
            };
            _settingsService.Save(new WeatherProviderSettings(
                "qweather",
                qWeatherSettings,
                WeatherAlertNotificationsEnabled));
            ServiceStatusMessage = string.Empty;
        }
        catch (Exception)
        {
            ServiceStatusMessage = "暂时无法保存天气服务设置，请稍后重试。";
        }
    }

    private async Task SynchronizeNotificationsAsync(
        bool enabled,
        CancellationToken cancellationToken)
    {
        try
        {
            var message = await _backgroundTaskService.SynchronizeAsync(
                enabled,
                cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                StatusMessage = message;
            }
        }
        catch (OperationCanceledException)
        {
            // A newer toggle state will perform the synchronization.
        }
        catch (Exception)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                StatusMessage = "通知设置已保存，但后台检查暂时无法更新。";
            }
        }
    }

    public void Dispose()
    {
        if (_isInitialized && IsQWeatherSelected)
        {
            SaveProviderSettings();
        }

        _providerSaveCancellation?.Cancel();
        _providerSaveCancellation?.Dispose();
        _providerSaveCancellation = null;
        _notificationSyncCancellation?.Cancel();
        _notificationSyncCancellation?.Dispose();
        _notificationSyncCancellation = null;
        GC.SuppressFinalize(this);
    }
}
