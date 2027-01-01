using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingUpdateLocationMasterUseCase(IUpdateLocationMasterUseCase inner, ILogger<LoggingUpdateLocationMasterUseCase> logger) : IUpdateLocationMasterUseCase
{
    public Task<UpdateLocationMasterResult> ExecuteAsync(LocationMasterIdentity identity, GeoCoordinate coordinate)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(UpdateLocationMasterUseCase), () => inner.ExecuteAsync(identity, coordinate));
}
