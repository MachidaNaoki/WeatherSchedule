using Domain;

namespace Application;

public sealed record ScheduleSummary(ScheduleTitle? Title, SchedulePeriod Period, ScheduleId ScheduleId);
