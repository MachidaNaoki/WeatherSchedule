namespace Domain;

public interface ILocationMasterRepository
{
    Task AddAsync(LocationMaster locationMaster);
    Task<LocationMasterSaveResult> SaveAsync(LocationMaster locationMaster);
    Task<bool> ContainsAsync(LocationName name);
    Task<LocationMasterLoadResult> LoadAsync(LocationMasterIdentity identity);
}

public sealed record LocationMasterLoadChangedByOthers;

public union LocationMasterLoadResult(LocationMaster, LocationMasterLoadChangedByOthers);

public sealed record LocationMasterSaveSucceeded;

public sealed record LocationMasterSaveChangedByOthers;

public union LocationMasterSaveResult(LocationMasterSaveSucceeded, LocationMasterSaveChangedByOthers);
