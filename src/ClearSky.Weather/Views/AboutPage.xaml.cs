using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel;

namespace ClearSky.Weather.Views;

public sealed partial class AboutPage : Page
{
    private const double MaximumLayoutWidth = 920;
    private const double NarrowHeaderMaximumWidth = 560;

    public AboutPage()
    {
        InitializeComponent();
        VersionText = GetPackageVersion();
    }

    public string VersionText { get; }

    private void OnRootLayoutSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var layoutWidth = Math.Min(MaximumLayoutWidth, e.NewSize.Width);
        var isNarrow = layoutWidth < NarrowHeaderMaximumWidth;
        RootLayout.Width = layoutWidth;
        RootLayout.Padding = layoutWidth >= 760
            ? new Thickness(40, 36, 40, 64)
            : new Thickness(20, 24, 20, 56);

        Grid.SetRow(AboutAppIcon, 0);
        Grid.SetColumn(AboutAppIcon, 0);
        Grid.SetRow(AboutHeaderDetails, isNarrow ? 1 : 0);
        Grid.SetColumn(AboutHeaderDetails, isNarrow ? 0 : 1);
        HeaderIconColumn.Width = isNarrow
            ? new GridLength(1, GridUnitType.Star)
            : new GridLength(96);
        HeaderDetailsColumn.Width = isNarrow
            ? new GridLength(0)
            : new GridLength(1, GridUnitType.Star);
        AboutHeaderDetails.Margin = isNarrow
            ? new Thickness(0, 16, 0, 0)
            : new Thickness(0);
        AboutHeaderDetails.HorizontalAlignment = isNarrow
            ? HorizontalAlignment.Center
            : HorizontalAlignment.Stretch;
    }

    private static string GetPackageVersion()
    {
        var version = Package.Current.Id.Version;
        return $"{version.Major}.{version.Minor}.{version.Build}.{version.Revision}";
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        if (Frame.CanGoBack)
        {
            Frame.GoBack();
            return;
        }

        Frame.Navigate(typeof(SettingsPage));
    }
}
