using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Localization;
using ClearSky.Weather.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Windows.UI.ViewManagement;

namespace ClearSky.Weather.Views;

public sealed partial class ShellPage : Page
{
    private WeatherAlertItem? _pendingWeatherAlert;
    private readonly bool _animationsEnabled;
    private bool _isReady;
    private Storyboard? _paneAcrylicTransition;
    private Border? _paneAcrylicSurface;

    public ShellPage()
    {
        InitializeComponent();
        _animationsEnabled = new UISettings().AnimationsEnabled;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        _isReady = true;
        InitializePaneAcrylicSurface();
        SetPaneAcrylicOpacity(RootNavigation.IsPaneOpen ? 1 : 0);
        if (_pendingWeatherAlert is not null)
        {
            ContentFrame.Navigate(typeof(AlertDetailPage), _pendingWeatherAlert);
            _pendingWeatherAlert = null;
            return;
        }

        RootNavigation.SelectedItem = RootNavigation.MenuItems[0];
        Navigate("home");
    }

    private AcrylicBrush PaneAcrylicBrush =>
        (AcrylicBrush)Resources["NavigationPaneAcrylicBrush"];

    private void OnPaneOpening(NavigationView sender, object args)
    {
        if (sender.DisplayMode == NavigationViewDisplayMode.Minimal)
        {
            CompletePaneAcrylicTransition(targetOpacity: 1);
            return;
        }

        AnimatePaneAcrylic(targetOpacity: 1);
    }

    private void OnPaneOpened(NavigationView sender, object args)
    {
        if (sender.DisplayMode == NavigationViewDisplayMode.Minimal)
        {
            CompletePaneAcrylicTransition(targetOpacity: 1);
            return;
        }

        CompletePaneAcrylicTransition(targetOpacity: 1);
    }

    private void OnPaneClosing(
        NavigationView sender,
        NavigationViewPaneClosingEventArgs args)
    {
        if (sender.DisplayMode == NavigationViewDisplayMode.Minimal)
        {
            CompletePaneAcrylicTransition(targetOpacity: 0);
            return;
        }

        AnimatePaneAcrylic(targetOpacity: 0);
    }

    private void OnPaneClosed(NavigationView sender, object args) =>
        CompletePaneAcrylicTransition(targetOpacity: 0);

    private void AnimatePaneAcrylic(double targetOpacity)
    {
        if (!_animationsEnabled)
        {
            SetPaneAcrylicOpacity(targetOpacity);
            return;
        }

        var currentOpacity = GetPaneAcrylicOpacity();
        _paneAcrylicTransition?.Stop();
        SetPaneAcrylicOpacity(currentOpacity);
        if (Math.Abs(currentOpacity - targetOpacity) < 0.001)
        {
            _paneAcrylicTransition = null;
            return;
        }

        var fade = new DoubleAnimation
        {
            From = currentOpacity,
            To = targetOpacity,
            Duration = new Duration(TimeSpan.FromMilliseconds(120)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            EnableDependentAnimation = true,
        };
        Storyboard.SetTarget(
            fade,
            (DependencyObject?)_paneAcrylicSurface ?? PaneAcrylicBrush);
        Storyboard.SetTargetProperty(fade, nameof(UIElement.Opacity));

        var storyboard = new Storyboard();
        storyboard.Children.Add(fade);
        storyboard.Completed += (_, _) =>
        {
            if (!ReferenceEquals(_paneAcrylicTransition, storyboard))
            {
                return;
            }

            storyboard.Stop();
            SetPaneAcrylicOpacity(targetOpacity);
            _paneAcrylicTransition = null;
        };
        _paneAcrylicTransition = storyboard;
        storyboard.Begin();
    }

    private void CompletePaneAcrylicTransition(double targetOpacity)
    {
        var transition = _paneAcrylicTransition;
        _paneAcrylicTransition = null;
        transition?.Stop();
        SetPaneAcrylicOpacity(targetOpacity);
    }

    private void InitializePaneAcrylicSurface()
    {
        RootNavigation.ApplyTemplate();
        var splitView = FindDescendant<SplitView>(RootNavigation);
        if (splitView is null)
        {
            return;
        }

        splitView.ApplyTemplate();
        splitView.BorderThickness = new Thickness(0);
        if (FindDescendantByName(RootNavigation, "ShadowCaster") is UIElement shadowCaster)
        {
            shadowCaster.Visibility = Visibility.Collapsed;
            shadowCaster.Opacity = 0;
        }

        if (FindDescendantByName(splitView, "PaneRoot") is not Panel paneRoot ||
            VisualTreeHelper.GetParent(paneRoot) is not Grid splitViewRoot)
        {
            return;
        }

        paneRoot.BackgroundTransition = null;
        PaneAcrylicBrush.Opacity = 1;
        splitView.PaneBackground = (Brush)Resources["NavigationPaneTransparentBrush"];
        _paneAcrylicSurface = new Border
        {
            Background = PaneAcrylicBrush,
            Width = splitView.OpenPaneLength,
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Stretch,
        };
        Grid.SetColumnSpan(_paneAcrylicSurface, 2);
        Canvas.SetZIndex(_paneAcrylicSurface, 0);
        splitViewRoot.Children.Add(_paneAcrylicSurface);
    }

    private double GetPaneAcrylicOpacity() =>
        _paneAcrylicSurface?.Opacity ?? PaneAcrylicBrush.Opacity;

    private void SetPaneAcrylicOpacity(double opacity)
    {
        if (_paneAcrylicSurface is not null)
        {
            _paneAcrylicSurface.Opacity = opacity;
            return;
        }

        PaneAcrylicBrush.Opacity = opacity;
    }

    private static T? FindDescendant<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
            {
                return match;
            }

            if (FindDescendant<T>(child) is T descendant)
            {
                return descendant;
            }
        }

        return null;
    }

    private static FrameworkElement? FindDescendantByName(
        DependencyObject parent,
        string name)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is FrameworkElement { Name: var childName } element &&
                string.Equals(childName, name, StringComparison.Ordinal))
            {
                return element;
            }

            if (FindDescendantByName(child, name) is FrameworkElement descendant)
            {
                return descendant;
            }
        }

        return null;
    }

    public void NavigateToWeatherAlert(WeatherAlertDetails details)
    {
        var language = App.Services.GetRequiredService<IAppLanguageService>().WeatherApiLanguage;
        var item = new WeatherAlertItem(details.Alert, details.Attributions, language);
        if (!_isReady)
        {
            _pendingWeatherAlert = item;
            return;
        }

        ContentFrame.Navigate(typeof(AlertDetailPage), item);
    }

    private void OnItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.IsSettingsInvoked)
        {
            Navigate("settings");
            return;
        }

        if (args.InvokedItemContainer?.Tag is string tag)
        {
            Navigate(tag);
        }
    }

    private void Navigate(string tag)
    {
        var pageType = tag switch
        {
            "settings" => typeof(SettingsPage),
            "cities" => typeof(CitiesPage),
            _ => typeof(HomePage),
        };
        if (ContentFrame.CurrentSourcePageType != pageType)
        {
            ContentFrame.Navigate(pageType);
        }
    }

    private void OnContentFrameNavigated(object sender, NavigationEventArgs e)
    {
        RootNavigation.SelectedItem = e.SourcePageType == typeof(SettingsPage) ||
            e.SourcePageType == typeof(AboutPage)
            ? RootNavigation.SettingsItem
            : e.SourcePageType == typeof(CitiesPage)
                ? RootNavigation.MenuItems[1]
                : RootNavigation.MenuItems[0];
    }
}
