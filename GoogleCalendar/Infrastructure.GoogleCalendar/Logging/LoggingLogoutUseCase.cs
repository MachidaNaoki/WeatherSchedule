using Application;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingLogoutUseCase(ILogoutUseCase inner, ILogger<LoggingLogoutUseCase> logger) : ILogoutUseCase
{
    public Task ExecuteAsync()
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(LogoutUseCase), () => inner.ExecuteAsync());
}
