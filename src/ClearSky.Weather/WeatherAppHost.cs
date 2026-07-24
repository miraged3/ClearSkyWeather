using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Core.Localization;
using ClearSky.Weather.Infrastructure;
using ClearSky.Weather.Infrastructure.Persistence;
using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Services;
using ClearSky.Weather.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Windows.Storage;

namespace ClearSky.Weather;

internal static class WeatherAppHost
{
    public static IHost Create()
    {
        var databasePath = Path.Combine(ApplicationData.Current.LocalFolder.Path, "weather.db");
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });
        builder.Services.AddWeatherInfrastructure(builder.Configuration, databasePath);
        builder.Services.AddSingleton<IWeatherProviderSettingsService, WindowsWeatherProviderSettingsService>();
        builder.Services.AddSingleton<IWeatherAlertNotificationService, WindowsWeatherAlertNotificationService>();
        builder.Services.AddSingleton<IWeatherAlertBackgroundTaskService, WindowsWeatherAlertBackgroundTaskService>();
        builder.Services.AddSingleton<IDeviceLocationService, WindowsDeviceLocationService>();
        builder.Services.AddSingleton<IAppPreferencesService, WindowsAppPreferencesService>();
        builder.Services.AddSingleton<IAppLanguageService, WindowsAppLanguageService>();
        builder.Services.AddSingleton<IAppThemeService, WindowsAppThemeService>();
        builder.Services.AddSingleton<IWindowPlacementService, WindowsWindowPlacementService>();
        builder.Services.AddSingleton<IWeatherBackgroundStateService, WeatherBackgroundStateService>();
        builder.Services.AddSingleton<HomeViewModel>();
        builder.Services.AddTransient<CitiesViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        return builder.Build();
    }
}
