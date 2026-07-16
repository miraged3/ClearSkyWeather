using System.Globalization;

namespace ClearSky.Weather.Core.Models;

public enum TemperatureUnit
{
    Celsius,
    Fahrenheit,
}

public static class TemperatureFormatter
{
    public static double Convert(double celsius, TemperatureUnit unit) =>
        unit == TemperatureUnit.Fahrenheit ? (celsius * 9 / 5) + 32 : celsius;

    public static string Format(double celsius, TemperatureUnit unit) =>
        $"{Convert(celsius, unit).ToString("0", CultureInfo.InvariantCulture)}°";

    public static string FormatRange(double minimumCelsius, double maximumCelsius, TemperatureUnit unit) =>
        $"{Format(minimumCelsius, unit)} / {Format(maximumCelsius, unit)}";
}
