using ClearSky.Weather.Core.Models;

namespace ClearSky.Weather.Services;

public sealed record WeatherBackgroundState(
    WeatherCondition Condition,
    DateTimeOffset LocalTime)
{
    public static WeatherBackgroundState Neutral { get; } = new(
        WeatherCondition.Unknown,
        DateTimeOffset.Now);

    public static WeatherBackgroundState FromSnapshot(WeatherSnapshot snapshot) =>
        new(snapshot.Current.Condition, snapshot.Current.ObservedAt);
}
