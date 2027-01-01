using Domain;

namespace Application;

public sealed record ScheduleSummary(ScheduleTitle? Title, SchedulePeriod Period, ScheduleId ScheduleId, bool HasWeatherWarning = false)
{
    public static ScheduleSummary Create(ScheduleOutline outline, IReadOnlyDictionary<DateOnly, WeatherCondition> weathersByDate)
    {
        var hasWeatherWarning = outline.WarningConditions?.IsTriggered(weathersByDate) ?? false;
        return new ScheduleSummary(outline.Title, outline.Period, outline.ScheduleId, hasWeatherWarning);
    }
}
