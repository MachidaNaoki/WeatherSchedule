using Domain;

namespace Application;

public sealed class RegisterLocationMasterUseCase(LocationMasterRegistrationService registrationService)
{
    public Task<LocationMasterRegistrationResult> ExecuteAsync(LocationName locationName, GeoCoordinate coordinate)
    {
        return registrationService.RegisterAsync(locationName, coordinate);
    }
}
