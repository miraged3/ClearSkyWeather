using System.Net;

namespace ClearSky.Weather.Infrastructure.Providers.QWeather;

public sealed class QWeatherException : Exception
{
    public QWeatherException(string message, HttpStatusCode? statusCode = null, string? providerCode = null)
        : base(message)
    {
        StatusCode = statusCode;
        ProviderCode = providerCode;
    }

    public HttpStatusCode? StatusCode { get; }

    public string? ProviderCode { get; }
}
