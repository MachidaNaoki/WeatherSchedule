using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingDeleteScheduleUseCase(IDeleteScheduleUseCase inner, ILogger<LoggingDeleteScheduleUseCase> logger) : IDeleteScheduleUseCase
{
    public Task<DeleteScheduleResult> ExecuteAsync(ScheduleIdentity identity)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(DeleteScheduleUseCase), () => inner.ExecuteAsync(identity));
}
