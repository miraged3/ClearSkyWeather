using Microsoft.UI.Xaml;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace ClearSky.Weather;

public sealed partial class MainWindow : Window
{
    private bool _contrastColorsApplied;

    public MainWindow()
    {
        InitializeComponent();
        SystemBackdrop = new DesktopAcrylicBackdrop();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        var transparent = Color.FromArgb(0, 0, 0, 0);
        AppWindow.TitleBar.ButtonBackgroundColor = transparent;
        AppWindow.TitleBar.ButtonInactiveBackgroundColor = transparent;
        App.Services.GetRequiredService<IWindowPlacementService>().Attach(this);
    }

    private async void OnWindowRootLoaded(object sender, RoutedEventArgs e)
    {
        if (_contrastColorsApplied)
        {
            return;
        }

        _contrastColorsApplied = true;
        try
        {
            var accessibilitySettings = new AccessibilitySettings();
            if (accessibilitySettings.HighContrast)
            {
                var foreground = new UISettings().GetColorValue(UIColorType.Foreground);
                ApplyContrastColor(foreground);
                return;
            }

            var file = await StorageFile.GetFileFromApplicationUriAsync(
                new Uri("ms-appx:///Assets/SkyBackground.png"));
            await using var stream = await file.OpenStreamForReadAsync();
            var decoder = await BitmapDecoder.CreateAsync(stream.AsRandomAccessStream());
            const uint width = 64;
            const uint height = 36;
            var transform = new BitmapTransform
            {
                ScaledWidth = width,
                ScaledHeight = height,
                InterpolationMode = BitmapInterpolationMode.Fant,
            };
            var pixels = (await decoder.GetPixelDataAsync(
                BitmapPixelFormat.Rgba8,
                BitmapAlphaMode.Ignore,
                transform,
                ExifOrientationMode.IgnoreExifOrientation,
                ColorManagementMode.DoNotColorManage)).DetachPixelData();

            var overlayColor = GetContrastingColor(pixels, width, 0, width, 0, height);
            ApplyContrastColor(overlayColor);
        }
        catch (Exception)
        {
            var white = Color.FromArgb(255, 255, 255, 255);
            ApplyContrastColor(white);
        }
    }

    private void ApplyContrastColor(Color color)
    {
        if (Application.Current.Resources["AppOverlayForegroundBrush"] is SolidColorBrush foregroundBrush)
        {
            foregroundBrush.Color = color;
        }

        if (Application.Current.Resources["AppOverlayForegroundMutedBrush"] is SolidColorBrush mutedBrush)
        {
            mutedBrush.Color = Color.FromArgb(191, color.R, color.G, color.B);
        }

        AppWindow.TitleBar.ButtonForegroundColor = color;
        AppWindow.TitleBar.ButtonInactiveForegroundColor = Color.FromArgb(
            191, color.R, color.G, color.B);
    }

    private static Color GetContrastingColor(
        byte[] pixels,
        uint imageWidth,
        uint startX,
        uint endX,
        uint startY,
        uint endY)
    {
        var luminance = 0d;
        var count = 0;
        for (var y = startY; y < endY; y++)
        {
            for (var x = startX; x < endX; x++)
            {
                var offset = (int)((y * imageWidth + x) * 4);
                luminance += 0.2126 * ToLinear(pixels[offset])
                    + 0.7152 * ToLinear(pixels[offset + 1])
                    + 0.0722 * ToLinear(pixels[offset + 2]);
                count++;
            }
        }

        var average = count == 0 ? 0d : luminance / count;
        const double whitePreferenceThreshold = 0.38;
        var useWhite = average <= whitePreferenceThreshold;
        return useWhite
            ? Color.FromArgb(255, 255, 255, 255)
            : Color.FromArgb(255, 0, 0, 0);
    }

    private static double ToLinear(byte component)
    {
        var value = component / 255d;
        return value <= 0.04045
            ? value / 12.92
            : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    public void NavigateToWeatherAlert(WeatherAlertDetails details) =>
        Shell.NavigateToWeatherAlert(details);
}
