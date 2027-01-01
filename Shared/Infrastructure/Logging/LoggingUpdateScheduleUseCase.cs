using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingUpdateScheduleUseCase(IUpdateScheduleUseCase inner, ILogger<LoggingUpdateScheduleUseCase> logger) : IUpdateScheduleUseCase
{
    public Task<UpdateScheduleResult> ExecuteAsync(ScheduleIdentity identity, ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description, WeatherWarningConditions? warningConditions)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(UpdateScheduleUseCase), () => inner.ExecuteAsync(identity, title, period, location, description, warningConditions));
}
