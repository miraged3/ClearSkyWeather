using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Persistence;
using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.AppNotifications;
using System.Runtime.InteropServices;

namespace ClearSky.Weather;

public partial class App : Application
{
    private readonly IHost _host;
    private Window? _window;

    public App()
    {
        WindowsAppLanguageService.ApplyPrimaryLanguageOverride(
            new WindowsAppPreferencesService().Load().Language);
        InitializeComponent();
        _host = WeatherAppHost.Create();
    }

    public static IServiceProvider Services => ((App)Current)._host.Services;

    internal MainWindow? MainWindow => _window as MainWindow;

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        await _host.StartAsync();
        await Services.GetRequiredService<WeatherDatabase>().InitializeAsync();
        try
        {
            var notificationsEnabled = Services
                .GetRequiredService<IWeatherProviderSettingsService>()
                .Load()
                .WeatherAlertNotificationsEnabled;
            await Services.GetRequiredService<IWeatherAlertBackgroundTaskService>()
                .SynchronizeAsync(notificationsEnabled);
        }
        catch (Exception)
        {
            // Background task registration must not prevent the app from opening.
        }

        _window = new MainWindow();
        Services.GetRequiredService<IAppThemeService>().Apply(
            Services.GetRequiredService<IAppPreferencesService>().Load().Theme);

        try
        {
            var notificationManager = AppNotificationManager.Default;
            if (AppNotificationManager.IsSupported())
            {
                notificationManager.NotificationInvoked += OnNotificationInvoked;
                notificationManager.Register();
                var activatedArgs = AppInstance.GetCurrent().GetActivatedEventArgs();
                if (activatedArgs.Kind == ExtendedActivationKind.AppNotification &&
                    activatedArgs.Data is AppNotificationActivatedEventArgs notificationArgs)
                {
                    await HandleNotificationAsync(
                        GetArgument(notificationArgs, "action"),
                        GetArgument(notificationArgs, "providerId"),
                        GetArgument(notificationArgs, "alertId"));
                    return;
                }
            }
        }
        catch (COMException)
        {
        }

        _window.Activate();
    }

    private void OnNotificationInvoked(
        AppNotificationManager sender,
        AppNotificationActivatedEventArgs args)
    {
        _ = HandleNotificationAsync(
            GetArgument(args, "action"),
            GetArgument(args, "providerId"),
            GetArgument(args, "alertId"));
    }

    private async Task HandleNotificationAsync(
        string? action,
        string? providerId,
        string? alertId)
    {
        WeatherAlertDetails? details = null;
        if (string.Equals(action, "weatherAlert", StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(providerId) &&
            !string.IsNullOrWhiteSpace(alertId))
        {
            try
            {
                details = await Services.GetRequiredService<IWeatherAlertsStore>()
                    .FindWeatherAlertAsync(providerId, alertId);
            }
            catch (Exception)
            {
            }
        }

        _window?.DispatcherQueue.TryEnqueue(() =>
        {
            _window.Activate();
            if (details is not null && _window is MainWindow mainWindow)
            {
                mainWindow.NavigateToWeatherAlert(details);
            }
        });
    }

    private static string? GetArgument(
        AppNotificationActivatedEventArgs args,
        string key) =>
        args.Arguments.TryGetValue(key, out var value) ? value : null;

    internal void ApplyTheme(AppThemePreference preference)
    {
        if (_window?.Content is not FrameworkElement root)
        {
            return;
        }

        root.RequestedTheme = preference switch
        {
            AppThemePreference.Light => ElementTheme.Light,
            AppThemePreference.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };
        MainWindow?.ApplyThemePalette();
    }

}
