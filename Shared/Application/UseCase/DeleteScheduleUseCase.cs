using Domain;

namespace Application;

public interface IDeleteScheduleUseCase
{
    Task<DeleteScheduleResult> ExecuteAsync(ScheduleIdentity identity);
}

public sealed class DeleteScheduleUseCase(IScheduleRepository repository) : IDeleteScheduleUseCase
{
    public async Task<DeleteScheduleResult> ExecuteAsync(ScheduleIdentity identity)
        => (await repository.LoadAsync(identity)) switch
        {
            Schedule schedule => await SaveAsync(schedule),
            ScheduleLoadChangedByOthers => new DeleteScheduleChangedByOthers(),
        };

    private async Task<DeleteScheduleResult> SaveAsync(Schedule schedule)
    {
        schedule.Delete();

        return (await repository.SaveAsync(schedule)) switch
        {
            ScheduleSaveSucceeded => new DeleteScheduleSucceeded(),
            ScheduleSaveChangedByOthers => new DeleteScheduleChangedByOthers(),
        };
    }
}

public sealed record DeleteScheduleSucceeded;

public sealed record DeleteScheduleChangedByOthers;

public union DeleteScheduleResult(DeleteScheduleSucceeded, DeleteScheduleChangedByOthers);
