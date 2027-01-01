using Domain;

namespace Application;

public sealed class UpdateScheduleUseCase(IScheduleRepository repository)
{
    public async Task<UpdateScheduleResult> ExecuteAsync(ScheduleIdentity identity, ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description, WeatherWarningConditions? warningConditions)
        => (await repository.LoadAsync(identity)) switch
        {
            Schedule schedule => await SaveAsync(schedule, title, period, location, description, warningConditions),
            ScheduleLoadChangedByOthers => new UpdateScheduleChangedByOthers(),
        };

    private async Task<UpdateScheduleResult> SaveAsync(Schedule schedule, ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description, WeatherWarningConditions? warningConditions)
    {
        schedule.Update(title, period, location, description, warningConditions);

        return (await repository.SaveAsync(schedule)) switch
        {
            ScheduleSaveSucceeded => new UpdateScheduleSucceeded(),
            ScheduleSaveChangedByOthers => new UpdateScheduleChangedByOthers(),
        };
    }
}

public sealed record UpdateScheduleSucceeded;

public sealed record UpdateScheduleChangedByOthers;

public union UpdateScheduleResult(UpdateScheduleSucceeded, UpdateScheduleChangedByOthers);
