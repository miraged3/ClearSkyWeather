using ClearSky.Weather.Rendering;

namespace ClearSky.Weather.Services;

public interface IWeatherSceneStateService
{
    WeatherSceneInput Current { get; }

    WeatherSceneInput Live { get; }

    bool IsPreviewing { get; }

    event EventHandler<WeatherSceneInput>? SceneChanged;

    void Publish(WeatherSceneInput scene);

    void SetPreview(WeatherSceneInput scene);

    void ClearPreview();
}

public sealed class WeatherSceneStateService : IWeatherSceneStateService
{
    private readonly object _syncRoot = new();
    private WeatherSceneInput _current = WeatherSceneInput.Neutral;
    private WeatherSceneInput _live = WeatherSceneInput.Neutral;
    private bool _isPreviewing;

    public event EventHandler<WeatherSceneInput>? SceneChanged;

    public WeatherSceneInput Current
    {
        get
        {
            lock (_syncRoot)
            {
                return _current;
            }
        }
    }

    public WeatherSceneInput Live
    {
        get
        {
            lock (_syncRoot)
            {
                return _live;
            }
        }
    }

    public bool IsPreviewing
    {
        get
        {
            lock (_syncRoot)
            {
                return _isPreviewing;
            }
        }
    }

    public void Publish(WeatherSceneInput scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var shouldNotify = false;
        lock (_syncRoot)
        {
            _live = scene;
            if (!_isPreviewing)
            {
                _current = scene;
                shouldNotify = true;
            }
        }

        if (shouldNotify)
        {
            SceneChanged?.Invoke(this, scene);
        }
    }

    public void SetPreview(WeatherSceneInput scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        lock (_syncRoot)
        {
            _isPreviewing = true;
            _current = scene;
        }

        SceneChanged?.Invoke(this, scene);
    }

    public void ClearPreview()
    {
        WeatherSceneInput live;
        lock (_syncRoot)
        {
            _isPreviewing = false;
            _current = _live;
            live = _live;
        }

        SceneChanged?.Invoke(this, live);
    }
}
