using Domain;

namespace Application;

public static class ScheduleOutlineAssembler
{
    public static (ScheduleOutlines? NoLocationSchedules, LocationGroupedScheduleOutlines LocatedSchedules) Assemble(IReadOnlyList<ScheduleReadModel> items)
    {
        var lookup = items.ToLookup(item => item.Location is null);

        var noLocationItems = lookup[true].Select(ToOutline).ToList();
        var noLocationSchedules = noLocationItems.Count > 0 ? new ScheduleOutlines(noLocationItems) : null;

        var locatedGroups = lookup[false]
            .GroupBy(item => item.Location!)
            .ToDictionary(group => group.Key, group => new ScheduleOutlines(group.Select(ToOutline)));

        return (noLocationSchedules, new LocationGroupedScheduleOutlines(locatedGroups));
    }

    private static ScheduleOutline ToOutline(ScheduleReadModel item)
        => new(item.Id, item.Title, item.Period, item.WarningConditions is null ? null : DateWarningConditions.Create(item.Period, item.WarningConditions));
}
