using Domain;

namespace Application;

public interface IRegisterScheduleUseCase
{
    Task ExecuteAsync(ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description, WeatherWarningConditions? warningConditions);
}

public sealed class RegisterScheduleUseCase(IScheduleRepository repository) : IRegisterScheduleUseCase
{
    public Task ExecuteAsync(ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description, WeatherWarningConditions? warningConditions)
    {
        var schedule = new Schedule(title, period, location, description, warningConditions);
        return repository.AddAsync(schedule);
    }
}
