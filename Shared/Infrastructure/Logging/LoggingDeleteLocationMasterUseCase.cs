using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingDeleteLocationMasterUseCase(IDeleteLocationMasterUseCase inner, ILogger<LoggingDeleteLocationMasterUseCase> logger) : IDeleteLocationMasterUseCase
{
    public Task<DeleteLocationMasterResult> ExecuteAsync(LocationMasterIdentity identity)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(DeleteLocationMasterUseCase), () => inner.ExecuteAsync(identity));
}
