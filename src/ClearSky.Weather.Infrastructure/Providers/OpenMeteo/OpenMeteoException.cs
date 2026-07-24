using System.Net;

namespace ClearSky.Weather.Infrastructure.Providers.OpenMeteo;

public sealed class OpenMeteoException(
    string message,
    HttpStatusCode? statusCode = null,
    Exception? innerException = null) : Exception(message, innerException)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;
}
