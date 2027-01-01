using Google.Apis.Calendar.v3.Data;

namespace Infrastructure;

public interface IGoogleCalendarRawEventWriteApi
{
    Task<Event> InsertAsync(Event body);

    // bodyに設定した項目だけを変え、設定していない項目は元のまま残す。
    Task<Event> UpdateAsync(Event body, string id);

    Task DeleteAsync(string id, string eTag);
}
