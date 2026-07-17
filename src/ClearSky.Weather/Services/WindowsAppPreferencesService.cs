using ClearSky.Weather.Core.Models;
using Windows.Foundation.Collections;
using Windows.Storage;

namespace ClearSky.Weather.Services;

public sealed class WindowsAppPreferencesService : IAppPreferencesService
{
    public AppPreferences Load()
    {
        var values = ApplicationData.Current.LocalSettings.Values;
        return new AppPreferences(
            GetEnum(values, "Display.TemperatureUnit", TemperatureUnit.Celsius),
            GetEnum(values, "Display.Theme", AppThemePreference.System),
            GetBoolean(values, "Weather.RefreshOnStartup", true),
            GetEnum(values, "Display.DailyForecastView", DailyForecastViewMode.List),
            BackgroundMode.Wallpaper,
            GetEnum(values, "Display.WeatherRenderQuality", WeatherRenderQuality.Auto));
    }

    public void Save(AppPreferences preferences)
    {
        var values = ApplicationData.Current.LocalSettings.Values;
        values["Display.TemperatureUnit"] = (int)preferences.TemperatureUnit;
        values["Display.Theme"] = (int)preferences.Theme;
        values["Weather.RefreshOnStartup"] = preferences.RefreshOnStartup;
        values["Display.DailyForecastView"] = (int)preferences.DailyForecastView;
        values["Display.BackgroundMode"] = (int)BackgroundMode.Wallpaper;
        values["Display.WeatherRenderQuality"] = (int)preferences.WeatherRenderQuality;
    }

    private static TEnum GetEnum<TEnum>(
        IPropertySet values,
        string key,
        TEnum fallback)
        where TEnum : struct, Enum =>
        values.TryGetValue(key, out var value) &&
        value is int rawValue &&
        Enum.IsDefined(typeof(TEnum), rawValue)
            ? (TEnum)Enum.ToObject(typeof(TEnum), rawValue)
            : fallback;

    private static bool GetBoolean(IPropertySet values, string key, bool fallback) =>
        values.TryGetValue(key, out var value) && value is bool result ? result : fallback;
}
