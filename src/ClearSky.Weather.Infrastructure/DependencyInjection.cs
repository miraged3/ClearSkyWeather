using System.Net;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Infrastructure.Geocoding;
using ClearSky.Weather.Infrastructure.Persistence;
using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Infrastructure.Providers.OpenMeteo;
using ClearSky.Weather.Infrastructure.Providers.QWeather;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClearSky.Weather.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddWeatherInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string databasePath)
    {
        services.AddSingleton(new WeatherDatabase(databasePath));
        services.AddSingleton<IWeatherLocationStore>(serviceProvider =>
            serviceProvider.GetRequiredService<WeatherDatabase>());
        services.AddSingleton<IWeatherSnapshotStore>(serviceProvider =>
            serviceProvider.GetRequiredService<WeatherDatabase>());
        services.AddSingleton<IAirQualityStore>(serviceProvider =>
            serviceProvider.GetRequiredService<WeatherDatabase>());
        services.AddSingleton<IWeatherAlertsStore>(serviceProvider =>
            serviceProvider.GetRequiredService<WeatherDatabase>());
        services.AddSingleton<IWeatherAlertNotificationStore>(serviceProvider =>
            serviceProvider.GetRequiredService<WeatherDatabase>());
        services.AddSingleton(TimeProvider.System);
        services.Configure<BigDataCloudOptions>(
            configuration.GetSection(BigDataCloudOptions.SectionName));
        services.AddHttpClient(BigDataCloudReverseGeocodingService.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            });
        services.AddSingleton<IReverseGeocodingService, BigDataCloudReverseGeocodingService>();
        services.Configure<OpenMeteoOptions>(configuration.GetSection(OpenMeteoOptions.SectionName));
        services.AddHttpClient(OpenMeteoProvider.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            });
        services.AddSingleton<OpenMeteoProvider>();
        services.AddSingleton<IWeatherProvider>(serviceProvider =>
            serviceProvider.GetRequiredService<OpenMeteoProvider>());
        services.Configure<QWeatherOptions>(configuration.GetSection(QWeatherOptions.SectionName));
        services.AddSingleton<IWeatherProviderSettingsService, ConfigurationWeatherProviderSettingsService>();
        services.AddHttpClient(QWeatherProvider.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            });
        services.AddSingleton<QWeatherProvider>();
        services.AddSingleton<IWeatherProvider>(serviceProvider =>
            serviceProvider.GetRequiredService<QWeatherProvider>());
        services.AddSingleton<IWeatherProviderRegistry, WeatherProviderRegistry>();
        services.AddSingleton<IWeatherAlertMonitor, WeatherAlertMonitor>();
        services.AddSingleton<IWeatherFacade>(serviceProvider => new WeatherFacade(
            serviceProvider.GetRequiredService<IWeatherProviderRegistry>(),
            serviceProvider.GetRequiredService<IWeatherProviderSettingsService>(),
            serviceProvider.GetRequiredService<IWeatherSnapshotStore>(),
            serviceProvider.GetRequiredService<IAirQualityStore>(),
            serviceProvider.GetRequiredService<IWeatherAlertsStore>(),
            serviceProvider.GetRequiredService<TimeProvider>()));
        return services;
    }
}
