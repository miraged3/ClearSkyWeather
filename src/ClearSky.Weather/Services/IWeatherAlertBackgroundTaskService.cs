namespace ClearSky.Weather.Services;

public interface IWeatherAlertBackgroundTaskService
{
    Task<string> SynchronizeAsync(
        bool enabled,
        CancellationToken cancellationToken = default);
}
