using Application;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingSearchLocationMastersUseCase(ISearchLocationMastersUseCase inner, ILogger<LoggingSearchLocationMastersUseCase> logger) : ISearchLocationMastersUseCase
{
    public Task<IReadOnlyList<LocationMasterDto>> ExecuteAsync(string keyword)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(SearchLocationMastersUseCase), () => inner.ExecuteAsync(keyword));
}
