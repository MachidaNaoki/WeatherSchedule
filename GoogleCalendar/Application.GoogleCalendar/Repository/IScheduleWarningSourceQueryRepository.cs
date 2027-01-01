namespace Application;

public interface IScheduleWarningSourceQueryRepository
{
    Task<IReadOnlyList<ScheduleWarningSource>> ListAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default);
}
