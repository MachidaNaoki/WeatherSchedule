using Domain;

namespace Application;

public sealed class UpdateScheduleUseCase(IScheduleRepository repository)
{
    public async Task<UpdateScheduleResult> ExecuteAsync(ScheduleIdentity identity, ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description)
        => (await repository.LoadAsync(identity)) switch
        {
            Schedule schedule => await SaveAsync(schedule, title, period, location, description),
            ScheduleLoadChangedByOthers => new UpdateScheduleChangedByOthers(),
        };

    private async Task<UpdateScheduleResult> SaveAsync(Schedule schedule, ScheduleTitle? title, SchedulePeriod period, LocationName? location, ScheduleDescription description)
    {
        schedule.Update(title, period, location, description);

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
