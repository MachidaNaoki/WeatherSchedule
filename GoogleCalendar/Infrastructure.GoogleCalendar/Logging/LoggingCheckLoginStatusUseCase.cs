using Application;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingCheckLoginStatusUseCase(ICheckLoginStatusUseCase inner, ILogger<LoggingCheckLoginStatusUseCase> logger) : ICheckLoginStatusUseCase
{
    public Task<LoginStatus> ExecuteAsync(CancellationToken cancellationToken)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(CheckLoginStatusUseCase), () => inner.ExecuteAsync(cancellationToken));
}
