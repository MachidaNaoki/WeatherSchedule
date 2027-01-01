using Domain;

namespace Application;

public static class CoordinateDatesResolver
{
    private static readonly IReadOnlySet<DateOnly> EmptyDates = new HashSet<DateOnly>();

    public static IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> ResolveByCoordinate(
        IReadOnlyDictionary<LocationName, GeoCoordinate> locations,
        IReadOnlyDictionary<LocationName, IReadOnlySet<DateOnly>> datesByLocation)
        => locations
            .GroupBy(pair => pair.Value, pair => pair.Key)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlySet<DateOnly>)group.SelectMany(location => datesByLocation.GetValueOrDefault(location, EmptyDates)).ToHashSet());
}
