using Domain;

namespace Application;

public interface IDeleteLocationMasterUseCase
{
    Task<DeleteLocationMasterResult> ExecuteAsync(LocationMasterIdentity identity);
}

public sealed class DeleteLocationMasterUseCase(ILocationMasterRepository repository) : IDeleteLocationMasterUseCase
{
    public async Task<DeleteLocationMasterResult> ExecuteAsync(LocationMasterIdentity identity)
        => (await repository.LoadAsync(identity)) switch
        {
            LocationMaster locationMaster => await SaveAsync(locationMaster),
            LocationMasterLoadChangedByOthers => new DeleteLocationMasterChangedByOthers(),
        };

    private async Task<DeleteLocationMasterResult> SaveAsync(LocationMaster locationMaster)
    {
        locationMaster.Delete();

        return (await repository.SaveAsync(locationMaster)) switch
        {
            LocationMasterSaveSucceeded => new DeleteLocationMasterSucceeded(),
            LocationMasterSaveChangedByOthers => new DeleteLocationMasterChangedByOthers(),
        };
    }
}

public sealed record DeleteLocationMasterSucceeded;

public sealed record DeleteLocationMasterChangedByOthers;

public union DeleteLocationMasterResult(DeleteLocationMasterSucceeded, DeleteLocationMasterChangedByOthers);
