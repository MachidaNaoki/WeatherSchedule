using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingNotifyWeatherWarningsUseCase(INotifyWeatherWarningsUseCase inner, ILogger<LoggingNotifyWeatherWarningsUseCase> logger) : INotifyWeatherWarningsUseCase
{
    public Task<NotifyWeatherWarningsResult> ExecuteAsync(WeatherWarningTargets targets, CancellationToken cancellationToken = default)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(NotifyWeatherWarningsUseCase), () => inner.ExecuteAsync(targets, cancellationToken));
}
