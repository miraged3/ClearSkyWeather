using System.ComponentModel;
using ClearSky.Weather.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Windows.Foundation;
using Windows.System;
using Windows.UI.ViewManagement;

namespace ClearSky.Weather.Views;

public sealed partial class HomePage : Page
{
    private const double HourlyForecastItemWidth = 60;
    private const double DailyForecastItemWidth = 40;

    private readonly bool _animationsEnabled;
    private bool _hasLoadedWeather;
    private bool _isPageLoaded;
    private bool _refreshWeatherOnLoad;

    public HomePage()
    {
        ViewModel = App.Services.GetRequiredService<HomeViewModel>();
        InitializeComponent();
        SetDailyView(ViewModel.IsDailyForecastChartView, persist: false);
        _animationsEnabled = new UISettings().AnimationsEnabled;
        CurrentWeatherAnimation.Visibility = _animationsEnabled
            ? Visibility.Visible
            : Visibility.Collapsed;
        UpdateCurrentWeatherIconLayers();
        CurrentWeatherAnimation.RegisterPropertyChangedCallback(
            AnimatedVisualPlayer.IsAnimatedVisualLoadedProperty,
            OnCurrentWeatherAnimationLoadedChanged);
        UpdateRefreshIndicator();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public HomeViewModel ViewModel { get; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _refreshWeatherOnLoad = Equals(e.Parameter, HomeNavigationMode.RefreshWeather);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isPageLoaded = true;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        UpdateHourlyTemperatureLine();
        UpdateDailyTemperatureLines();
        var shouldLoadWeather = !_hasLoadedWeather || _refreshWeatherOnLoad;
        _refreshWeatherOnLoad = false;
        if (shouldLoadWeather)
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
        WeatherContent.Opacity = 1;
        WeatherContentTranslation.Y = 0;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HomeViewModel.CurrentAnimationSource))
        {
            DispatcherQueue.TryEnqueue(RestartCurrentWeatherAnimation);
        }

