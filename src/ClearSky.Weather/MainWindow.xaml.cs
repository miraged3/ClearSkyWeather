using Microsoft.UI.Xaml;
using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather;

public sealed partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    public void NavigateToWeatherAlert(WeatherAlertDetails details) =>
        Shell.NavigateToWeatherAlert(details);
}
