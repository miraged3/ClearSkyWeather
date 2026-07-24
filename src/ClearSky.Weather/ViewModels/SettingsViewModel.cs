using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Infrastructure.Providers.QWeather;
using ClearSky.Weather.Services;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;

namespace ClearSky.Weather.ViewModels;

public partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly IWeatherProviderSettingsService _settingsService;
    private readonly IWeatherAlertBackgroundTaskService _backgroundTaskService;
    private readonly IAppPreferencesService _preferencesService;
    private readonly IAppThemeService _themeService;
    private readonly IAppLanguageService _languageService;
    private readonly HomeViewModel _homeViewModel;
    private readonly QWeatherRuntimeSettings _runtimeDefaults;
    private CancellationTokenSource? _providerSaveCancellation;
    private CancellationTokenSource? _weatherRefreshCancellation;
    private CancellationTokenSource? _notificationSyncCancellation;
    private bool _isInitialized;

    public SettingsViewModel(
        IWeatherProviderSettingsService settingsService,
        IWeatherAlertNotificationService alertNotificationService,
        IWeatherAlertBackgroundTaskService backgroundTaskService,
        IAppPreferencesService preferencesService,
        IAppThemeService themeService,
        IAppLanguageService languageService,
        HomeViewModel homeViewModel)
    {
        _settingsService = settingsService;
        _backgroundTaskService = backgroundTaskService;
        _preferencesService = preferencesService;
        _themeService = themeService;
        _languageService = languageService;
        _homeViewModel = homeViewModel;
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
        SelectedLanguageIndex = (int)preferences.Language;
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
    public partial int SelectedLanguageIndex { get; set; }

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

    partial void OnSelectedLanguageIndexChanged(int value)
    {
        var preferences = SavePreferences();
        if (!_isInitialized)
        {
            return;
        }

        _languageService.Apply(preferences.Language);
        try
        {
            var settings = _settingsService.Load();
            _settingsService.Save(settings with
            {
                QWeather = settings.QWeather with
                {
                    Language = _languageService.WeatherApiLanguage,
                },
            });
        }
        catch (Exception)
        {
            // The language preference remains saved even if provider settings cannot be updated.
        }

        StatusMessage = T(
            "语言已保存，天气数据正在刷新；重启应用后界面语言将完全更新。",
            "Language saved and weather data is refreshing. Restart the app to update the entire interface.");
        StartWeatherRefreshAfterProviderChange();
    }

    partial void OnRefreshOnStartupChanged(bool value) => SavePreferences();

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
            StatusMessage = T("暂时无法保存通知设置，请稍后重试。",
                "Notification settings could not be saved. Please try again later.");
            return;
        }

        _notificationSyncCancellation?.Cancel();
        _notificationSyncCancellation = new CancellationTokenSource();
        _ = SynchronizeNotificationsAsync(value, _notificationSyncCancellation.Token);
    }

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
            Language = SelectedLanguageIndex switch
            {
                (int)AppLanguagePreference.SimplifiedChinese =>
                    AppLanguagePreference.SimplifiedChinese,
                (int)AppLanguagePreference.English => AppLanguagePreference.English,
                _ => AppLanguagePreference.System,
            },
            RefreshOnStartup = RefreshOnStartup,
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
                var openMeteoProviderChanged = !string.Equals(
                    current.DefaultProviderId,
                    "open-meteo",
                    StringComparison.OrdinalIgnoreCase);
                _settingsService.Save(current with
                {
                    DefaultProviderId = "open-meteo",
                    QWeather = current.QWeather with { Enabled = false },
                    WeatherAlertNotificationsEnabled = WeatherAlertNotificationsEnabled,
                });
                ServiceStatusMessage = string.Empty;
                if (openMeteoProviderChanged)
                {
                    StartWeatherRefreshAfterProviderChange();
                }
                return;
            }

            if (!QWeatherHostNormalizer.TryNormalize(BaseAddress, out var normalizedAddress))
            {
                ServiceStatusMessage = T("服务地址无效，请检查后重试。",
                    "The service address is invalid. Check it and try again.");
                return;
            }

            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                ServiceStatusMessage = T("请输入访问密钥。", "Enter an API key.");
                return;
            }

            var qWeatherSettings = _runtimeDefaults with
            {
                Enabled = true,
                BaseAddress = normalizedAddress,
                ApiKey = ApiKey.Trim(),
                Language = _languageService.WeatherApiLanguage,
            };
            var qWeatherProviderChanged = !string.Equals(
                current.DefaultProviderId,
                "qweather",
                StringComparison.OrdinalIgnoreCase);
            _settingsService.Save(new WeatherProviderSettings(
                "qweather",
                qWeatherSettings,
                WeatherAlertNotificationsEnabled));
            ServiceStatusMessage = string.Empty;
            if (qWeatherProviderChanged)
            {
                StartWeatherRefreshAfterProviderChange();
            }
        }
        catch (Exception)
        {
            ServiceStatusMessage = T("暂时无法保存天气服务设置，请稍后重试。",
                "Weather service settings could not be saved. Please try again later.");
        }
    }

    private void StartWeatherRefreshAfterProviderChange()
    {
        _weatherRefreshCancellation?.Cancel();
        var cancellation = new CancellationTokenSource();
        _weatherRefreshCancellation = cancellation;
        _ = RefreshWeatherAfterProviderChangeAsync(cancellation);
    }

    private async Task RefreshWeatherAfterProviderChangeAsync(
        CancellationTokenSource cancellation)
    {
        try
        {
            await _homeViewModel.ForceRefreshAsync(cancellation.Token);
        }
        catch (Exception)
        {
            // HomeViewModel exposes refresh failures through its own error state.
        }
        finally
        {
            if (ReferenceEquals(_weatherRefreshCancellation, cancellation))
            {
                _weatherRefreshCancellation = null;
            }

            cancellation.Dispose();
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
                StatusMessage = T("通知设置已保存，但后台检查暂时无法更新。",
                    "Notification settings were saved, but background checks could not be updated.");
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

    private string T(string simplifiedChinese, string english) =>
        _languageService.Localize(simplifiedChinese, english);
}
