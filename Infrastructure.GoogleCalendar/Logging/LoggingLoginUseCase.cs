using Application;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingLoginUseCase(ILoginUseCase inner, ILogger<LoggingLoginUseCase> logger) : ILoginUseCase
{
    public Task<LoginResult> ExecuteAsync(CancellationToken cancellationToken)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(LoginUseCase), () => inner.ExecuteAsync(cancellationToken));
}
