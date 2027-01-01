using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingGetWeatherWarningTargetsUseCase(IGetWeatherWarningTargetsUseCase inner, ILogger<LoggingGetWeatherWarningTargetsUseCase> logger) : IGetWeatherWarningTargetsUseCase
{
    public Task<GetWeatherWarningTargetsResult> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(GetWeatherWarningTargetsUseCase), () => inner.ExecuteAsync(period, cancellationToken));
}
