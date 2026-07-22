using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Rendering;

public sealed record WeatherSceneInput(
    WeatherCondition Condition,
    DateTimeOffset LocalTime,
    int HumidityPercent,
    double CloudCover,
    double VisibilityKilometers,
    double WindSpeedKilometersPerHour,
    double WindDirectionDegrees)
{
    public static WeatherSceneInput Neutral { get; } = new(
        WeatherCondition.PartlyCloudy,
        DateTimeOffset.Now,
        60,
        0.45,
        15,
        8,
        90);

    public static WeatherSceneInput FromSnapshot(WeatherSnapshot snapshot)
    {
        var details = snapshot.Current.Details;
        var cloudCover = details?.CloudCoverPercent is int percent
            ? percent / 100d
            : GetDefaultCloudCover(snapshot.Current.Condition);

        return new WeatherSceneInput(
            snapshot.Current.Condition,
            snapshot.Current.ObservedAt,
            Math.Clamp(snapshot.Current.HumidityPercent, 0, 100),
            Math.Clamp(cloudCover, 0, 1),
            Math.Max(0.2, details?.VisibilityKilometers ?? 15),
            Math.Max(0, details?.WindSpeedKilometersPerHour ?? 8),
            details?.WindDirectionDegrees ?? 90);
    }

    private static double GetDefaultCloudCover(WeatherCondition condition) => condition switch
    {
        WeatherCondition.Clear => 0.08,
        WeatherCondition.PartlyCloudy => 0.42,
        WeatherCondition.Cloudy => 0.68,
        WeatherCondition.Overcast => 0.92,
        WeatherCondition.Rain or WeatherCondition.Thunderstorm
            or WeatherCondition.Hail or WeatherCondition.FreezingRain => 0.88,
        WeatherCondition.Snow or WeatherCondition.Sleet or WeatherCondition.Cold => 0.82,
        WeatherCondition.Fog or WeatherCondition.Haze or WeatherCondition.SandDust => 0.72,
        WeatherCondition.Hot => 0.08,
        _ => 0.55,
    };
}
