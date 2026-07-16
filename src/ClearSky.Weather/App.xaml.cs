using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure;
using ClearSky.Weather.Infrastructure.Persistence;
using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Services;
using ClearSky.Weather.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.AppNotifications;
using System.Runtime.InteropServices;
using Windows.Storage;

namespace ClearSky.Weather;

public partial class App : Application
{
    private readonly IHost _host;
    private Window? _window;

    public App()
    {
        InitializeComponent();
        var databasePath = Path.Combine(ApplicationData.Current.LocalFolder.Path, "weather.db");
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });
        builder.Services.AddWeatherInfrastructure(builder.Configuration, databasePath);
        builder.Services.AddSingleton<IWeatherProviderSettingsService, WindowsWeatherProviderSettingsService>();
        builder.Services.AddSingleton<IWeatherAlertNotificationService, WindowsWeatherAlertNotificationService>();
        builder.Services.AddTransient<HomeViewModel>();
        builder.Services.AddTransient<CitiesViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        _host = builder.Build();
    }

    public static IServiceProvider Services => ((App)Current)._host.Services;

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        await _host.StartAsync();
        await Services.GetRequiredService<WeatherDatabase>().InitializeAsync();
        _window = new MainWindow();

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
}
