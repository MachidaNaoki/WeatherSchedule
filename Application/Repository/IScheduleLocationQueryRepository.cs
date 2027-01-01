using Domain;

namespace Application;

public interface IScheduleLocationQueryRepository
{
    Task<IReadOnlyList<LocationName>> GetAllAsync();
}
