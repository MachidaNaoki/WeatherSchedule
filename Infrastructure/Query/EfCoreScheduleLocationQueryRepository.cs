using Application;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfCoreScheduleLocationQueryRepository(WeatherScheduleDbContext dbContext) : IScheduleLocationQueryRepository
{
    public async Task<IReadOnlyList<LocationName>> GetAllAsync()
    {
        var names = await dbContext.LocationMasterRecords
            .OrderBy(r => r.Name)
            .Select(r => r.Name)
            .ToListAsync();
        return names.Select(name => new LocationName(name)).ToList();
    }
}
