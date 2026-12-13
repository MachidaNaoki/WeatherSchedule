using Domain;

namespace Application;

public sealed record UnregisteredLocationSchedules(LocationName? LocationName, IReadOnlyList<ScheduleSummary> Schedules);
