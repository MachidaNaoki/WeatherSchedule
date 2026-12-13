using Domain;

namespace Application;

public sealed class GetScheduleLocationsUseCase(IScheduleLocationQueryRepository queryRepository)
{
    public Task<IReadOnlyList<LocationName>> ExecuteAsync()
    {
        return queryRepository.GetAllAsync();
    }
}
