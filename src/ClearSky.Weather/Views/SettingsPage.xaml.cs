using ClearSky.Weather.Core.Localization;
using ClearSky.Weather.ViewModels;
using ClearSky.Weather.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Pickers;

namespace ClearSky.Weather.Views;

public sealed partial class SettingsPage : Page
{
    private const double WideLayoutMinimumWidth = 900;
    private const double WideControlLaneWidth = 480;
    private readonly IWeatherBackgroundStateService _backgroundStateService;
    private readonly IAppLanguageService _languageService;

    public SettingsPage()
    {
        ViewModel = App.Services.GetRequiredService<SettingsViewModel>();
        _backgroundStateService = App.Services.GetRequiredService<IWeatherBackgroundStateService>();
        _languageService = App.Services.GetRequiredService<IAppLanguageService>();
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public SettingsViewModel ViewModel { get; }

    private void OnRootLayoutSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Display selectors share one compact width and right edge. This also
        // prevents a wide child from pushing the page beyond high-DPI viewports.
        const double wideSelectorWidth = 320;
        var layoutWidth = Math.Min(1120, e.NewSize.Width);
        var isWide = layoutWidth >= WideLayoutMinimumWidth;
        RootLayout.Width = layoutWidth;
        RootLayout.Padding = isWide
            ? new Thickness(40, 36, 40, 64)
            : new Thickness(20, 24, 20, 48);
        var availableControlWidth = Math.Max(
            0,
            layoutWidth - RootLayout.Padding.Left - RootLayout.Padding.Right);
        SetResponsiveControlLayout(
            LanguageSelector, isWide, wideSelectorWidth, availableControlWidth);
        SetResponsiveControlLayout(
            TemperatureUnitSelector, isWide, wideSelectorWidth, availableControlWidth);
        SetResponsiveControlLayout(
            ThemeSelector, isWide, wideSelectorWidth, availableControlWidth);
        SetResponsiveControlLayout(
            ProviderSelector, isWide, wideSelectorWidth, availableControlWidth);
        SetResponsiveControlLayout(
            RefreshOnStartupToggleLane, isWide, wideSelectorWidth, availableControlWidth);
        SetResponsiveControlLayout(
            WeatherAlertsToggleLane, isWide, wideSelectorWidth, availableControlWidth);

        Grid.SetRow(BackgroundActions, isWide ? 0 : 1);
        Grid.SetColumn(BackgroundActions, isWide ? 1 : 0);
        SetResponsiveLaneWidth(BackgroundActions, isWide);
        BackgroundActions.Margin = isWide
            ? new Thickness(0)
            : new Thickness(0, 12, 0, 6);
        BackgroundActions.HorizontalAlignment = HorizontalAlignment.Right;

        ProviderSettingsPanel.Width = isWide ? 760 : double.NaN;
        ProviderSettingsPanel.HorizontalAlignment = isWide
            ? HorizontalAlignment.Left
            : HorizontalAlignment.Stretch;
    }

    private static void SetResponsiveControlLayout(
        FrameworkElement control,
        bool isWide,
        double wideWidth,
        double availableWidth,
        bool useNaturalWidth = false)
    {
        Grid.SetRow(control, isWide ? 0 : 1);
        Grid.SetColumn(control, isWide ? 1 : 0);
        control.MaxWidth = Math.Min(wideWidth, availableWidth);
        control.Width = useNaturalWidth
            ? double.NaN
            : control.MaxWidth;
        control.Margin = isWide
            ? new Thickness(0)
            : new Thickness(0, 12, 0, 6);
        control.HorizontalAlignment = HorizontalAlignment.Right;
        SetResponsiveLaneWidth(control, isWide);
    }

    private static void SetResponsiveLaneWidth(FrameworkElement control, bool isWide)
    {
        if (control.Parent is Grid grid && grid.ColumnDefinitions.Count > 1)
        {
            grid.ColumnDefinitions[1].Width = isWide
                ? new GridLength(WideControlLaneWidth)
                : GridLength.Auto;
        }
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await UpdateBackgroundStateAsync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ViewModel.Dispose();
    }

    private void OnAboutClick(object sender, RoutedEventArgs e) =>
        Frame.Navigate(typeof(AboutPage));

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

            ViewModel.StatusMessage = T("正在处理背景图片…", "Processing background image…");
            await dialog.SaveAsync();
            await mainWindow.RefreshBackgroundAsync();
            await UpdateBackgroundStateAsync();
            ViewModel.StatusMessage = T("背景图片已更新。", "Background image updated.");
        }
        catch (Exception)
        {
            ViewModel.StatusMessage = T(
                "无法使用所选图片，请尝试其他 JPG、PNG 或 BMP 图片。",
                "The selected image could not be used. Try another JPG, PNG, or BMP image.");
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
            ViewModel.StatusMessage = T("已恢复默认背景。", "Default background restored.");
        }
        catch (Exception)
        {
            ViewModel.StatusMessage = T("暂时无法恢复默认背景。",
                "The default background could not be restored.");
        }
    }

    private async Task UpdateBackgroundStateAsync()
    {
        var customBackground = await AppBackgroundStorage.GetCustomBackgroundFileAsync();
        var hasCustomBackground = customBackground is not null;
        BackgroundStatusText.Text = hasCustomBackground
            ? T("正在使用自定义背景图片。", "Using a custom background image.")
            : T("正在使用应用默认背景。", "Using the default app background.");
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
                    _backgroundStateService.Current.Condition,
                    WeatherPresentation.IsDaytime(_backgroundStateService.Current.LocalTime));
                BackgroundPreviewImage.Source = new BitmapImage(
                    new Uri($"ms-appx:///{assetPath}"));
            }
        }
        catch (Exception)
        {
            BackgroundPreviewImage.Source = null;
        }
    }

    private string T(string simplifiedChinese, string english) =>
        _languageService.Localize(simplifiedChinese, english);
}
