using Domain;
using Google.Apis.Calendar.v3.Data;

namespace Infrastructure;

// Google Calendarの予定(Raw Event)からDomain型への変換。予定を読む複数のAdapterが委譲して共有する。
internal static class GoogleCalendarEventConverter
{
    internal const string DateFormat = "yyyy-MM-dd";
    internal const string WarningConditionsPropertyKey = "weatherWarningConditions";

    // 繰り返し予定は未対応のため意図的に除外する
    internal static IEnumerable<Event> ExcludeRecurringEvents(IEnumerable<Event> items)
        => items.Where(item => item.RecurringEventId is null);

    // Google Calendarのタイトル無しの予定はSummaryがnullで届くため、空と同じくタイトル無し(null)にする。
    internal static ScheduleTitle? ToTitle(Event calendarEvent)
        => ScheduleTitle.Create(calendarEvent.Summary ?? string.Empty) switch
        {
            ScheduleTitle title => title,
            EmptyScheduleTitle => null,
        };

    internal static LocationName? ToLocation(Event calendarEvent)
        => string.IsNullOrWhiteSpace(calendarEvent.Location) ? null : new LocationName(calendarEvent.Location);

    internal static WeatherWarningConditions? ToWarningConditions(Event calendarEvent)
    {
        string? json = null;
        calendarEvent.ExtendedProperties?.Private__?.TryGetValue(WarningConditionsPropertyKey, out json);
        return WeatherWarningConditionsExtendedPropertyMapper.FromJson(json);
    }

    internal static SchedulePeriod ToPeriod(Event calendarEvent)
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