        if (e.PropertyName == nameof(HomeViewModel.WeatherDataVersion))
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                UpdateHourlyTemperatureLine();
                UpdateDailyTemperatureLines();
            });
        }

        if (e.PropertyName == nameof(HomeViewModel.IsLoading))
        {
            DispatcherQueue.TryEnqueue(UpdateRefreshIndicator);
        }

        if (e.PropertyName == nameof(HomeViewModel.NeedsLocationSetup))
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                UpdateCurrentWeatherIconLayers();
                RestartCurrentWeatherAnimation();
            });
        }
    }

    private void UpdateHourlyTemperatureLine()
    {
        HourlyTemperatureLine.Points.Clear();
        HourlyChartLayout.Width = ViewModel.HourlyForecasts.Count * HourlyForecastItemWidth;

        for (var index = 0; index < ViewModel.HourlyForecasts.Count; index++)
        {
            var item = ViewModel.HourlyForecasts[index];
            HourlyTemperatureLine.Points.Add(new Point(
                (index + 0.5) * HourlyForecastItemWidth,
                item.ChartPointY));
        }
    }

    private void OnDailyListViewClick(object sender, RoutedEventArgs e) =>
        SetDailyView(showChart: false, persist: true);

    private void OnDailyChartViewClick(object sender, RoutedEventArgs e) =>
        SetDailyView(showChart: true, persist: true);

    private void SetDailyView(bool showChart, bool persist)
    {
        DailyListView.Visibility = showChart ? Visibility.Collapsed : Visibility.Visible;
        DailyChartView.Visibility = showChart ? Visibility.Visible : Visibility.Collapsed;
        DailyListModeLabel.Opacity = showChart ? 0.52 : 1;
        DailyChartModeLabel.Opacity = showChart ? 1 : 0.52;
        DailyListModeIndicator.Visibility = showChart ? Visibility.Collapsed : Visibility.Visible;
        DailyChartModeIndicator.Visibility = showChart ? Visibility.Visible : Visibility.Collapsed;

        if (persist)
        {
            ViewModel.SaveDailyForecastView(showChart);
        }

        if (showChart)
        {
            DispatcherQueue.TryEnqueue(UpdateDailyTemperatureLines);
        }
    }

    private void OnDailyChartSizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateDailyTemperatureLines();

    private void OnDailyChartElementPrepared(
        ItemsRepeater sender,
        ItemsRepeaterElementPreparedEventArgs args)
    {
        var count = ViewModel.DailyForecasts.Count;
        if (args.Element is not FrameworkElement element)
        {
            return;
        }

        if (count > 0 && DailyChartView.ActualWidth > 0)
        {
            element.Width = GetDailyChartItemWidth(count);
        }
    }

    private void UpdateDailyTemperatureLines()
    {
        DailyMaximumTemperatureLine.Points.Clear();
        DailyMinimumTemperatureLine.Points.Clear();

        var count = ViewModel.DailyForecasts.Count;
        if (count == 0 || DailyChartView.ActualWidth <= 0)
        {
            return;
        }

        var itemWidth = GetDailyChartItemWidth(count);
        var spacing = count > 1
            ? Math.Max(0, (DailyChartView.ActualWidth - (itemWidth * count)) / (count - 1))
            : 0;
        if (DailyChartItems.Layout is StackLayout stackLayout)
        {
            stackLayout.Spacing = spacing;
        }

        for (var index = 0; index < count; index++)
        {
            if (DailyChartItems.TryGetElement(index) is FrameworkElement element)
            {
                element.Width = itemWidth;
            }

            var item = ViewModel.DailyForecasts[index];
            var x = (itemWidth / 2) + (index * (itemWidth + spacing));
            DailyMaximumTemperatureLine.Points.Add(new Point(x, item.MaximumChartPointY));
            DailyMinimumTemperatureLine.Points.Add(new Point(x, item.MinimumChartPointY));
        }
    }

    private static double GetDailyChartItemWidth(int count) =>
        count == 0 ? 0 : DailyForecastItemWidth;

    private void UpdateRefreshIndicator()
    {
        var isLoading = ViewModel.IsLoading;
        RefreshIcon.Visibility = isLoading ? Visibility.Collapsed : Visibility.Visible;
        RefreshProgressRing.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
        var languageService = App.Services.GetRequiredService<ClearSky.Weather.Core.Localization.IAppLanguageService>();
        AutomationProperties.SetName(
            RefreshButton,
            isLoading
                ? languageService.Localize("正在刷新天气", "Refreshing weather")
                : languageService.Localize("刷新天气", "Refresh weather"));
    }

    private void RestartCurrentWeatherAnimation()
    {
        CurrentWeatherAnimation.Stop();
        if (_animationsEnabled &&
            _isPageLoaded &&
            !ViewModel.NeedsLocationSetup &&
            CurrentWeatherIcon.Visibility == Visibility.Visible &&
            CurrentWeatherAnimation.IsAnimatedVisualLoaded)
        {
            _ = CurrentWeatherAnimation.PlayAsync(0, 1, looped: true);
        }
    }

    private void OnCurrentWeatherAnimationLoadedChanged(
        DependencyObject sender,
        DependencyProperty property)
    {
        UpdateCurrentWeatherIconLayers();
        if (CurrentWeatherAnimation.IsAnimatedVisualLoaded)
        {
            RestartCurrentWeatherAnimation();
        }
    }

    private void UpdateCurrentWeatherIconLayers()
    {
        var animationReady =
            CurrentWeatherIcon.Visibility == Visibility.Visible &&
            _animationsEnabled &&
            CurrentWeatherAnimation.IsAnimatedVisualLoaded;
        CurrentWeatherAnimation.Opacity = animationReady ? 1 : 0;
        CurrentWeatherStaticIcon.Visibility = animationReady
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void OnWeatherAlertClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: WeatherAlertItem item })
        {
            Frame.Navigate(typeof(AlertDetailPage), item);
        }
    }

    private void OnSearchCityClick(object sender, RoutedEventArgs e) =>
        Frame.Navigate(typeof(CitiesPage), CitiesNavigationMode.FocusSearch);

    private async void OnLocationSettingsClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!await Launcher.LaunchUriAsync(new Uri("ms-settings:privacy-location")))
            {
                SetLocationSettingsError();
            }
        }
        catch (Exception)
        {
            SetLocationSettingsError();
        }
    }

    private void SetLocationSettingsError()
    {
        var languageService = App.Services.GetRequiredService<
            ClearSky.Weather.Core.Localization.IAppLanguageService>();
        ViewModel.LocationSetupMessage = languageService.Localize(
            "无法打开 Windows 位置设置。",
            "Windows location settings could not be opened.");
    }
}

internal enum HomeNavigationMode
{
    Default,
    RefreshWeather,
}

internal enum CitiesNavigationMode
{
    Default,
    FocusSearch,
}
