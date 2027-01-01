using Domain;

namespace Application;

public interface IRegisteredLocationCoordinateQueryRepository
{
    Task<RegisteredLocationCoordinateQueryResult> GetRegisteredCoordinateAsync(
        LocationName name, CancellationToken cancellationToken = default);
}

public sealed record RegisteredLocationCoordinateQueryNotFound;

public union RegisteredLocationCoordinateQueryResult(GeoCoordinate, RegisteredLocationCoordinateQueryNotFound);
