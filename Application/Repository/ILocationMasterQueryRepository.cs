namespace Application;

public interface ILocationMasterQueryRepository
{
    Task<IReadOnlyList<LocationMasterDto>> SearchByNameAsync(string keyword);
}
