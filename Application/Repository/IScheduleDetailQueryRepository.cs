using Domain;

namespace Application;

public interface IScheduleDetailQueryRepository
{
    Task<ScheduleDetailQueryResult> GetAsync(ScheduleId id);
}

public sealed record ScheduleDetailQueryNotFound;

public union ScheduleDetailQueryResult(ScheduleDetailDto, ScheduleDetailQueryNotFound);
