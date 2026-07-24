namespace ClearSky.Weather.Core.Localization;

public enum AppLanguagePreference
{
    System,
    SimplifiedChinese,
    English,
}

public interface IAppLanguageService
{
    AppLanguagePreference Preference { get; }

    string EffectiveLanguageTag { get; }

    string WeatherApiLanguage { get; }

    string ReverseGeocodingLanguage { get; }

    string Localize(string simplifiedChinese, string english);

    void Apply(AppLanguagePreference preference);
}
