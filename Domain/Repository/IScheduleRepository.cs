namespace Domain;

public interface IScheduleRepository
{
    Task<ScheduleLoadResult> LoadAsync(ScheduleIdentity identity);

    Task AddAsync(Schedule schedule);

    Task<ScheduleSaveResult> SaveAsync(Schedule schedule);
}

public sealed record ScheduleLoadChangedByOthers;

public union ScheduleLoadResult(Schedule, ScheduleLoadChangedByOthers);

public sealed record ScheduleSaveSucceeded;

public sealed record ScheduleSaveChangedByOthers;

public union ScheduleSaveResult(ScheduleSaveSucceeded, ScheduleSaveChangedByOthers);
