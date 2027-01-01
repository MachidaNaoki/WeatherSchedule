using Domain;

namespace Application;

public static class LocationWeatherResolver
{
    public static IReadOnlyDictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>> ResolveByLocation(
        IReadOnlyDictionary<LocationName, GeoCoordinate> locations,
        IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>> weathersByCoordinate)
        => locations.ToDictionary(
            pair => pair.Key,
            pair => weathersByCoordinate.TryGetValue(pair.Value, out var weathers) ? weathers : new Dictionary<DateOnly, WeatherCondition>());
}
