using System.ComponentModel;
using ClearSky.Weather.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI.ViewManagement;

namespace ClearSky.Weather.Views;

public sealed partial class HomePage : Page
{
    private const double HourlyForecastItemWidth = 60;
    private const double DailyForecastItemWidth = 40;

    private readonly bool _animationsEnabled;
    private bool _hasLoadedWeather;
    private bool _isPageLoaded;
    private bool _weatherUpdatedDuringLoad;
    private Storyboard? _weatherContentEntrance;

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

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isPageLoaded = true;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        UpdateHourlyTemperatureLine();
        UpdateDailyTemperatureLines();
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
        _weatherContentEntrance?.Stop();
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
            if (ViewModel.IsLoading)
            {
                _weatherUpdatedDuringLoad = true;
            }

            DispatcherQueue.TryEnqueue(() =>
            {
                UpdateHourlyTemperatureLine();
                UpdateDailyTemperatureLines();
            });
        }

        if (e.PropertyName == nameof(HomeViewModel.IsLoading))
        {
            var isLoading = ViewModel.IsLoading;
            if (isLoading)
            {
                _weatherUpdatedDuringLoad = false;
            }

            DispatcherQueue.TryEnqueue(() =>
            {
                UpdateRefreshIndicator();
                if (_isPageLoaded && !isLoading && _weatherUpdatedDuringLoad)
                {
                    _weatherUpdatedDuringLoad = false;
                    PlayWeatherContentEntrance();
                }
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
        AutomationProperties.SetName(RefreshButton, isLoading ? "正在刷新天气" : "刷新天气");
    }

    private void PlayWeatherContentEntrance()
    {
        if (!_animationsEnabled)
        {
            WeatherContent.Opacity = 1;
            WeatherContentTranslation.Y = 0;
            return;
        }

        _weatherContentEntrance?.Stop();
        WeatherContent.Opacity = 0;
        WeatherContentTranslation.Y = 14;

        var fade = new DoubleAnimation
        {
            To = 1,
            Duration = new Duration(TimeSpan.FromMilliseconds(320)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        Storyboard.SetTarget(fade, WeatherContent);
        Storyboard.SetTargetProperty(fade, nameof(WeatherContent.Opacity));

        var slide = new DoubleAnimation
        {
            To = 0,
            Duration = new Duration(TimeSpan.FromMilliseconds(420)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            EnableDependentAnimation = true,
        };
        Storyboard.SetTarget(slide, WeatherContentTranslation);
        Storyboard.SetTargetProperty(slide, nameof(WeatherContentTranslation.Y));

        _weatherContentEntrance = new Storyboard();
        _weatherContentEntrance.Children.Add(fade);
        _weatherContentEntrance.Children.Add(slide);
        _weatherContentEntrance.Completed += (_, _) =>
        {
            _weatherContentEntrance?.Stop();
            WeatherContent.Opacity = 1;
            WeatherContentTranslation.Y = 0;
            _weatherContentEntrance = null;
        };
        _weatherContentEntrance.Begin();
    }

    private void RestartCurrentWeatherAnimation()
    {
        CurrentWeatherAnimation.Stop();
        if (_animationsEnabled &&
            _isPageLoaded &&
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
            _animationsEnabled && CurrentWeatherAnimation.IsAnimatedVisualLoaded;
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
}
