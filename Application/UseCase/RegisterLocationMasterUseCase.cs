using Domain;

namespace Application;

public interface IRegisterLocationMasterUseCase
{
    Task<LocationMasterRegistrationResult> ExecuteAsync(LocationName locationName, GeoCoordinate coordinate);
}

public sealed class RegisterLocationMasterUseCase(LocationMasterRegistrationService registrationService) : IRegisterLocationMasterUseCase
{
    public Task<LocationMasterRegistrationResult> ExecuteAsync(LocationName locationName, GeoCoordinate coordinate)
    {
        return registrationService.RegisterAsync(locationName, coordinate);
    }
}
