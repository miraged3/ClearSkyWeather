using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Rendering;
using ClearSky.Weather.ViewModels;
using ClearSky.Weather.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Pickers;

namespace ClearSky.Weather.Views;

public sealed partial class SettingsPage : Page
{
    private readonly IWeatherSceneStateService _sceneStateService;
    private readonly DispatcherTimer _diagnosticsTimer;
    private bool _isLoaded;
    private bool _updatingPreviewControls;

    public SettingsPage()
    {
        ViewModel = App.Services.GetRequiredService<SettingsViewModel>();
        _sceneStateService = App.Services.GetRequiredService<IWeatherSceneStateService>();
        _diagnosticsTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500),
        };
        _diagnosticsTimer.Tick += OnDiagnosticsTimerTick;
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public SettingsViewModel ViewModel { get; }

    private void OnRootLayoutSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var isWide = e.NewSize.Width >= 760;
        RootLayout.Padding = isWide
            ? new Thickness(40, 36, 40, 64)
            : new Thickness(20, 24, 20, 48);
        SetResponsiveControlLayout(TemperatureUnitSelector, isWide, 300);
        SetResponsiveControlLayout(ThemeSelector, isWide, 300);
        SetResponsiveControlLayout(BackgroundModeSelector, isWide, 220);
        SetResponsiveControlLayout(RenderQualitySelector, isWide, 220);
        SetResponsiveControlLayout(ProviderSelector, isWide, 280);

        Grid.SetRow(BackgroundActions, isWide ? 0 : 1);
        Grid.SetColumn(BackgroundActions, isWide ? 1 : 0);
        BackgroundActions.Margin = isWide
            ? new Thickness(0)
            : new Thickness(0, 12, 0, 6);
        BackgroundActions.HorizontalAlignment = isWide
            ? HorizontalAlignment.Right
            : HorizontalAlignment.Left;

        ProviderSettingsPanel.Width = isWide ? 760 : double.NaN;
        ProviderSettingsPanel.HorizontalAlignment = isWide
            ? HorizontalAlignment.Left
            : HorizontalAlignment.Stretch;
    }

    private static void SetResponsiveControlLayout(
        FrameworkElement control,
        bool isWide,
        double wideWidth)
    {
        Grid.SetRow(control, isWide ? 0 : 1);
        Grid.SetColumn(control, isWide ? 1 : 0);
        control.Width = isWide ? wideWidth : double.NaN;
        control.Margin = isWide
            ? new Thickness(0)
            : new Thickness(0, 12, 0, 6);
        control.HorizontalAlignment = isWide
            ? HorizontalAlignment.Right
            : HorizontalAlignment.Stretch;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        _updatingPreviewControls = true;
        PreviewModeToggle.IsOn = false;
        _updatingPreviewControls = false;
        PreviewControls.IsEnabled = false;
        _sceneStateService.ClearPreview();
        await UpdateBackgroundStateAsync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        ViewModel.Dispose();
    }

    private void OnDiagnosticsTimerTick(object? sender, object e) =>
        UpdateAnimationDiagnostics();

    private void UpdateAnimationDiagnostics()
    {
        var source = _sceneStateService.IsPreviewing ? "预览覆盖中" : "真实天气";
        var animation = MainWindow.GetAnimationDiagnosticsText();
        PreviewDiagnosticsText.Text = $"{source} · {animation}";
    }

    private void OnPreviewModeToggled(object sender, RoutedEventArgs e)
    {
        if (!_isLoaded || _updatingPreviewControls)
        {
            return;
        }

        PreviewControls.IsEnabled = PreviewModeToggle.IsOn;
        if (!PreviewModeToggle.IsOn)
        {
            _sceneStateService.ClearPreview();
            LoadPreviewControls(_sceneStateService.Live);
            UpdateAnimationDiagnostics();
            return;
        }

        BackgroundModeSelector.SelectedIndex = (int)BackgroundMode.WeatherAnimation;
        ViewModel.SelectedBackgroundModeIndex = (int)BackgroundMode.WeatherAnimation;
        ViewModel.SaveBackgroundPreferences();
        (Application.Current as App)?.MainWindow?.ApplyBackgroundPreferences();
        ApplyPreviewScene();
    }

    private void OnRestoreLiveWeatherClick(object sender, RoutedEventArgs e)
    {
        _updatingPreviewControls = true;
        PreviewModeToggle.IsOn = false;
        _updatingPreviewControls = false;
        PreviewControls.IsEnabled = false;
        _sceneStateService.ClearPreview();
        LoadPreviewControls(_sceneStateService.Live);
        UpdateAnimationDiagnostics();
    }

    private void OnPreviewConditionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (!_isLoaded || _updatingPreviewControls)
        {
            return;
        }

        _updatingPreviewControls = true;
        PreviewCloudSlider.Value = PreviewConditionSelector.SelectedIndex switch
        {
            0 => 5,
            1 => 30,
            2 => 65,
            3 => 95,
            4 => 90,
            5 => 85,
            6 => 70,
            _ => 50,
        };
        _updatingPreviewControls = false;
        UpdatePreviewValueLabels();
        ApplyPreviewScene();
    }

    private void OnPreviewSliderValueChanged(
        object sender,
        RangeBaseValueChangedEventArgs e)
    {
        if (!_isLoaded || _updatingPreviewControls)
        {
            return;
        }

        UpdatePreviewValueLabels();
        ApplyPreviewScene();
    }

    private void ApplyPreviewScene()
    {
        if (!PreviewModeToggle.IsOn)
        {
            return;
        }

        var source = _sceneStateService.Live;
        var hour = (int)Math.Round(PreviewTimeSlider.Value);
        var localTime = new DateTimeOffset(
            source.LocalTime.Year,
            source.LocalTime.Month,
            source.LocalTime.Day,
            hour,
            0,
            0,
            source.LocalTime.Offset);
        var condition = PreviewConditionSelector.SelectedIndex switch
        {
            0 => WeatherCondition.Clear,
            1 => WeatherCondition.PartlyCloudy,
            2 => WeatherCondition.Cloudy,
            3 => WeatherCondition.Overcast,
            4 => WeatherCondition.Rain,
            5 => WeatherCondition.Snow,
            6 => WeatherCondition.Fog,
            _ => WeatherCondition.PartlyCloudy,
        };
        _sceneStateService.SetPreview(source with
        {
            Condition = condition,
            LocalTime = localTime,
            CloudCover = PreviewCloudSlider.Value / 100,
            WindSpeedKilometersPerHour = PreviewWindSlider.Value,
            VisibilityKilometers = PreviewVisibilitySlider.Value,
        });
        UpdateAnimationDiagnostics();
    }

    private void LoadPreviewControls(WeatherSceneInput scene)
    {
        _updatingPreviewControls = true;
        PreviewConditionSelector.SelectedIndex = scene.Condition switch
        {
            WeatherCondition.Clear => 0,
            WeatherCondition.PartlyCloudy => 1,
            WeatherCondition.Cloudy => 2,
            WeatherCondition.Overcast => 3,
            WeatherCondition.Rain or WeatherCondition.Thunderstorm => 4,
            WeatherCondition.Snow => 5,
            WeatherCondition.Fog or WeatherCondition.Haze => 6,
            _ => 1,
        };
        PreviewTimeSlider.Value = scene.LocalTime.Hour;
        PreviewCloudSlider.Value = Math.Round(scene.CloudCover * 100);
        PreviewWindSlider.Value = Math.Clamp(scene.WindSpeedKilometersPerHour, 0, 60);
        PreviewVisibilitySlider.Value = Math.Clamp(scene.VisibilityKilometers, 1, 30);
        _updatingPreviewControls = false;
        UpdatePreviewValueLabels();
    }

    private void UpdatePreviewValueLabels()
    {
        PreviewTimeValueText.Text = $"{PreviewTimeSlider.Value:00}:00";
        PreviewCloudValueText.Text = $"{PreviewCloudSlider.Value:0}%";
        PreviewWindValueText.Text = $"{PreviewWindSlider.Value:0} km/h";
        PreviewVisibilityValueText.Text = $"{PreviewVisibilitySlider.Value:0} km";
    }

    private void OnBackgroundPreferenceChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (!_isLoaded)
        {
            return;
        }

        ViewModel.SelectedBackgroundModeIndex = BackgroundModeSelector.SelectedIndex;
        ViewModel.SelectedWeatherRenderQualityIndex = RenderQualitySelector.SelectedIndex;
        ViewModel.SaveBackgroundPreferences();
        (Application.Current as App)?.MainWindow?.ApplyBackgroundPreferences();
    }

    private async void OnChooseBackgroundClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = (Application.Current as App)?.MainWindow;
        if (mainWindow is null)
        {
            return;
        }

        try
        {
            var picker = new FileOpenPicker
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                ViewMode = PickerViewMode.Thumbnail,
            };
            picker.FileTypeFilter.Add(".jpg");
            picker.FileTypeFilter.Add(".jpeg");
            picker.FileTypeFilter.Add(".png");
            picker.FileTypeFilter.Add(".bmp");
            var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(mainWindow);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, windowHandle);
            var file = await picker.PickSingleFileAsync();
            if (file is null)
            {
                return;
            }

            var dialog = await BackgroundCropDialog.CreateAsync(file);
            dialog.XamlRoot = XamlRoot;
            if (await dialog.ShowAsync() != ContentDialogResult.Primary)
            {
                return;
            }

            ViewModel.StatusMessage = "正在处理背景图片…";
            await dialog.SaveAsync();
            await mainWindow.RefreshBackgroundAsync();
            await UpdateBackgroundStateAsync();
            ViewModel.StatusMessage = "背景图片已更新。";
        }
        catch (Exception)
        {
            ViewModel.StatusMessage = "无法使用所选图片，请尝试其他 JPG、PNG 或 BMP 图片。";
        }
    }

    private async void OnResetBackgroundClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await AppBackgroundStorage.DeleteCustomBackgroundFileAsync();
            if ((Application.Current as App)?.MainWindow is { } mainWindow)
            {
                await mainWindow.RefreshBackgroundAsync();
            }

            await UpdateBackgroundStateAsync();
            ViewModel.StatusMessage = "已恢复默认背景。";
        }
        catch (Exception)
        {
            ViewModel.StatusMessage = "暂时无法恢复默认背景。";
        }
    }

    private async Task UpdateBackgroundStateAsync()
    {
        var customBackground = await AppBackgroundStorage.GetCustomBackgroundFileAsync();
        var hasCustomBackground = customBackground is not null;
        BackgroundStatusText.Text = hasCustomBackground
            ? "正在使用自定义背景图片。"
            : "正在使用应用默认背景。";
        ResetBackgroundButton.Visibility = hasCustomBackground
            ? Visibility.Visible
            : Visibility.Collapsed;

        try
        {
            if (customBackground is not null)
            {
                var preview = new BitmapImage();
                using var stream = await customBackground.OpenReadAsync();
                await preview.SetSourceAsync(stream);
                BackgroundPreviewImage.Source = preview;
            }
            else
            {
                var assetPath = WeatherBackgroundSelector.GetAssetPath(
                    _sceneStateService.Current.Condition,
                    WeatherPresentation.IsDaytime(_sceneStateService.Current.LocalTime));
                BackgroundPreviewImage.Source = new BitmapImage(
                    new Uri($"ms-appx:///{assetPath}"));
            }
        }
        catch (Exception)
        {
            BackgroundPreviewImage.Source = null;
        }
    }
}
