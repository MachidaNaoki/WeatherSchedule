using Application;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfCoreLocationMasterQueryRepository(WeatherScheduleDbContext dbContext) : ILocationMasterQueryRepository
{
    public async Task<IReadOnlyList<LocationMasterDto>> SearchByNameAsync(string keyword)
    {
        var records = await dbContext.LocationMasterRecords
            .Where(r => r.Name.Contains(keyword))
            .OrderBy(r => r.Name)
            .Select(r => new { r.Name, r.Latitude, r.Longitude, r.Version })
            .ToListAsync();
        return records
            .Select(r => new LocationMasterDto(new LocationMasterIdentity(new LocationName(r.Name), r.Version), new GeoCoordinate(r.Latitude, r.Longitude)))
            .ToList();
    }
}
