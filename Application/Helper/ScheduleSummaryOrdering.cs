namespace Application;

public static class ScheduleSummaryOrdering
{
    public static IReadOnlyList<ScheduleSummary> Order(IEnumerable<ScheduleSummary> schedules)
        => schedules
            .OrderBy(schedule => schedule.Period.StartDate.Value)
            .ThenBy(schedule => schedule.Period.TimeRange.IsAllDay ? 0 : 1)
            .ThenBy(schedule => schedule.Period.TimeRange.StartTime)
            .ThenBy(schedule => schedule.ScheduleId.Value, StringComparer.Ordinal)
            .ToList();
}
