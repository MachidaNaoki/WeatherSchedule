using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingGetLocationWeatherUseCase(IGetLocationWeatherUseCase inner, ILogger<LoggingGetLocationWeatherUseCase> logger) : IGetLocationWeatherUseCase
{
    public Task<IReadOnlyDictionary<DateOnly, WeatherCondition>> ExecuteAsync(
        LocationName location, IReadOnlySet<DateOnly> dates, CancellationToken cancellationToken = default)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(GetLocationWeatherUseCase), () => inner.ExecuteAsync(location, dates, cancellationToken));
}
