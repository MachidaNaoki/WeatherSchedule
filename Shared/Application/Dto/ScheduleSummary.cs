using Domain;

namespace Application;

public sealed record ScheduleSummary(ScheduleTitle? Title, SchedulePeriod Period, ScheduleId ScheduleId, WeatherWarningReason? WarningReason = null)
{
    public static ScheduleSummary Create(ScheduleOutline outline, IReadOnlyDictionary<DateOnly, WeatherCondition> weathersByDate)
        => new(outline.Title, outline.Period, outline.ScheduleId, outline.WarningConditions?.FindWarningReason(weathersByDate));
}
