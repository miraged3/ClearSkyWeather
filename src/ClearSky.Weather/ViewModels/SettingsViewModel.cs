using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Infrastructure.Providers.QWeather;
using ClearSky.Weather.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClearSky.Weather.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IWeatherProviderSettingsService _settingsService;
    private readonly IWeatherAlertBackgroundTaskService _backgroundTaskService;
    private readonly QWeatherRuntimeSettings _runtimeDefaults;

    public SettingsViewModel(
        IWeatherProviderSettingsService settingsService,
        IWeatherAlertNotificationService alertNotificationService,
        IWeatherAlertBackgroundTaskService backgroundTaskService)
    {
        _settingsService = settingsService;
        _backgroundTaskService = backgroundTaskService;
        var settings = settingsService.Load();
        _runtimeDefaults = settings.QWeather;
        SelectedProviderIndex = string.Equals(settings.DefaultProviderId, "qweather", StringComparison.OrdinalIgnoreCase)
            ? 1
            : 0;
        BaseAddress = settings.QWeather.BaseAddress;
        ApiKey = settings.QWeather.ApiKey;
        WeatherAlertNotificationsEnabled = settings.WeatherAlertNotificationsEnabled;
        NotificationAvailabilityMessage = alertNotificationService.AvailabilityMessage;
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

    public bool IsQWeatherSelected => SelectedProviderIndex == 1;

    partial void OnSelectedProviderIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsQWeatherSelected));
        StatusMessage = string.Empty;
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
        BaseAddress = qWeatherSettings.BaseAddress;
        var backgroundMessage = await _backgroundTaskService.SynchronizeAsync(
            WeatherAlertNotificationsEnabled,
            cancellationToken);
        StatusMessage = string.IsNullOrEmpty(backgroundMessage)
            ? "设置已保存。"
            : backgroundMessage;
    }
}
