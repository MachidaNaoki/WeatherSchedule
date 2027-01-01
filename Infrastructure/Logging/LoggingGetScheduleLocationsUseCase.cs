using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingGetScheduleLocationsUseCase(IGetScheduleLocationsUseCase inner, ILogger<LoggingGetScheduleLocationsUseCase> logger) : IGetScheduleLocationsUseCase
{
    public Task<IReadOnlyList<LocationName>> ExecuteAsync()
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(GetScheduleLocationsUseCase), () => inner.ExecuteAsync());
}
