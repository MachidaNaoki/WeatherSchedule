using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfCoreLocationMasterRepository(WeatherScheduleDbContext dbContext) : ILocationMasterRepository
{
    public async Task AddAsync(LocationMaster locationMaster)
    {
        dbContext.LocationMasterRecords.Add(new LocationMasterRecord
        {
            Name = locationMaster.Identity.Name.Value,
            Latitude = locationMaster.Coordinate.Latitude.Value,
            Longitude = locationMaster.Coordinate.Longitude.Value,
            Version = 1,
        });
        await dbContext.SaveChangesAsync();
    }

    public async Task<LocationMasterSaveResult> SaveAsync(LocationMaster locationMaster)
    {
        var record = await dbContext.LocationMasterRecords.SingleOrDefaultAsync(r => r.Name == locationMaster.Identity.Name.Value);
        if (record is null || record.Version != locationMaster.Identity.Version)
        {
            return new LocationMasterSaveChangedByOthers();
        }

        if (locationMaster.IsDeleted)
        {
            dbContext.LocationMasterRecords.Remove(record);
        }
        else
        {
            record.Latitude = locationMaster.Coordinate.Latitude.Value;
            record.Longitude = locationMaster.Coordinate.Longitude.Value;
            record.Version += 1;
        }

        await dbContext.SaveChangesAsync();
        return new LocationMasterSaveSucceeded();
    }

    public async Task<bool> ContainsAsync(LocationName name)
    {
        return await dbContext.LocationMasterRecords.AnyAsync(r => r.Name == name.Value);
    }

    public async Task<LocationMasterLoadResult> LoadAsync(LocationMasterIdentity identity)
    {
        var record = await dbContext.LocationMasterRecords.SingleOrDefaultAsync(r => r.Name == identity.Name.Value);
        if (record is null || record.Version != identity.Version)
        {
            return new LocationMasterLoadChangedByOthers();
        }

        return LocationMaster.Load(new LocationMasterIdentity(new LocationName(record.Name), record.Version), new GeoCoordinate(record.Latitude, record.Longitude));
    }
}
