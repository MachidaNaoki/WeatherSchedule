using Google.Apis.Calendar.v3.Data;

namespace Infrastructure;

public interface IGoogleCalendarRawEventListApi
{
    Task<IReadOnlyList<Event>> ListAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default);
}
