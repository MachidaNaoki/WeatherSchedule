using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingGetSchedulesGroupedByLocationUseCase(IGetSchedulesGroupedByLocationUseCase inner, ILogger<LoggingGetSchedulesGroupedByLocationUseCase> logger) : IGetSchedulesGroupedByLocationUseCase
{
    public Task<GroupedSchedules> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(GetSchedulesGroupedByLocationUseCase), () => inner.ExecuteAsync(period, cancellationToken));
}
