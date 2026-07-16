using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Services;

public enum AppThemePreference
{
    System,
    Light,
    Dark,
}

public sealed record AppPreferences(
    TemperatureUnit TemperatureUnit = TemperatureUnit.Celsius,
    AppThemePreference Theme = AppThemePreference.System,
    bool RefreshOnStartup = true);

public interface IAppPreferencesService
{
    AppPreferences Load();

    void Save(AppPreferences preferences);
}

public interface IAppThemeService
{
    void Apply(AppThemePreference preference);
}
