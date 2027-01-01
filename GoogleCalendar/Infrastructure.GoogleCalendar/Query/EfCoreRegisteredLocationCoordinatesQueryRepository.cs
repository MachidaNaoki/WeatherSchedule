using Application;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfCoreRegisteredLocationCoordinatesQueryRepository(ISharedDbContext dbContext) : IRegisteredLocationCoordinatesQueryRepository
{
    public async Task<IReadOnlyDictionary<LocationName, GeoCoordinate>> GetRegisteredCoordinatesAsync(
        IReadOnlySet<LocationName> names, CancellationToken cancellationToken = default)
    {
        var values = names.Select(name => name.Value).ToList();
        var records = await dbContext.LocationMasterRecords
            .Where(record => values.Contains(record.Name))
            .ToListAsync(cancellationToken);
        return records.ToDictionary(
            record => new LocationName(record.Name),
            record => new GeoCoordinate(record.Latitude, record.Longitude));
    }
}
