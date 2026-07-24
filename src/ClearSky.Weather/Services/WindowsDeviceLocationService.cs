using System.Runtime.InteropServices;
using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Providers;
using ClearSky.Weather.Core.Localization;
using Windows.Devices.Geolocation;

namespace ClearSky.Weather.Services;

public sealed class WindowsDeviceLocationService(IAppLanguageService languageService)
    : IDeviceLocationService
{
    public async Task<DeviceLocationResult> GetCurrentLocationAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var accessStatus = await Geolocator.RequestAccessAsync();
            cancellationToken.ThrowIfCancellationRequested();
            if (accessStatus == GeolocationAccessStatus.Denied)
            {
                return new DeviceLocationResult(DeviceLocationStatus.AccessDenied);
            }

            if (accessStatus != GeolocationAccessStatus.Allowed)
            {
                return new DeviceLocationResult(DeviceLocationStatus.Unavailable);
            }

            var geolocator = new Geolocator
            {
                DesiredAccuracy = PositionAccuracy.Default,
            };
            var position = await geolocator.GetGeopositionAsync(
                TimeSpan.FromMinutes(10),
                TimeSpan.FromSeconds(15));
            cancellationToken.ThrowIfCancellationRequested();
            var coordinates = position.Coordinate.Point.Position;
            var location = new WeatherLocation(
                languageService.Localize("当前位置", "Current location"),
                Math.Round(coordinates.Latitude, 4),
                Math.Round(coordinates.Longitude, 4),
                TimeZoneInfo.Local.Id,
                ProviderLocationId: null,
                IsDeviceLocation: true);
            return new DeviceLocationResult(DeviceLocationStatus.Success, location);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (UnauthorizedAccessException)
        {
            return new DeviceLocationResult(DeviceLocationStatus.AccessDenied);
        }
        catch (COMException)
        {
            return new DeviceLocationResult(DeviceLocationStatus.Unavailable);
        }
        catch (Exception)
        {
            return new DeviceLocationResult(DeviceLocationStatus.Unavailable);
        }
    }
}
