namespace ClearSky.Weather.Services;

public interface IWeatherBackgroundStateService
{
    WeatherBackgroundState Current { get; }

    event EventHandler<WeatherBackgroundState>? BackgroundChanged;

    void Publish(WeatherBackgroundState state);
}

public sealed class WeatherBackgroundStateService : IWeatherBackgroundStateService
{
    private readonly object _syncRoot = new();
    private WeatherBackgroundState _current = WeatherBackgroundState.Neutral;

    public event EventHandler<WeatherBackgroundState>? BackgroundChanged;

    public WeatherBackgroundState Current
    {
        get
        {
            lock (_syncRoot)
            {
                return _current;
            }
        }
    }

    public void Publish(WeatherBackgroundState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        lock (_syncRoot)
        {
            _current = state;
        }

        BackgroundChanged?.Invoke(this, state);
    }
}
