using System.Net;
using Application;
using Domain;
using Google;
using Google.Apis.Calendar.v3.Data;

namespace Infrastructure;

public sealed class GoogleCalendarEventAdapter(
    IGoogleCalendarRawEventListApi listApi, IGoogleCalendarRawEventGetApi getApi, IGoogleCalendarRawEventWriteApi writeApi)
    : IScheduleListQueryRepository, IScheduleDetailQueryRepository, IScheduleRepository
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string WarningConditionsPropertyKey = "weatherWarningConditions";

    // Google Calendar SDKは失敗を例外(GoogleApiException)で通知する。対象の削除済み(404)・更新済み(412)は業務上起こり得る
    // 想定内の失敗なので、ここ(外部SDKとの境目)でだけcatchして結果の型に変える。集約の読み書きでは、どちらも「他で変更された」として扱う。それ以外の失敗は想定外として、catchせずそのまま通す。

    public async Task<IReadOnlyList<ScheduleReadModel>> ListAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var items = await listApi.ListAsync(period.Start, period.End, cancellationToken);
        return ExcludeRecurringEvents(items).Select(ToReadModel).ToList();
    }

    // 繰り返し予定は未対応のため意図的に除外する
    private static IEnumerable<Event> ExcludeRecurringEvents(IEnumerable<Event> items)
        => items.Where(item => item.RecurringEventId is null);

    public async Task<ScheduleDetailQueryResult> GetAsync(ScheduleId id)
    {
        Event calendarEvent;
        try
        {
            calendarEvent = await getApi.GetAsync(id.Value);
        }
        catch (GoogleApiException exception) when (exception.HttpStatusCode is HttpStatusCode.NotFound)
        {
            return new ScheduleDetailQueryNotFound();
        }

        return new ScheduleDetailDto(
            ToIdentity(calendarEvent),
            ToTitle(calendarEvent),
            ToPeriod(calendarEvent),
            ToLocation(calendarEvent),
            ToDescription(calendarEvent),
            ToWarningConditions(calendarEvent));
    }

    public async Task<ScheduleLoadResult> LoadAsync(ScheduleIdentity identity)
    {
        Event calendarEvent;
        try
        {
            calendarEvent = await getApi.GetAsync(identity.Id.Value);
        }
        catch (GoogleApiException exception) when (exception.HttpStatusCode is HttpStatusCode.NotFound)
        {
            return new ScheduleLoadChangedByOthers();
        }

        // 集約のロードは、呼び出し側が持つETagの版と一致する場合だけ成功させる(書き込み時のIf-Matchと同じ楽観ロック)。
        if (calendarEvent.ETag != identity.ETag)
        {
            return new ScheduleLoadChangedByOthers();
        }

        return new Schedule(
            ToIdentity(calendarEvent),
            ToTitle(calendarEvent),
            ToPeriod(calendarEvent),
            ToLocation(calendarEvent),
            ToDescription(calendarEvent),
            ToWarningConditions(calendarEvent));
    }

    public async Task AddAsync(Schedule schedule)
    {
        await writeApi.InsertAsync(ToEvent(schedule));
    }

    public async Task<ScheduleSaveResult> SaveAsync(Schedule schedule)
        => schedule.IsDeleted ? await DeleteAsync(schedule.Identity!) : await UpdateAsync(schedule);

    private async Task<ScheduleSaveResult> UpdateAsync(Schedule schedule)
    {
        var calendarEvent = ToEvent(schedule);
        calendarEvent.ETag = schedule.Identity!.ETag;
        try
        {
            await writeApi.UpdateAsync(calendarEvent, schedule.Identity.Id.Value);
        }
        catch (GoogleApiException exception) when (exception.HttpStatusCode is HttpStatusCode.NotFound or HttpStatusCode.PreconditionFailed)
        {
            return new ScheduleSaveChangedByOthers();
        }

        return new ScheduleSaveSucceeded();
    }

    private async Task<ScheduleSaveResult> DeleteAsync(ScheduleIdentity identity)
    {
        try
        {
            await writeApi.DeleteAsync(identity.Id.Value, identity.ETag);
        }
        catch (GoogleApiException exception) when (exception.HttpStatusCode is HttpStatusCode.NotFound or HttpStatusCode.PreconditionFailed)
        {
            return new ScheduleSaveChangedByOthers();
        }

        return new ScheduleSaveSucceeded();
    }

    private static ScheduleReadModel ToReadModel(Event calendarEvent)
        => new(
            new ScheduleId(calendarEvent.Id!),
            ToTitle(calendarEvent),
            ToPeriod(calendarEvent),
            ToLocation(calendarEvent),
            ToWarningConditions(calendarEvent));

    private static ScheduleIdentity ToIdentity(Event calendarEvent)
        => new(new ScheduleId(calendarEvent.Id!), calendarEvent.ETag!);

    private static ScheduleDescription ToDescription(Event calendarEvent)
        => new(calendarEvent.Description ?? string.Empty);

    private static Event ToEvent(Schedule schedule)
    {
        var range = schedule.Period.TimeRange;
        EventDateTime start;
        EventDateTime end;
        if (range.IsAllDay)
        {
            // Google Calendarの終日予定はEnd.Dateが排他的(翌日)のため、終了日に1日足して送る。
            start = new EventDateTime { Date = schedule.Period.StartDate.Value.ToString(DateFormat) };
            end = new EventDateTime { Date = schedule.Period.EndDate.AddDays(1).ToString(DateFormat) };
        }
        else
        {
            start = new EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(schedule.Period.StartDate.Value.ToDateTime(range.StartTime!.Value)) };
            end = new EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(schedule.Period.EndDate.ToDateTime(range.EndTime!.Value)) };
        }

        var warningConditionsJson = WeatherWarningConditionsExtendedPropertyMapper.ToJson(schedule.WarningConditions);

        return new Event
        {
            Summary = schedule.Title?.Value ?? string.Empty,
            Start = start,
            End = end,
            Location = schedule.Location?.Value ?? string.Empty,
            Description = schedule.Description.Value,
            ExtendedProperties = warningConditionsJson is null
                ? null
                : new Event.ExtendedPropertiesData
                {
                    Private__ = new Dictionary<string, string> { [WarningConditionsPropertyKey] = warningConditionsJson },
                },
        };
    }

    // Google Calendarのタイトル無しの予定はSummaryがnullで届くため、空と同じくタイトル無し(null)にする。
    private static ScheduleTitle? ToTitle(Event calendarEvent)
        => ScheduleTitle.Create(calendarEvent.Summary ?? string.Empty) switch
        {
            ScheduleTitle title => title,
            EmptyScheduleTitle => null,
        };

    private static LocationName? ToLocation(Event calendarEvent)
        => string.IsNullOrWhiteSpace(calendarEvent.Location) ? null : new LocationName(calendarEvent.Location);

    private static WeatherWarningConditions? ToWarningConditions(Event calendarEvent)
    {
        string? json = null;
        calendarEvent.ExtendedProperties?.Private__?.TryGetValue(WarningConditionsPropertyKey, out json);
        return WeatherWarningConditionsExtendedPropertyMapper.FromJson(json);
    }

    private static SchedulePeriod ToPeriod(Event calendarEvent)
    {
        if (calendarEvent.Start.Date is not null)
        {
            // Google Calendarの終日予定はEnd.Dateが排他的(翌日)のため、1日前にして内包的な終了日にする。
            var startDate = DateOnly.ParseExact(calendarEvent.Start.Date, DateFormat);
            var endDate = DateOnly.ParseExact(calendarEvent.End.Date!, DateFormat).AddDays(-1);
            return new SchedulePeriod(new ScheduleStartDate(startDate), endDate, new ScheduleTimeRange(null, null));
        }

        var startDateTime = calendarEvent.Start.DateTimeDateTimeOffset!.Value.DateTime;
        var endDateTime = calendarEvent.End.DateTimeDateTimeOffset!.Value.DateTime;
        return new SchedulePeriod(
            new ScheduleStartDate(DateOnly.FromDateTime(startDateTime)),
            DateOnly.FromDateTime(endDateTime),
            new ScheduleTimeRange(TimeOnly.FromDateTime(startDateTime), TimeOnly.FromDateTime(endDateTime)));
    }
}
