using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingGetScheduleUseCase(IGetScheduleUseCase inner, ILogger<LoggingGetScheduleUseCase> logger) : IGetScheduleUseCase
{
    public Task<GetScheduleResult> ExecuteAsync(ScheduleId id)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(GetScheduleUseCase), () => inner.ExecuteAsync(id));
}
