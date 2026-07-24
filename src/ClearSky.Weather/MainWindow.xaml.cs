using Microsoft.UI.Xaml;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Localization;
using ClearSky.Weather.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace ClearSky.Weather;

public sealed partial class MainWindow : Window
{
    private static readonly Duration BackgroundTransitionDuration = new(
        TimeSpan.FromMilliseconds(1000));
    private static readonly Duration ReducedBackgroundTransitionDuration = new(
        TimeSpan.FromMilliseconds(100));
    private const double IncomingBackgroundInitialScale = 1.015;

    private readonly IWeatherBackgroundStateService _backgroundStateService;
    private readonly bool _animationsEnabled;
    private bool _backgroundLoaded;
    private bool _hasBackgroundImage;
    private bool _usingCustomBackground;
    private long _backgroundRequestVersion;
    private Storyboard? _backgroundTransition;
    private string? _currentBackgroundKey;
    private string? _incomingBackgroundKey;
    private Color _wallpaperContrastColor = Color.FromArgb(255, 255, 255, 255);
    private Color? _incomingWallpaperContrastColor;

    public MainWindow()
    {
        InitializeComponent();
        Title = App.Services.GetRequiredService<IAppLanguageService>()
            .Localize("晴空天气", "ClearSky Weather");
        WindowRoot.ActualThemeChanged += OnActualThemeChanged;
        SystemBackdrop = new DesktopAcrylicBackdrop();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        var transparent = Color.FromArgb(0, 0, 0, 0);
        AppWindow.TitleBar.ButtonBackgroundColor = transparent;
        AppWindow.TitleBar.ButtonInactiveBackgroundColor = transparent;
        App.Services.GetRequiredService<IWindowPlacementService>().Attach(this);
        _backgroundStateService = App.Services.GetRequiredService<IWeatherBackgroundStateService>();
        _backgroundStateService.BackgroundChanged += OnWeatherBackgroundChanged;
        _animationsEnabled = new UISettings().AnimationsEnabled;
    }

    private async void OnWindowRootLoaded(object sender, RoutedEventArgs e)
    {
        if (_backgroundLoaded)
        {
            return;
        }

        _backgroundLoaded = true;
        await RefreshBackgroundAsync();
        ApplyThemePalette();
    }

