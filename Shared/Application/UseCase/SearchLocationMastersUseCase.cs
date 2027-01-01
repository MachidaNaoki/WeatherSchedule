namespace Application;

public interface ISearchLocationMastersUseCase
{
    Task<IReadOnlyList<LocationMasterDto>> ExecuteAsync(string keyword);
}

public sealed class SearchLocationMastersUseCase(ILocationMasterQueryRepository queryRepository) : ISearchLocationMastersUseCase
{
    public Task<IReadOnlyList<LocationMasterDto>> ExecuteAsync(string keyword)
    {
        return queryRepository.SearchByNameAsync(keyword);
    }
}
