using Domain;

namespace Application;

public interface IRegisteredLocationCoordinatesQueryRepository
{
    Task<IReadOnlyDictionary<LocationName, GeoCoordinate>> GetRegisteredCoordinatesAsync(
        IReadOnlySet<LocationName> names, CancellationToken cancellationToken = default);
}
