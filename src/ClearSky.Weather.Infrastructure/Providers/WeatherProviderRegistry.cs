using ClearSky.Weather.Core.Providers;

namespace ClearSky.Weather.Infrastructure.Providers;

public sealed class WeatherProviderRegistry(IEnumerable<IWeatherProvider> providers) : IWeatherProviderRegistry
{
    private readonly Dictionary<string, IWeatherProvider> _providers = providers
        .ToDictionary(provider => provider.ProviderId, StringComparer.OrdinalIgnoreCase);

    public IWeatherProvider GetRequired(string providerId) =>
        _providers.TryGetValue(providerId, out var provider)
            ? provider
            : throw new InvalidOperationException($"Weather provider '{providerId}' is not registered.");
}
