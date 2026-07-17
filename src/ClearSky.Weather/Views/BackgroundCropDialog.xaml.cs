using ClearSky.Weather.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Storage;

namespace ClearSky.Weather.Views;

public sealed partial class BackgroundCropDialog : ContentDialog
{
    private const double CropViewportWidth = 480;
    private const double CropViewportHeight = 270;
    private const double CropAspectRatio = CropViewportWidth / CropViewportHeight;
    private const uint MaximumOutputWidth = 2560;

    private readonly StorageFile _sourceFile;
    private uint _sourcePixelWidth;
    private uint _sourcePixelHeight;
    private double _baseDisplayScale;
    private bool _isInitialized;
    private bool _isDragging;
    private Point _lastPointerPosition;

    private BackgroundCropDialog(StorageFile sourceFile)
    {
        _sourceFile = sourceFile;
        InitializeComponent();
        CropViewport.AddHandler(
            PointerPressedEvent,
            new PointerEventHandler(OnCropViewportPointerPressed),
            true);
        CropViewport.AddHandler(
            PointerMovedEvent,
            new PointerEventHandler(OnCropViewportPointerMoved),
            true);
        CropViewport.AddHandler(
            PointerReleasedEvent,
            new PointerEventHandler(OnCropViewportPointerReleased),
            true);
        CropViewport.AddHandler(
            PointerCanceledEvent,
            new PointerEventHandler(OnCropViewportPointerReleased),
            true);
        Opened += OnDialogOpened;
    }

    public static async Task<BackgroundCropDialog> CreateAsync(StorageFile sourceFile)
    {
        var dialog = new BackgroundCropDialog(sourceFile);
        await dialog.InitializePreviewAsync();
        return dialog;
    }

    public async Task SaveAsync()
    {
        var bounds = GetCropBounds();
        using var sourceStream = await _sourceFile.OpenReadAsync();
        var decoder = await BitmapDecoder.CreateAsync(sourceStream);
        var transform = new BitmapTransform
        {
            Bounds = bounds,
            InterpolationMode = BitmapInterpolationMode.Fant,
        };
        var pixelProvider = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Ignore,
            transform,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.ColorManageToSRgb);
        var pixels = pixelProvider.DetachPixelData();

