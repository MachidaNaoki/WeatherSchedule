using Application;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// 予定のテーブルの行からDomain型への変換と、期間を指定した取得。予定を読む複数のRepositoryとQueryServiceが委譲して共有する
internal static class ScheduleRecordReader
{
    // 予定と場所が同じDBにあるため、座標も1回のQueryで取得する。場所が無いか未登録の予定は、Locationがnullになる
    internal static async Task<IReadOnlyList<ScheduleWithLocation>> ListWithLocationAsync(
        ILocalDbContext dbContext, IQueryable<ScheduleRecord> schedules, ScheduleRetrievalPeriod period, CancellationToken cancellationToken)
    {
        // DBでは日付だけで絞り込む。0時ちょうどに終わる予定を前日までとする規則はSchedulePeriod.LastDateが持つため、取得した後に確かめる
        var rows = await schedules
            .AsNoTracking()
            .Where(schedule => schedule.StartDate <= period.LastDate && schedule.EndDate >= period.StartDate)
            .LeftJoin(
                dbContext.LocationMasterRecords,
                schedule => schedule.Location,
                location => location.Name,
                (schedule, location) => new ScheduleWithLocation(schedule, location))
            .ToListAsync(cancellationToken);
        return rows.Where(row => ToPeriod(row.Schedule).LastDate >= period.StartDate).ToList();
    }

    internal static IReadOnlyDictionary<LocationName, GeoCoordinate> ToCoordinates(IEnumerable<ScheduleWithLocation> rows)
        => rows
            .Select(row => row.Location)
            .OfType<LocationMasterRecord>()
            .DistinctBy(location => location.Name)
            .ToDictionary(location => new LocationName(location.Name), location => new GeoCoordinate(location.Latitude, location.Longitude));

    internal static ScheduleIdentity ToIdentity(ScheduleRecord record)
        => new(new ScheduleId(record.Id), ToVersion(record));

    internal static string ToVersion(ScheduleRecord record) => record.Version.ToString();

    internal static ScheduleTitle? ToTitle(ScheduleRecord record)
        => record.Title is null ? null : new ScheduleTitle(record.Title);

    internal static SchedulePeriod ToPeriod(ScheduleRecord record)
        => new(new ScheduleStartDate(record.StartDate), record.EndDate, new ScheduleTimeRange(record.StartTime, record.EndTime));

    internal static LocationName? ToLocation(ScheduleRecord record)
        => record.Location is null ? null : new LocationName(record.Location);

    internal static ScheduleDescription ToDescription(ScheduleRecord record) => new(record.Description);

    internal static WeatherWarningConditions? ToWarningConditions(ScheduleRecord record)
        => WeatherWarningConditionsJsonMapper.FromJson(record.WarningConditionsJson);
}

// 予定と、その場所の登録内容
internal sealed record ScheduleWithLocation(ScheduleRecord Schedule, LocationMasterRecord? Location);
