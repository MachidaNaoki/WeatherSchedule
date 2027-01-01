using Domain;

namespace Application;

public static class ScheduleLocationGrouping
{
    private static readonly IReadOnlyDictionary<DateOnly, WeatherCondition> EmptyWeathersByDate = new Dictionary<DateOnly, WeatherCondition>();

    public static GroupedSchedules Group(
        LocationGroupedSchedules schedules,
        IReadOnlyDictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>> weathersByLocation)
    {
        var registeredGroups = schedules.Registered.Schedules.Groups
            .Select(group => (Group: group, Weathers: weathersByLocation[group.LocationName]))
            .Select(item => new RegisteredLocationWeatherSchedules(item.Group.LocationName, Summarize(item.Group.Schedules, item.Weathers), item.Weathers))
            .ToList();

        var unregisteredGroups = schedules.Unregistered.Groups
            .Select(group => new UnregisteredLocationSchedules(group.LocationName, Summarize(group.Schedules, EmptyWeathersByDate)))
            .ToList();
        if (schedules.NoLocation is not null)
        {
            unregisteredGroups.Insert(0, new UnregisteredLocationSchedules(null, Summarize(schedules.NoLocation, EmptyWeathersByDate)));
        }

        return new GroupedSchedules(registeredGroups, unregisteredGroups);
    }

    private static IReadOnlyList<ScheduleSummary> Summarize(ScheduleOutlines schedules, IReadOnlyDictionary<DateOnly, WeatherCondition> weathers)
        => schedules.Outlines.Select(outline => ScheduleSummary.Create(outline, weathers)).ToList();
}
