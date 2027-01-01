using Application;
using Google.Apis.Calendar.v3.Data;
using static Infrastructure.GoogleCalendarEventConverter;

namespace Infrastructure;

public sealed class GoogleCalendarScheduleWarningSourceAdapter(IGoogleCalendarRawEventListApi listApi) : IScheduleWarningSourceQueryRepository
{
    public async Task<IReadOnlyList<ScheduleWarningSource>> ListAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var items = await listApi.ListAsync(period.Start, period.End, cancellationToken);
        return ExcludeRecurringEvents(items).Select(ToWarningSource).ToList();
    }

    private static ScheduleWarningSource ToWarningSource(Event calendarEvent)
        => new(
            ToTitle(calendarEvent),
            ToPeriod(calendarEvent),
            ToLocation(calendarEvent),
            ToWarningConditions(calendarEvent));
}
