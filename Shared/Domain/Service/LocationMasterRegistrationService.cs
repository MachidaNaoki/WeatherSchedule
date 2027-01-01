namespace Domain;

public sealed class LocationMasterRegistrationService(ILocationMasterRepository repository)
{
    public async Task<LocationMasterRegistrationResult> RegisterAsync(LocationName name, GeoCoordinate coordinate)
    {
        if (await repository.ContainsAsync(name))
        {
            return new LocationMasterRegistrationDuplicateName();
        }

        var locationMaster = new LocationMaster(name, coordinate);
        await repository.AddAsync(locationMaster);
        return new LocationMasterRegistrationSucceeded();
    }
}

public sealed record LocationMasterRegistrationSucceeded;

public sealed record LocationMasterRegistrationDuplicateName;

public union LocationMasterRegistrationResult(LocationMasterRegistrationSucceeded, LocationMasterRegistrationDuplicateName);
