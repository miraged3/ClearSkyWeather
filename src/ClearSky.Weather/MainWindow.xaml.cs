using Microsoft.UI.Xaml;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace ClearSky.Weather;

public sealed partial class MainWindow : Window
{
    private readonly IWeatherSceneStateService _sceneStateService;
    private bool _backgroundLoaded;
    private bool _usingCustomBackground;
    private long _backgroundRequestVersion;
    private Color _wallpaperContrastColor = Color.FromArgb(255, 255, 255, 255);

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
        _sceneStateService = App.Services.GetRequiredService<IWeatherSceneStateService>();
        _sceneStateService.SceneChanged += OnWeatherSceneChanged;
    }

    private async void OnWindowRootLoaded(object sender, RoutedEventArgs e)
    {
        if (_backgroundLoaded)
        {
            return;
        }

        _backgroundLoaded = true;
        await RefreshBackgroundAsync();
        ApplyBackgroundPreferences();
    }

    internal void ApplyBackgroundPreferences()
    {
        BackgroundImage.Opacity = 1;
        ApplyContrastColor(_wallpaperContrastColor);
    }

    internal static string GetAnimationDiagnosticsText() =>
        "静态壁纸模式 · 天气动画已停用";

    internal async Task RefreshBackgroundAsync()
    {
        var customBackground = await AppBackgroundStorage.GetCustomBackgroundFileAsync();
        if (customBackground is not null)
        {
            _usingCustomBackground = true;
            try
            {
                await ApplyBackgroundAsync(customBackground);
                return;
            }
            catch (Exception)
            {
                // Fall back to the bundled background if the custom file is unavailable.
            }
        }

        _usingCustomBackground = false;
        await ApplyWeatherBackgroundAsync(_sceneStateService.Current.Condition);
    }

    private void OnWeatherSceneChanged(object? sender, Rendering.WeatherSceneInput scene)
    {
        if (!_backgroundLoaded || _usingCustomBackground)
        {
            return;
        }

        DispatcherQueue.TryEnqueue(() => _ = ApplyWeatherBackgroundAsync(scene.Condition));
    }

    private async Task ApplyWeatherBackgroundAsync(WeatherCondition condition)
    {
        try
        {
            var assetPath = WeatherBackgroundSelector.GetAssetPath(condition);
            var file = await StorageFile.GetFileFromApplicationUriAsync(
                new Uri($"ms-appx:///{assetPath}"));
            await ApplyBackgroundAsync(file);
        }
        catch (Exception)
        {
            var white = Color.FromArgb(255, 255, 255, 255);
            _wallpaperContrastColor = white;
            ApplyBackgroundPreferences();
        }
    }

    private async Task ApplyBackgroundAsync(StorageFile file)
    {
        var requestVersion = Interlocked.Increment(ref _backgroundRequestVersion);
        var background = new BitmapImage();
        using (var imageStream = await file.OpenReadAsync())
        {
            await background.SetSourceAsync(imageStream);
        }

        var accessibilitySettings = new AccessibilitySettings();
        Color contrastColor;
        if (accessibilitySettings.HighContrast)
        {
            contrastColor = new UISettings().GetColorValue(UIColorType.Foreground);
        }
        else
        {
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
                ExifOrientationMode.RespectExifOrientation,
                ColorManagementMode.ColorManageToSRgb)).DetachPixelData();
            contrastColor = GetContrastingColor(pixels, width, 0, width, 0, height);
        }

        if (requestVersion != Volatile.Read(ref _backgroundRequestVersion))
        {
            return;
        }

        BackgroundImage.Source = background;
        _wallpaperContrastColor = contrastColor;
        ApplyBackgroundPreferences();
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

        if (Application.Current.Resources["AppOverlayReadabilityBrush"] is SolidColorBrush readabilityBrush)
        {
            var foregroundLuminance = 0.2126 * color.R
                + 0.7152 * color.G
                + 0.0722 * color.B;
            readabilityBrush.Color = foregroundLuminance >= 128
                ? Color.FromArgb(46, 0, 0, 0)
                : Color.FromArgb(38, 255, 255, 255);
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
