using Application;
using Domain;
using Microsoft.EntityFrameworkCore;
using static Infrastructure.ScheduleRecordReader;

namespace Infrastructure;

public sealed class EfCoreScheduleDetailQueryRepository(ILocalDbContext dbContext) : IScheduleDetailQueryRepository
{
    public async Task<ScheduleDetailQueryResult> GetAsync(ScheduleId id)
    {
        var record = await dbContext.ScheduleRecords.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id.Value);
        if (record is null)
        {
            return new ScheduleDetailQueryNotFound();
        }

        return new ScheduleDetailDto(
            ToIdentity(record),
            ToTitle(record),
            ToPeriod(record),
            ToLocation(record),
            ToDescription(record),
            ToWarningConditions(record));
    }
}
