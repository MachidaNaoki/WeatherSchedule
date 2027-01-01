using Domain;

namespace Application;

public static class ScheduleLocationGrouping
{
    private static readonly IReadOnlyDictionary<DateOnly, WeatherCondition> EmptyWeathersByDate = new Dictionary<DateOnly, WeatherCondition>();

    public static GroupedSchedules Group(
        ScheduleOutlines? noLocationSchedules,
        LocationGroupedScheduleOutlines locatedSchedules,
        IReadOnlyDictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>> weathersByLocation)
    {
        var schedulesByLocation = locatedSchedules.Groups.ToDictionary(
            pair => pair.Key,
            pair => ScheduleSummaryOrdering.Order(pair.Value.Outlines.Select(outline =>
                ScheduleSummary.Create(outline, weathersByLocation.GetValueOrDefault(pair.Key, EmptyWeathersByDate)))));

        var registeredNames = weathersByLocation.Keys;
        var unregisteredNames = schedulesByLocation.Keys.Except(registeredNames);

        var registeredGroups = SortByName(registeredNames)
            .Select(name => new RegisteredLocationWeatherSchedules(name, schedulesByLocation[name], weathersByLocation[name]))
            .ToList();

        var unregisteredGroups = SortByName(unregisteredNames)
            .Select(name => new UnregisteredLocationSchedules(name, schedulesByLocation[name]))
            .ToList();
        if (noLocationSchedules is not null)
        {
            var noLocationList = ScheduleSummaryOrdering.Order(noLocationSchedules.Outlines.Select(outline => ScheduleSummary.Create(outline, EmptyWeathersByDate)));
            unregisteredGroups.Insert(0, new UnregisteredLocationSchedules(null, noLocationList));
        }

        return new GroupedSchedules(registeredGroups, unregisteredGroups);
    }

    private static IEnumerable<LocationName> SortByName(IEnumerable<LocationName> names)
        => names.OrderBy(name => name.Value, StringComparer.Ordinal);
}
