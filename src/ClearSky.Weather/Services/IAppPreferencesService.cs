using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Services;

public enum AppThemePreference
{
    System,
    Light,
    Dark,
}

public enum DailyForecastViewMode
{
    List,
    Chart,
}

public enum BackgroundMode
{
    Wallpaper,
    WeatherAnimation,
}

public enum WeatherRenderQuality
{
    Auto,
    Low,
    High,
}

public sealed record AppPreferences(
    TemperatureUnit TemperatureUnit = TemperatureUnit.Celsius,
    AppThemePreference Theme = AppThemePreference.System,
    bool RefreshOnStartup = true,
    DailyForecastViewMode DailyForecastView = DailyForecastViewMode.List,
    BackgroundMode BackgroundMode = BackgroundMode.Wallpaper,
    WeatherRenderQuality WeatherRenderQuality = WeatherRenderQuality.Auto);

public interface IAppPreferencesService
{
    AppPreferences Load();

    void Save(AppPreferences preferences);
}

public interface IAppThemeService
{
    void Apply(AppThemePreference preference);
}
