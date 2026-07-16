using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using Windows.Storage;
using WinRT.Interop;

namespace ClearSky.Weather.Services;

public sealed partial class WindowsWindowPlacementService : IWindowPlacementService
{
    private const string WidthKey = "Window.NormalWidthDips";
    private const string HeightKey = "Window.NormalHeightDips";
    private const string MaximizedKey = "Window.WasMaximized";
    private const double DefaultWidthDips = 1000;
    private const double DefaultHeightDips = 800;
    private const double MinimumWidthDips = 800;
    private const double MinimumHeightDips = 600;

    private Window? _window;
    private AppWindow? _appWindow;
    private nint _windowHandle;
    private double _normalWidthDips = DefaultWidthDips;
    private double _normalHeightDips = DefaultHeightDips;
    private bool _wasMaximized;

    public void Attach(Window window)
    {
        if (_window is not null)
        {
            throw new InvalidOperationException("窗口状态服务只能绑定一个窗口。");
        }

        _window = window;
        _appWindow = window.AppWindow;
        _windowHandle = WindowNative.GetWindowHandle(window);
        Restore();
        _appWindow.Changed += OnAppWindowChanged;
        _window.Closed += OnWindowClosed;
    }

    private void Restore()
    {
        if (_appWindow is null)
        {
            return;
        }

        var values = ApplicationData.Current.LocalSettings.Values;
        _normalWidthDips = ReadDouble(values, WidthKey, DefaultWidthDips);
        _normalHeightDips = ReadDouble(values, HeightKey, DefaultHeightDips);
        _wasMaximized = ReadBoolean(values, MaximizedKey, false);

        var displayArea = DisplayArea.GetFromWindowId(
            _appWindow.Id,
            DisplayAreaFallback.Primary);
        var workArea = displayArea.WorkArea;
        var size = WindowPlacementMath.ClampToWorkArea(
            _normalWidthDips,
            _normalHeightDips,
            MinimumWidthDips,
            MinimumHeightDips,
            GetDpiForWindow(_windowHandle),
            workArea.Width,
            workArea.Height);
        _appWindow.Resize(new SizeInt32(size.Width, size.Height));

        if (_wasMaximized && _appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.Maximize();
        }
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (sender.Presenter is not OverlappedPresenter presenter)
        {
            return;
        }

        if (presenter.State == OverlappedPresenterState.Maximized)
        {
            _wasMaximized = true;
            return;
        }

        if (presenter.State != OverlappedPresenterState.Restored)
        {
            return;
        }

        _wasMaximized = false;
        if (args.DidSizeChange || args.DidPresenterChange)
        {
            CaptureNormalSize(sender);
        }
    }

    private void OnWindowClosed(object sender, WindowEventArgs args)
    {
        if (_appWindow is null || _window is null)
        {
            return;
        }

        if (_appWindow.Presenter is OverlappedPresenter
            {
                State: OverlappedPresenterState.Restored
            })
        {
            CaptureNormalSize(_appWindow);
        }

        var values = ApplicationData.Current.LocalSettings.Values;
        values[WidthKey] = _normalWidthDips;
        values[HeightKey] = _normalHeightDips;
        values[MaximizedKey] = _wasMaximized;

        _appWindow.Changed -= OnAppWindowChanged;
        _window.Closed -= OnWindowClosed;
        _appWindow = null;
        _window = null;
        _windowHandle = 0;
    }

    private void CaptureNormalSize(AppWindow appWindow)
    {
        var dpi = GetDpiForWindow(_windowHandle);
        _normalWidthDips = WindowPlacementMath.PixelsToDips(appWindow.Size.Width, dpi);
        _normalHeightDips = WindowPlacementMath.PixelsToDips(appWindow.Size.Height, dpi);
    }

    private static double ReadDouble(
        Windows.Foundation.Collections.IPropertySet values,
        string key,
        double fallback) =>
        values.TryGetValue(key, out var value) && value is double result
            ? WindowPlacementMath.UseValidDimension(result, fallback)
            : fallback;

    private static bool ReadBoolean(
        Windows.Foundation.Collections.IPropertySet values,
        string key,
        bool fallback) =>
        values.TryGetValue(key, out var value) && value is bool result ? result : fallback;

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint windowHandle);
}
