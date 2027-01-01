using Domain;
using Microsoft.EntityFrameworkCore;
using static Infrastructure.ScheduleRecordReader;

namespace Infrastructure;

public sealed class EfCoreScheduleRepository(ILocalDbContext dbContext) : IScheduleRepository
{
    public async Task<ScheduleLoadResult> LoadAsync(ScheduleIdentity identity)
    {
        var record = await FindCurrentRecordAsync(identity);
        if (record is null)
        {
            return new ScheduleLoadChangedByOthers();
        }

        return new Schedule(
            ToIdentity(record),
            ToTitle(record),
            ToPeriod(record),
            ToLocation(record),
            ToDescription(record),
            ToWarningConditions(record));
    }

    public async Task AddAsync(Schedule schedule)
    {
        var record = new ScheduleRecord { Id = Guid.NewGuid().ToString(), Version = 1 };
        CopyTo(record, schedule);
        dbContext.ScheduleRecords.Add(record);
        await dbContext.SaveChangesAsync();
    }

    public async Task<ScheduleSaveResult> SaveAsync(Schedule schedule)
    {
        var record = await FindCurrentRecordAsync(schedule.Identity!);
        if (record is null)
        {
            return new ScheduleSaveChangedByOthers();
        }

        if (schedule.IsDeleted)
        {
            dbContext.ScheduleRecords.Remove(record);
        }
        else
        {
            CopyTo(record, schedule);
            record.Version += 1;
        }

        await dbContext.SaveChangesAsync();
        return new ScheduleSaveSucceeded();
    }

    // 他で削除された場合も更新された場合も、呼び出し側が持つバージョンの予定はもう無いためnullになる
    private async Task<ScheduleRecord?> FindCurrentRecordAsync(ScheduleIdentity identity)
    {
        var record = await dbContext.ScheduleRecords.SingleOrDefaultAsync(r => r.Id == identity.Id.Value);
        return record is not null && ToVersion(record) == identity.Version ? record : null;
    }

    private static void CopyTo(ScheduleRecord record, Schedule schedule)
    {
        record.Title = schedule.Title?.Value;
        record.StartDate = schedule.Period.StartDate.Value;
        record.StartTime = schedule.Period.TimeRange.StartTime;
        record.EndDate = schedule.Period.EndDate;
        record.EndTime = schedule.Period.TimeRange.EndTime;
        record.Location = schedule.Location?.Value;
        record.Description = schedule.Description.Value;
        record.WarningConditionsJson = WeatherWarningConditionsJsonMapper.ToJson(schedule.WarningConditions);
    }
}
