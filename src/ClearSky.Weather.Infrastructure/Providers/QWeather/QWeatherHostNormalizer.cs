namespace ClearSky.Weather.Infrastructure.Providers.QWeather;

public static class QWeatherHostNormalizer
{
    public static bool TryNormalize(string input, out string normalizedAddress)
    {
        normalizedAddress = string.Empty;
        var candidate = input.Trim();
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return false;
        }

        if (candidate.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            candidate = $"https://{candidate[7..]}";
        }
        else if (!candidate.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (candidate.Contains("://", StringComparison.Ordinal))
            {
                return false;
            }

            candidate = $"https://{candidate}";
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            return false;
        }

        var builder = new UriBuilder(uri)
        {
            Scheme = Uri.UriSchemeHttps,
            Port = -1,
            Query = string.Empty,
            Fragment = string.Empty,
        };
        normalizedAddress = builder.Uri.AbsoluteUri;
        return true;
    }
}
