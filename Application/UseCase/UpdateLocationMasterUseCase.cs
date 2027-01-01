using Domain;

namespace Application;

public interface IUpdateLocationMasterUseCase
{
    Task<UpdateLocationMasterResult> ExecuteAsync(LocationMasterIdentity identity, GeoCoordinate coordinate);
}

public sealed class UpdateLocationMasterUseCase(ILocationMasterRepository repository) : IUpdateLocationMasterUseCase
{
    public async Task<UpdateLocationMasterResult> ExecuteAsync(LocationMasterIdentity identity, GeoCoordinate coordinate)
        => (await repository.LoadAsync(identity)) switch
        {
            LocationMaster locationMaster => await SaveAsync(locationMaster, coordinate),
            LocationMasterLoadChangedByOthers => new UpdateLocationMasterChangedByOthers(),
        };

    private async Task<UpdateLocationMasterResult> SaveAsync(LocationMaster locationMaster, GeoCoordinate coordinate)
    {
        locationMaster.Update(coordinate);

        return (await repository.SaveAsync(locationMaster)) switch
        {
            LocationMasterSaveSucceeded => new UpdateLocationMasterSucceeded(),
            LocationMasterSaveChangedByOthers => new UpdateLocationMasterChangedByOthers(),
        };
    }
}

public sealed record UpdateLocationMasterSucceeded;

public sealed record UpdateLocationMasterChangedByOthers;

public union UpdateLocationMasterResult(UpdateLocationMasterSucceeded, UpdateLocationMasterChangedByOthers);