        var outputWidth = Math.Min(bounds.Width, MaximumOutputWidth);
        var outputHeight = Math.Max(1u, (uint)Math.Round(outputWidth / CropAspectRatio));
        var outputFile = await AppBackgroundStorage.CreatePendingBackgroundFileAsync();
        try
        {
            using (var outputStream = await outputFile.OpenAsync(FileAccessMode.ReadWrite))
            {
                outputStream.Size = 0;
                var encoder = await BitmapEncoder.CreateAsync(
                    BitmapEncoder.JpegEncoderId,
                    outputStream);
                encoder.SetPixelData(
                    BitmapPixelFormat.Bgra8,
                    BitmapAlphaMode.Ignore,
                    bounds.Width,
                    bounds.Height,
                    decoder.DpiX,
                    decoder.DpiY,
                    pixels);
                encoder.BitmapTransform.ScaledWidth = outputWidth;
                encoder.BitmapTransform.ScaledHeight = outputHeight;
                encoder.BitmapTransform.InterpolationMode = BitmapInterpolationMode.Fant;
                await encoder.FlushAsync();
            }

            await AppBackgroundStorage.CommitBackgroundFileAsync(outputFile);
        }
        catch
        {
            try
            {
                await outputFile.DeleteAsync(StorageDeleteOption.PermanentDelete);
            }
            catch (Exception)
            {
                // Preserve the original image-processing error.
            }

            throw;
        }
    }

    private async Task InitializePreviewAsync()
    {
        using var sourceStream = await _sourceFile.OpenReadAsync();
        var decoder = await BitmapDecoder.CreateAsync(sourceStream);
        _sourcePixelWidth = decoder.OrientedPixelWidth;
        _sourcePixelHeight = decoder.OrientedPixelHeight;
        if (_sourcePixelWidth == 0 || _sourcePixelHeight == 0)
        {
            throw new InvalidOperationException("无法读取所选图片的尺寸。");
        }

        _baseDisplayScale = Math.Max(
            CropViewportWidth / _sourcePixelWidth,
            CropViewportHeight / _sourcePixelHeight);
        CropImage.Width = _sourcePixelWidth * _baseDisplayScale;
        CropImage.Height = _sourcePixelHeight * _baseDisplayScale;

        sourceStream.Seek(0);
        var preview = new BitmapImage();
        await preview.SetSourceAsync(sourceStream);
        CropImage.Source = preview;
        _isInitialized = true;
        IsPrimaryButtonEnabled = true;
    }

    private void OnDialogOpened(ContentDialog sender, ContentDialogOpenedEventArgs args)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            var horizontalOffset = Math.Max(0, (CropImage.Width - CropViewportWidth) / 2);
            var verticalOffset = Math.Max(0, (CropImage.Height - CropViewportHeight) / 2);
            CropScroller.ChangeView(horizontalOffset, verticalOffset, 1, true);
        });
    }

    private void OnZoomSliderValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (!_isInitialized || CropScroller.ViewportWidth <= 0)
        {
            return;
        }

        var previousZoom = Math.Max(1, CropScroller.ZoomFactor);
        var centerX = (CropScroller.HorizontalOffset + CropViewportWidth / 2) / previousZoom;
        var centerY = (CropScroller.VerticalOffset + CropViewportHeight / 2) / previousZoom;
        var targetZoom = (float)e.NewValue;
        var horizontalOffset = centerX * targetZoom - CropViewportWidth / 2;
        var verticalOffset = centerY * targetZoom - CropViewportHeight / 2;
        CropScroller.ChangeView(horizontalOffset, verticalOffset, targetZoom, true);
    }

    private void OnCropViewportPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(CropViewport);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _isDragging = CropViewport.CapturePointer(e.Pointer);
        _lastPointerPosition = point.Position;
        e.Handled = _isDragging;
    }

    private void OnCropViewportPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        var position = e.GetCurrentPoint(CropViewport).Position;
        var horizontalOffset = CropScroller.HorizontalOffset - (position.X - _lastPointerPosition.X);
        var verticalOffset = CropScroller.VerticalOffset - (position.Y - _lastPointerPosition.Y);
        CropScroller.ChangeView(horizontalOffset, verticalOffset, null, true);
        _lastPointerPosition = position;
        e.Handled = true;
    }

    private void OnCropViewportPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        CropViewport.ReleasePointerCapture(e.Pointer);
        _isDragging = false;
        e.Handled = true;
    }

    private BitmapBounds GetCropBounds()
    {
        var imageScale = _baseDisplayScale * CropScroller.ZoomFactor;
        var visibleWidth = CropViewportWidth / imageScale;
        var visibleHeight = CropViewportHeight / imageScale;
        var centerX = (CropScroller.HorizontalOffset + CropViewportWidth / 2) / imageScale;
        var centerY = (CropScroller.VerticalOffset + CropViewportHeight / 2) / imageScale;

        var cropWidth = Math.Max(1u, (uint)Math.Floor(visibleWidth));
        var cropHeight = Math.Max(1u, (uint)Math.Floor(visibleHeight));
        if (cropWidth / (double)cropHeight > CropAspectRatio)
        {
            cropWidth = Math.Max(1u, (uint)Math.Floor(cropHeight * CropAspectRatio));
        }
        else
        {
            cropHeight = Math.Max(1u, (uint)Math.Floor(cropWidth / CropAspectRatio));
        }

        cropWidth = Math.Min(cropWidth, _sourcePixelWidth);
        cropHeight = Math.Min(cropHeight, _sourcePixelHeight);
        var x = (uint)Math.Clamp(
            Math.Round(centerX - cropWidth / 2d),
            0,
            _sourcePixelWidth - cropWidth);
        var y = (uint)Math.Clamp(
            Math.Round(centerY - cropHeight / 2d),
            0,
            _sourcePixelHeight - cropHeight);
        return new BitmapBounds
        {
            X = x,
            Y = y,
            Width = cropWidth,
            Height = cropHeight,
        };
    }
}
