using Google.Apis.Calendar.v3.Data;

namespace Infrastructure;

public interface IGoogleCalendarRawEventGetApi
{
    Task<Event> GetAsync(string id);
}
