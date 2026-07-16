using System.ComponentModel;
using ClearSky.Weather.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.UI.ViewManagement;

namespace ClearSky.Weather.Views;

public sealed partial class HomePage : Page
{
    private readonly bool _animationsEnabled;
    private bool _hasLoadedWeather;
    private bool _isPageLoaded;

    public HomePage()
    {
        ViewModel = App.Services.GetRequiredService<HomeViewModel>();
        InitializeComponent();
        _animationsEnabled = new UISettings().AnimationsEnabled;
        CurrentWeatherAnimation.Visibility = _animationsEnabled
            ? Visibility.Visible
            : Visibility.Collapsed;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public HomeViewModel ViewModel { get; }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isPageLoaded = true;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        if (!_hasLoadedWeather)
        {
            _hasLoadedWeather = true;
            await ViewModel.LoadAsync();
        }

        RestartCurrentWeatherAnimation();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isPageLoaded = false;
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        CurrentWeatherAnimation.Stop();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HomeViewModel.CurrentAnimationSource))
        {
            DispatcherQueue.TryEnqueue(RestartCurrentWeatherAnimation);
        }
    }

    private void RestartCurrentWeatherAnimation()
    {
        CurrentWeatherAnimation.Stop();
        if (_animationsEnabled && _isPageLoaded)
        {
            _ = CurrentWeatherAnimation.PlayAsync(0, 1, looped: true);
        }
    }

    private void OnWeatherAlertClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: WeatherAlertItem item })
        {
            Frame.Navigate(typeof(AlertDetailPage), item);
        }
    }
}
