namespace Application;

public sealed class SearchLocationMastersUseCase(ILocationMasterQueryRepository queryRepository)
{
    public Task<IReadOnlyList<LocationMasterDto>> ExecuteAsync(string keyword)
    {
        return queryRepository.SearchByNameAsync(keyword);
    }
}
