using Application;
using static Infrastructure.ScheduleRecordReader;

namespace Infrastructure;

public sealed class EfCoreWeatherWarningTargetQueryService(ILocalDbContext dbContext) : IWeatherWarningTargetQueryService
{
    public async Task<WeatherWarningTargetSchedules> GetAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        // ここでの絞り込みは、取得する件数を減らすためのもの。対象にするかはScheduleWarningTargetAssemblerが決める
        var schedules = dbContext.ScheduleRecords
            .Where(schedule => schedule.Location != null && schedule.WarningConditionsJson != null);
        var rows = await ListWithLocationAsync(dbContext, schedules, period, cancellationToken);

        return new WeatherWarningTargetSchedules(
            new WeatherWarningTargets(Assemble(rows.Where(row => row.Location is not null)), ToCoordinates(rows)),
            Assemble(rows.Where(row => row.Location is null)));
    }

    private static LocationGroupedScheduleWarningTargets Assemble(IEnumerable<ScheduleWithLocation> rows)
        => ScheduleWarningTargetAssembler.Assemble(rows
            .Select(row => row.Schedule)
            .Select(r => new ScheduleWarningSource(ToTitle(r), ToPeriod(r), ToLocation(r), ToWarningConditions(r)))
            .ToList());
}
