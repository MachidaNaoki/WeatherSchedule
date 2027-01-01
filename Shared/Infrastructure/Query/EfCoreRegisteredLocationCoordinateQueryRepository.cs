using Application;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfCoreRegisteredLocationCoordinateQueryRepository(ISharedDbContext dbContext) : IRegisteredLocationCoordinateQueryRepository
{
    public async Task<RegisteredLocationCoordinateQueryResult> GetRegisteredCoordinateAsync(
        LocationName name, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.LocationMasterRecords
            .FirstOrDefaultAsync(record => record.Name == name.Value, cancellationToken);
        return record is null
            ? new RegisteredLocationCoordinateQueryNotFound()
            : new GeoCoordinate(record.Latitude, record.Longitude);
    }
}
