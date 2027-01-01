using Domain;

namespace Application;

public interface IGetScheduleLocationsUseCase
{
    Task<IReadOnlyList<LocationName>> ExecuteAsync();
}

public sealed class GetScheduleLocationsUseCase(IScheduleLocationQueryRepository queryRepository) : IGetScheduleLocationsUseCase
{
    public Task<IReadOnlyList<LocationName>> ExecuteAsync()
    {
        return queryRepository.GetAllAsync();
    }
}
