using Domain;

namespace Application;

public sealed record ScheduleOutline(ScheduleId ScheduleId, ScheduleTitle? Title, SchedulePeriod Period, DateWarningConditions? WarningConditions);
