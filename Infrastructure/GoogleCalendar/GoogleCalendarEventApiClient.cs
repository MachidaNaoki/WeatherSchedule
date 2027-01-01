using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;

namespace Infrastructure;

public sealed class GoogleCalendarEventApiClient(GoogleAuthenticatedSession session, string? baseUriOverride = null)
    : IGoogleCalendarRawEventListApi, IGoogleCalendarRawEventGetApi, IGoogleCalendarRawEventWriteApi
{
    public async Task<IReadOnlyList<Event>> ListAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default)
    {
        var service = await CreateServiceAsync(cancellationToken);
        var request = service.Events.List("primary");
        request.TimeMinDateTimeOffset = new DateTimeOffset(start);
        request.TimeMaxDateTimeOffset = new DateTimeOffset(end);
        request.SingleEvents = true;
        var response = await request.ExecuteAsync(cancellationToken);
        return response.Items?.ToList() ?? new List<Event>();
    }

    public async Task<Event> GetAsync(string id)
    {
        var service = await CreateServiceAsync();
        return await service.Events.Get("primary", id).ExecuteAsync();
    }

    public async Task<Event> InsertAsync(Event body)
    {
        var service = await CreateServiceAsync();
        return await service.Events.Insert(body, "primary").ExecuteAsync();
    }

    public async Task<Event> UpdateAsync(Event body, string id)
    {
        // Events.Update(PUT)は予定全体を置き換え、bodyに無い項目(参加者・通知・色等)を消してしまうため、渡した項目だけを変えるPatchを使う。
        body.Start = ToPatchEventDateTime(body.Start);
        body.End = ToPatchEventDateTime(body.End);
        var service = await CreateServiceAsync();
        return await service.Events.Patch(body, "primary", id).ExecuteAsync();
    }

    public async Task DeleteAsync(string id, string eTag)
    {
        var service = await CreateServiceAsync();
        var request = service.Events.Delete("primary", id);
        request.ModifyRequest = httpRequest => httpRequest.Headers.TryAddWithoutValidation("If-Match", eTag);
        await request.ExecuteAsync();
    }

    private static EventDateTime? ToPatchEventDateTime(EventDateTime? source)
        => source is null ? null : new GoogleCalendarPatchEventDateTime(source);

    private async Task<CalendarService> CreateServiceAsync(CancellationToken cancellationToken = default)
    {
        var credential = await session.GetCredentialAsync(cancellationToken);
        return new CalendarService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "WeatherSchedule",
            BaseUri = baseUriOverride,
        });
    }
}
