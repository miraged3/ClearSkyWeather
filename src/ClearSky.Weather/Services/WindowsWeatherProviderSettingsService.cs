using System.Runtime.InteropServices;
using ClearSky.Weather.Infrastructure.Providers;
using ClearSky.Weather.Infrastructure.Providers.QWeather;
using ClearSky.Weather.Core.Localization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Windows.Foundation.Collections;
using Windows.Security.Credentials;
using Windows.Storage;

namespace ClearSky.Weather.Services;

public sealed class WindowsWeatherProviderSettingsService(
    IConfiguration configuration,
    IOptions<QWeatherOptions> qWeatherOptions,
    IAppLanguageService languageService) : IWeatherProviderSettingsService
{
    private const string CredentialUserName = "qweather";
    private const string ApiKeyResource = "ClearSky.Weather.QWeather.ApiKey";

    public WeatherProviderSettings Load()
    {
        var defaults = qWeatherOptions.Value;
        var values = ApplicationData.Current.LocalSettings.Values;
        return new WeatherProviderSettings(
            NormalizeProviderId(GetString(
                values,
                "Weather.DefaultProvider",
                configuration["WeatherProviders:DefaultProvider"] ?? "open-meteo")),
            new QWeatherRuntimeSettings(
                GetBoolean(values, "QWeather.Enabled", defaults.Enabled),
                GetString(values, "QWeather.BaseAddress", defaults.BaseAddress),
                ReadSecret(ApiKeyResource, defaults.ApiKey),
                languageService.WeatherApiLanguage,
                defaults.RequestTimeout,
                defaults.HourlyForecastHours,
                defaults.DailyForecastDays),
            GetBoolean(values, "Weather.AlertNotificationsEnabled", false));
    }

    public void Save(WeatherProviderSettings settings)
    {
        var values = ApplicationData.Current.LocalSettings.Values;
        values["Weather.DefaultProvider"] = settings.DefaultProviderId;
        values["QWeather.Enabled"] = settings.QWeather.Enabled;
        values["QWeather.BaseAddress"] = settings.QWeather.BaseAddress;
        values["QWeather.Language"] = settings.QWeather.Language;
        values["Weather.AlertNotificationsEnabled"] = settings.WeatherAlertNotificationsEnabled;
        SaveSecret(ApiKeyResource, settings.QWeather.ApiKey);
    }

    private static string ReadSecret(string resource, string fallback)
    {
        try
        {
            var credential = new PasswordVault().Retrieve(resource, CredentialUserName);
            credential.RetrievePassword();
            return credential.Password;
        }
        catch (COMException)
        {
            return fallback;
        }
    }

    private static void SaveSecret(string resource, string secret)
    {
        var passwordVault = new PasswordVault();
        RemoveSecret(passwordVault, resource);
        if (!string.IsNullOrWhiteSpace(secret))
        {
            passwordVault.Add(new PasswordCredential(resource, CredentialUserName, secret));
        }
    }

    private static void RemoveSecret(PasswordVault passwordVault, string resource)
    {
        try
        {
            passwordVault.Remove(passwordVault.Retrieve(resource, CredentialUserName));
        }
        catch (COMException)
        {
        }
    }

    private static string GetString(IPropertySet values, string key, string fallback) =>
        values.TryGetValue(key, out var value) && value is string text ? text : fallback;

    private static bool GetBoolean(IPropertySet values, string key, bool fallback) =>
        values.TryGetValue(key, out var value) && value is bool result ? result : fallback;

    private static string NormalizeProviderId(string providerId) =>
        string.Equals(providerId, "mock", StringComparison.OrdinalIgnoreCase)
            ? "open-meteo"
            : providerId;
}
