using Google;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Util.Store;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class CachingGoogleCalendarEventApiClientTests : IDisposable
{
    private readonly IDataStore dataStore;
    private readonly string credentialsPath;
    private readonly WireMockServer server;
    private readonly DbContextOptions<WeatherScheduleDbContext> dbContextOptions;
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 10, 0, 0, TimeSpan.FromHours(9));

    private readonly List<WeatherScheduleDbContext> apiClientDbContexts = new();

    public CachingGoogleCalendarEventApiClientTests(SqliteTestDatabaseFixture fixture)
    {
        credentialsPath = Path.Combine(Path.GetTempPath(), "WeatherSchedule.Tests", $"{Guid.NewGuid():N}.json");
        Directory.CreateDirectory(Path.GetDirectoryName(credentialsPath)!);
        File.WriteAllText(credentialsPath, """
            {
              "installed": {
                "client_id": "dummy-client-id",
                "client_secret": "dummy-client-secret",
                "auth_uri": "https://accounts.google.com/o/oauth2/auth",
                "token_uri": "https://oauth2.googleapis.com/token"
              }
            }
            """);

        server = WireMockServer.Start();

        dbContextOptions = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
            .UseSqlite(fixture.Connection)
            .Options;
        fixture.ResetData();

        dataStore = new EfCoreDataStore(new TestDbContextFactory(dbContextOptions));
        dataStore.StoreAsync("user", new TokenResponse
        {
            AccessToken = "valid-access-token",
            RefreshToken = "dummy-refresh-token",
            ExpiresInSeconds = 3600,
            IssuedUtc = DateTime.UtcNow,
        }).Wait();
    }

    public void Dispose()
    {
        foreach (var apiClientDbContext in apiClientDbContexts)
        {
            apiClientDbContext.Dispose();
        }

        server.Stop();
        server.Dispose();
        if (File.Exists(credentialsPath))
        {
            File.Delete(credentialsPath);
        }
    }

    private CachingGoogleCalendarEventApiClient CreateApi()
    {
        var session = new GoogleAuthenticatedSession(credentialsPath, dataStore);
        var inner = new GoogleCalendarEventApiClient(session, baseUriOverride: $"{server.Url}/calendar/v3/");
        var apiClientDbContext = new WeatherScheduleDbContext(dbContextOptions, TimeProvider.System);
        apiClientDbContexts.Add(apiClientDbContext);
        return new CachingGoogleCalendarEventApiClient(inner, apiClientDbContext, TestTimeProvider.At(Now));
    }

    private void SeedCache(GoogleCalendarRawEventCacheRecord record)
    {
        using var dbContext = new WeatherScheduleDbContext(dbContextOptions, TimeProvider.System);
        dbContext.GoogleCalendarRawEventCacheRecords.Add(record);
        dbContext.SaveChanges();
    }

    private GoogleCalendarRawEventCacheRecord? FindCache(string id)
    {
        using var dbContext = new WeatherScheduleDbContext(dbContextOptions, TimeProvider.System);
        return dbContext.GoogleCalendarRawEventCacheRecords.SingleOrDefault(r => r.Id == id);
    }

    private static GoogleCalendarRawEventCacheRecord CreateRecord(string id, string eTag, DateTime fetchedAt) => new()
    {
        Id = id,
        ETag = eTag,
        Summary = "キャッシュされた会議",
        StartDateTimeOffset = new DateTimeOffset(2026, 11, 23, 10, 30, 0, TimeSpan.FromHours(9)),
        EndDateTimeOffset = new DateTimeOffset(2026, 11, 23, 11, 30, 0, TimeSpan.FromHours(9)),
        Location = "大阪",
        Description = "",
        FetchedAt = fetchedAt,
    };

    [Fact]
    public async Task ListAsyncは実APIを呼びその結果をキャッシュに保存する()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                kind = "calendar#events",
                items = new[]
                {
                    new { id = "event-1", etag = "etag-1", summary = "会議", start = new { dateTime = "2026-11-23T10:30:00+09:00" }, end = new { dateTime = "2026-11-23T11:30:00+09:00" } },
                },
            }));
        IGoogleCalendarRawEventListApi api = CreateApi();

        await api.ListAsync(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25));

        var cached = FindCache("event-1");
        Assert.NotNull(cached);
        Assert.Equal("etag-1", cached!.ETag);
    }

    [Fact]
    public async Task ListAsyncはキャッシュが新しくても毎回実APIを呼ぶ()
    {
        SeedCache(CreateRecord("event-1", "old-etag", Now.UtcDateTime));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new { kind = "calendar#events", items = Array.Empty<object>() }));
        IGoogleCalendarRawEventListApi api = CreateApi();

        await api.ListAsync(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25));

        Assert.Single(server.LogEntries);
    }

    [Fact]
    public async Task ListAsync_取消済みのCancellationTokenを渡すと実APIを呼ばずにOperationCanceledExceptionがスローされる()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new { kind = "calendar#events", items = Array.Empty<object>() }));
        IGoogleCalendarRawEventListApi api = CreateApi();
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => api.ListAsync(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25), cancellationTokenSource.Token));

        Assert.Empty(server.LogEntries);
    }

    [Fact]
    public async Task GetAsyncでキャッシュが無い場合実APIを呼びキャッシュに保存する()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                kind = "calendar#event",
                id = "event-1",
                etag = "etag-1",
                summary = "会議",
                start = new { dateTime = "2026-11-23T10:30:00+09:00" },
                end = new { dateTime = "2026-11-23T11:30:00+09:00" },
            }));
        IGoogleCalendarRawEventGetApi api = CreateApi();

        var result = await api.GetAsync("event-1");

        Assert.Equal("etag-1", result.ETag);
        Assert.NotNull(FindCache("event-1"));
    }

    [Fact]
    public async Task GetAsyncでキャッシュが1分以内の場合実APIを呼ばずキャッシュから返す()
    {
        SeedCache(CreateRecord("event-1", "cached-etag", Now.UtcDateTime));
        IGoogleCalendarRawEventGetApi api = CreateApi();

        var result = await api.GetAsync("event-1");

        Assert.Equal("cached-etag", result.ETag);
        Assert.Empty(server.LogEntries);
    }

    [Fact]
    public async Task GetAsyncでキャッシュが1分より古い場合実APIを呼び直しキャッシュを更新する()
    {
        SeedCache(CreateRecord("event-1", "old-etag", Now.UtcDateTime.AddMinutes(-2)));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                kind = "calendar#event",
                id = "event-1",
                etag = "fresh-etag",
                summary = "会議",
                start = new { dateTime = "2026-11-23T10:30:00+09:00" },
                end = new { dateTime = "2026-11-23T11:30:00+09:00" },
            }));
        IGoogleCalendarRawEventGetApi api = CreateApi();

        var result = await api.GetAsync("event-1");

        Assert.Equal("fresh-etag", result.ETag);
        Assert.Single(server.LogEntries);
        Assert.Equal("fresh-etag", FindCache("event-1")!.ETag);
    }

    [Fact]
    public async Task InsertAsyncで登録に成功した場合結果がキャッシュに保存される()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                kind = "calendar#event",
                id = "event-1",
                etag = "etag-1",
                summary = "会議",
                start = new { dateTime = "2026-11-23T10:30:00+09:00" },
                end = new { dateTime = "2026-11-23T11:30:00+09:00" },
            }));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await api.InsertAsync(new Google.Apis.Calendar.v3.Data.Event { Summary = "会議" });

        Assert.NotNull(FindCache("event-1"));
    }

    [Fact]
    public async Task UpdateAsyncで更新に成功した場合キャッシュが更新される()
    {
        SeedCache(CreateRecord("event-1", "old-etag", Now.UtcDateTime));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingPut())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                kind = "calendar#event",
                id = "event-1",
                etag = "new-etag",
                summary = "別の予定",
                start = new { dateTime = "2026-11-23T10:30:00+09:00" },
                end = new { dateTime = "2026-11-23T11:30:00+09:00" },
            }));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await api.UpdateAsync(new Google.Apis.Calendar.v3.Data.Event { Summary = "別の予定", ETag = "old-etag" }, "event-1");

        Assert.Equal("new-etag", FindCache("event-1")!.ETag);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(412)]
    public async Task UpdateAsyncで404か412が返った場合キャッシュが削除されGoogleApiExceptionがスローされる(int statusCode)
    {
        SeedCache(CreateRecord("event-1", "old-etag", Now.UtcDateTime));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingPut())
            .RespondWith(Response.Create().WithStatusCode(statusCode));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await Assert.ThrowsAsync<GoogleApiException>(() => api.UpdateAsync(
            new Google.Apis.Calendar.v3.Data.Event { Summary = "別の予定", ETag = "old-etag" }, "event-1"));

        Assert.Null(FindCache("event-1"));
    }

    [Fact]
    public async Task UpdateAsyncで500が返った場合GoogleApiExceptionがスローされキャッシュは変更されない()
    {
        SeedCache(CreateRecord("event-1", "old-etag", Now.UtcDateTime));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingPut())
            .RespondWith(Response.Create().WithStatusCode(500));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await Assert.ThrowsAsync<GoogleApiException>(() => api.UpdateAsync(
            new Google.Apis.Calendar.v3.Data.Event { Summary = "別の予定", ETag = "old-etag" }, "event-1"));

        Assert.Equal("old-etag", FindCache("event-1")!.ETag);
    }

    [Fact]
    public async Task DeleteAsyncで削除に成功した場合キャッシュから削除される()
    {
        SeedCache(CreateRecord("event-1", "old-etag", Now.UtcDateTime));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(204));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await api.DeleteAsync("event-1", "old-etag");

        Assert.Null(FindCache("event-1"));
    }

    [Theory]
    [InlineData(404)]
    [InlineData(412)]
    public async Task DeleteAsyncで404か412が返った場合もキャッシュが削除されGoogleApiExceptionがスローされる(int statusCode)
    {
        SeedCache(CreateRecord("event-1", "old-etag", Now.UtcDateTime));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(statusCode));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await Assert.ThrowsAsync<GoogleApiException>(() => api.DeleteAsync("event-1", "old-etag"));

        Assert.Null(FindCache("event-1"));
    }

    [Fact]
    public async Task GetAsyncで1分より古いキャッシュがあり500が返った場合GoogleApiExceptionがスローされキャッシュは変更されない()
    {
        SeedCache(CreateRecord("event-1", "old-etag", Now.UtcDateTime.AddMinutes(-2)));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(500));
        IGoogleCalendarRawEventGetApi api = CreateApi();

        await Assert.ThrowsAsync<GoogleApiException>(() => api.GetAsync("event-1"));

        Assert.Equal("old-etag", FindCache("event-1")!.ETag);
    }

    [Fact]
    public async Task DeleteAsyncで500が返った場合GoogleApiExceptionがスローされキャッシュは変更されない()
    {
        SeedCache(CreateRecord("event-1", "old-etag", Now.UtcDateTime));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(500));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await Assert.ThrowsAsync<GoogleApiException>(() => api.DeleteAsync("event-1", "old-etag"));

        Assert.Equal("old-etag", FindCache("event-1")!.ETag);
    }
}
