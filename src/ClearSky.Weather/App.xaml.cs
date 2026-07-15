using ClearSky.Weather.Infrastructure;
using ClearSky.Weather.Infrastructure.Persistence;
using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Services;
using ClearSky.Weather.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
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
        _window.Activate();
    }
}
