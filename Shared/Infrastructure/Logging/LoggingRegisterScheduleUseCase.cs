using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingRegisterScheduleUseCase(IRegisterScheduleUseCase inner, ILogger<LoggingRegisterScheduleUseCase> logger) : IRegisterScheduleUseCase
{
    public Task ExecuteAsync(ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description, WeatherWarningConditions? warningConditions)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(RegisterScheduleUseCase), () => inner.ExecuteAsync(title, period, location, description, warningConditions));
}
