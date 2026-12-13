using Application;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfCoreRegisteredLocationCoordinatesQueryRepository(WeatherScheduleDbContext dbContext)
    : IRegisteredLocationCoordinatesQueryRepository, IRegisteredLocationCoordinateQueryRepository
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