    internal void ApplyThemePalette()
    {
        var accessibilitySettings = new AccessibilitySettings();
        if (accessibilitySettings.HighContrast)
        {
            var uiSettings = new UISettings();
            ApplyPalette(
                uiSettings.GetColorValue(UIColorType.Foreground),
                uiSettings.GetColorValue(UIColorType.Background));
            return;
        }

        ApplyContrastColor(_wallpaperContrastColor);
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args) =>
        ApplyThemePalette();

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
        await ApplyWeatherBackgroundAsync(_backgroundStateService.Current);
    }

    private void OnWeatherBackgroundChanged(object? sender, WeatherBackgroundState state)
    {
        if (!_backgroundLoaded || _usingCustomBackground)
        {
            return;
        }

        DispatcherQueue.TryEnqueue(() => _ = ApplyWeatherBackgroundAsync(state));
    }

    private async Task ApplyWeatherBackgroundAsync(WeatherBackgroundState state)
    {
        try
        {
            var assetPath = WeatherBackgroundSelector.GetAssetPath(
                state.Condition,
                ViewModels.WeatherPresentation.IsDaytime(state.LocalTime));
            var file = await StorageFile.GetFileFromApplicationUriAsync(
                new Uri($"ms-appx:///{assetPath}"));
            await ApplyBackgroundAsync(file);
        }
        catch (Exception)
        {
            var white = Color.FromArgb(255, 255, 255, 255);
            _wallpaperContrastColor = white;
            ApplyThemePalette();
        }
    }

    private async Task ApplyBackgroundAsync(StorageFile file)
    {
        var requestVersion = Interlocked.Increment(ref _backgroundRequestVersion);
        var backgroundKey = string.IsNullOrEmpty(file.Path) ? file.Name : file.Path;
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

        StopBackgroundTransition();
        if (!_hasBackgroundImage)
        {
            BackgroundImage.Source = background;
            BackgroundImage.Opacity = 1;
            BackgroundImageScale.ScaleX = 1;
            BackgroundImageScale.ScaleY = 1;
            _currentBackgroundKey = backgroundKey;
            _wallpaperContrastColor = contrastColor;
            _hasBackgroundImage = true;
            ApplyThemePalette();
            return;
        }

        if (string.Equals(_currentBackgroundKey, backgroundKey, StringComparison.OrdinalIgnoreCase))
        {
            _wallpaperContrastColor = contrastColor;
            ApplyThemePalette();
            return;
        }

        BeginBackgroundTransition(background, backgroundKey, contrastColor);
    }

    private void BeginBackgroundTransition(
        BitmapImage background,
        string backgroundKey,
        Color contrastColor)
    {
        IncomingBackgroundImage.Source = background;
        IncomingBackgroundImage.Opacity = 0;
        IncomingBackgroundImageScale.ScaleX = _animationsEnabled
            ? IncomingBackgroundInitialScale
            : 1;
        IncomingBackgroundImageScale.ScaleY = IncomingBackgroundImageScale.ScaleX;
        _incomingBackgroundKey = backgroundKey;
        _incomingWallpaperContrastColor = contrastColor;

        var duration = _animationsEnabled
            ? BackgroundTransitionDuration
            : ReducedBackgroundTransitionDuration;
        var storyboard = new Storyboard();
        storyboard.Children.Add(CreateAnimation(
            BackgroundImage,
            nameof(UIElement.Opacity),
            1,
            0,
            duration));
        storyboard.Children.Add(CreateAnimation(
            IncomingBackgroundImage,
            nameof(UIElement.Opacity),
            0,
            1,
            duration));

        if (_animationsEnabled)
        {
            storyboard.Children.Add(CreateAnimation(
                IncomingBackgroundImageScale,
                nameof(ScaleTransform.ScaleX),
                IncomingBackgroundInitialScale,
                1,
                duration));
            storyboard.Children.Add(CreateAnimation(
                IncomingBackgroundImageScale,
                nameof(ScaleTransform.ScaleY),
                IncomingBackgroundInitialScale,
                1,
                duration));
        }

        AddPaletteAnimations(storyboard, contrastColor, duration);

        storyboard.Completed += (_, _) => CompleteBackgroundTransition(storyboard);
        _backgroundTransition = storyboard;
        storyboard.Begin();
    }

    private static DoubleAnimation CreateAnimation(
        DependencyObject target,
        string property,
        double from,
        double to,
        Duration duration)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = duration,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
            EnableDependentAnimation = true,
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        return animation;
    }

    private static ColorAnimation CreateColorAnimation(
        DependencyObject target,
        string property,
        Color from,
        Color to,
        Duration duration)
    {
        var animation = new ColorAnimation
        {
            From = from,
            To = to,
            Duration = duration,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
            EnableDependentAnimation = true,
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        return animation;
    }

    private static void AddPaletteAnimations(
        Storyboard storyboard,
        Color foreground,
        Duration duration)
    {
        if (new AccessibilitySettings().HighContrast)
        {
            return;
        }

        if (Application.Current.Resources["AppOverlayForegroundBrush"]
            is SolidColorBrush foregroundBrush)
        {
            storyboard.Children.Add(CreateColorAnimation(
                foregroundBrush,
                nameof(SolidColorBrush.Color),
                foregroundBrush.Color,
                foreground,
                duration));
        }

        if (Application.Current.Resources["AppOverlayForegroundMutedBrush"]
            is SolidColorBrush mutedBrush)
        {
            var mutedForeground = Color.FromArgb(
                191,
                foreground.R,
                foreground.G,
                foreground.B);
            storyboard.Children.Add(CreateColorAnimation(
                mutedBrush,
                nameof(SolidColorBrush.Color),
                mutedBrush.Color,
                mutedForeground,
                duration));
        }

        if (Application.Current.Resources["AppOverlayReadabilityBrush"]
            is SolidColorBrush readabilityBrush)
        {
            storyboard.Children.Add(CreateColorAnimation(
                readabilityBrush,
                nameof(SolidColorBrush.Color),
                readabilityBrush.Color,
                GetOverlayColor(foreground),
                duration));
        }
    }

    private void CompleteBackgroundTransition(Storyboard storyboard)
    {
        if (!ReferenceEquals(_backgroundTransition, storyboard))
        {
            return;
        }

        _backgroundTransition = null;
        storyboard.Stop();
        PromoteIncomingBackground();
    }

    private void StopBackgroundTransition()
    {
        var transition = _backgroundTransition;
        if (transition is null)
        {
            return;
        }

        var promoteIncoming = IncomingBackgroundImage.Opacity >= BackgroundImage.Opacity;
        _backgroundTransition = null;
        transition.Stop();
        if (promoteIncoming)
        {
            PromoteIncomingBackground();
            return;
        }

        BackgroundImage.Opacity = 1;
        BackgroundImageScale.ScaleX = 1;
        BackgroundImageScale.ScaleY = 1;
        ResetIncomingBackground();
        ApplyThemePalette();
    }

    private void PromoteIncomingBackground()
    {
        BackgroundImage.Source = IncomingBackgroundImage.Source;
        BackgroundImage.Opacity = 1;
        BackgroundImageScale.ScaleX = 1;
        BackgroundImageScale.ScaleY = 1;
        _currentBackgroundKey = _incomingBackgroundKey;
        if (_incomingWallpaperContrastColor is { } contrastColor)
        {
            _wallpaperContrastColor = contrastColor;
        }
        ResetIncomingBackground();
        ApplyThemePalette();
    }

    private void ResetIncomingBackground()
    {
        IncomingBackgroundImage.Source = null;
        IncomingBackgroundImage.Opacity = 0;
        IncomingBackgroundImageScale.ScaleX = 1;
        IncomingBackgroundImageScale.ScaleY = 1;
        _incomingBackgroundKey = null;
        _incomingWallpaperContrastColor = null;
    }

    private void ApplyContrastColor(Color color)
    {
        ApplyPalette(color, GetOverlayColor(color));
    }

    private static Color GetOverlayColor(Color foreground)
    {
        var foregroundLuminance = 0.2126 * foreground.R
            + 0.7152 * foreground.G
            + 0.0722 * foreground.B;
        return foregroundLuminance >= 128
            ? Color.FromArgb(46, 0, 0, 0)
            : Color.FromArgb(38, 255, 255, 255);
    }

    private void ApplyPalette(Color color, Color overlay)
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
            readabilityBrush.Color = overlay;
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
        // Favor white text on colorful photographic backgrounds. Black is reserved
        // for scenes that are genuinely close to a light, neutral surface.
        const double whitePreferenceThreshold = 0.58;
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
