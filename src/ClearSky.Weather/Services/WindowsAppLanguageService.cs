using ClearSky.Weather.Core.Localization;
using Microsoft.Windows.Globalization;
using Windows.System.UserProfile;

namespace ClearSky.Weather.Services;

public sealed class WindowsAppLanguageService : IAppLanguageService
{
    private AppLanguagePreference _preference;

    public WindowsAppLanguageService(IAppPreferencesService preferencesService)
    {
        _preference = preferencesService.Load().Language;
    }

    public AppLanguagePreference Preference => _preference;

    public string EffectiveLanguageTag => ResolveLanguageTag(_preference);

    public string WeatherApiLanguage => IsChinese(EffectiveLanguageTag) ? "zh" : "en";

    public string ReverseGeocodingLanguage =>
        IsChinese(EffectiveLanguageTag) ? "zh-Hans" : "en";

    public string Localize(string simplifiedChinese, string english) =>
        IsChinese(EffectiveLanguageTag) ? simplifiedChinese : english;

    public void Apply(AppLanguagePreference preference)
    {
        _preference = preference;
        ApplyPrimaryLanguageOverride(preference);
    }

    public static void ApplyPrimaryLanguageOverride(AppLanguagePreference preference) =>
        ApplicationLanguages.PrimaryLanguageOverride = preference switch
        {
            AppLanguagePreference.SimplifiedChinese => "zh-CN",
            AppLanguagePreference.English => "en-US",
            _ => string.Empty,
        };

    private static string ResolveLanguageTag(AppLanguagePreference preference) => preference switch
    {
        AppLanguagePreference.SimplifiedChinese => "zh-CN",
        AppLanguagePreference.English => "en-US",
        _ => GetSystemLanguageTag(),
    };

    private static string GetSystemLanguageTag()
    {
        var languages = GlobalizationPreferences.Languages;
        return languages.Count > 0 ? languages[0] : "en-US";
    }

    private static bool IsChinese(string languageTag) =>
        languageTag.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
}
