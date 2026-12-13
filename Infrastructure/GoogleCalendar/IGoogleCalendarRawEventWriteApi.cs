using Google.Apis.Calendar.v3.Data;

namespace Infrastructure;

public interface IGoogleCalendarRawEventWriteApi
{
    Task<Event> InsertAsync(Event body);

    Task<Event> UpdateAsync(Event body, string id);

    Task DeleteAsync(string id, string eTag);
}
