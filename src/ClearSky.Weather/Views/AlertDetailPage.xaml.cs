using ClearSky.Weather.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ClearSky.Weather.Views;

public sealed partial class AlertDetailPage : Page
{
    public AlertDetailPage()
    {
        ViewModel = new AlertDetailViewModel();
        InitializeComponent();
    }

    public AlertDetailViewModel ViewModel { get; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is WeatherAlertItem item)
        {
            ViewModel.Load(item);
        }
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        if (Frame.CanGoBack)
        {
            Frame.GoBack();
        }
    }
}
