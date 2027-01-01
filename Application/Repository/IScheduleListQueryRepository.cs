namespace Application;

public interface IScheduleListQueryRepository
{
    Task<IReadOnlyList<ScheduleReadModel>> ListAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default);
}
