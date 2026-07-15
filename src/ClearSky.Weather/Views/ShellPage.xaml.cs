using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ClearSky.Weather.Views;

public sealed partial class ShellPage : Page
{
    public ShellPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        RootNavigation.SelectedItem = RootNavigation.MenuItems[0];
        Navigate("home");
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
        RootNavigation.SelectedItem = e.SourcePageType == typeof(SettingsPage)
            ? RootNavigation.SettingsItem
            : e.SourcePageType == typeof(CitiesPage)
                ? RootNavigation.MenuItems[1]
                : RootNavigation.MenuItems[0];
    }
}
