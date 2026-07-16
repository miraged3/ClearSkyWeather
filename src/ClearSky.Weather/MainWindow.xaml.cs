using Microsoft.UI.Xaml;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ClearSky.Weather;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        App.Services.GetRequiredService<IWindowPlacementService>().Attach(this);
    }

    public void NavigateToWeatherAlert(WeatherAlertDetails details) =>
        Shell.NavigateToWeatherAlert(details);
}
