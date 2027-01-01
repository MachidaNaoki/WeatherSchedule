using Application;
using Domain;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public sealed class LoggingRegisterLocationMasterUseCase(IRegisterLocationMasterUseCase inner, ILogger<LoggingRegisterLocationMasterUseCase> logger) : IRegisterLocationMasterUseCase
{
    public Task<LocationMasterRegistrationResult> ExecuteAsync(LocationName locationName, GeoCoordinate coordinate)
        => UseCaseExecutionLogger.ExecuteAsync(logger, nameof(RegisterLocationMasterUseCase), () => inner.ExecuteAsync(locationName, coordinate));
}
