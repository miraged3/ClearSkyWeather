using ClearSky.Weather.Core.Models;
using ClearSky.Weather.Core.Localization;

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

public sealed record AppPreferences(
    TemperatureUnit TemperatureUnit = TemperatureUnit.Celsius,
    AppThemePreference Theme = AppThemePreference.System,
    bool RefreshOnStartup = true,
    DailyForecastViewMode DailyForecastView = DailyForecastViewMode.List,
    AppLanguagePreference Language = AppLanguagePreference.System);

public interface IAppPreferencesService
{
    AppPreferences Load();

    void Save(AppPreferences preferences);
}

public interface IAppThemeService
{
    void Apply(AppThemePreference preference);
}
