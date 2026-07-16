using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Services;

public interface IWeatherAlertNotificationService
{
    string AvailabilityMessage { get; }

    Task ShowNewAlertsAsync(
        string providerId,
        WeatherAlertSet? weatherAlerts,
        CancellationToken cancellationToken = default);
}
