using Domain;

namespace Application;

public sealed class RegisterScheduleUseCase(IScheduleRepository repository)
{
    public Task ExecuteAsync(ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description)
    {
        var schedule = new Schedule(title, period, location, description);
        return repository.AddAsync(schedule);
    }
}
