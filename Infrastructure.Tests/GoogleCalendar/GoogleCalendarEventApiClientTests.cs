using System.Text.Json;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Util.Store;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace Infrastructure.Tests;

[Collection("Database")]
public class GoogleCalendarEventApiClientTests : IDisposable
{
    private readonly IDataStore dataStore;
    private readonly string credentialsPath;
    private readonly WireMockServer server;

    public GoogleCalendarEventApiClientTests(SqliteTestDatabaseFixture fixture)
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

        var dbContextOptions = new DbContextOptionsBuilder<WeatherScheduleDbContext>()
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

        server = WireMockServer.Start();
    }

    public void Dispose()
    {
        server.Stop();
        server.Dispose();
        if (File.Exists(credentialsPath))
        {
            File.Delete(credentialsPath);
        }
    }

    private GoogleCalendarEventApiClient CreateApi()
    {
        var session = new GoogleAuthenticatedSession(credentialsPath, dataStore);
        return new GoogleCalendarEventApiClient(session, baseUriOverride: $"{server.Url}/calendar/v3/");
    }

    [Fact]
    public async Task ListAsyncを呼ぶと指定期間のEventがCalendarAPIから生のまま取得される()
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

        var result = await api.ListAsync(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25));

        var item = Assert.Single(result);
        Assert.Equal("event-1", item.Id);
        Assert.Equal("etag-1", item.ETag);
        Assert.Equal("会議", item.Summary);
    }

    [Fact]
    public async Task ListAsyncでは繰り返し予定のインスタンスも結果に含まれる()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                kind = "calendar#events",
                items = new object[]
                {
                    new { id = "event-1", etag = "etag-1", summary = "通常の会議", start = new { dateTime = "2026-11-23T10:30:00+09:00" }, end = new { dateTime = "2026-11-23T11:30:00+09:00" } },
                    new { id = "event-2", etag = "etag-2", summary = "繰り返しの会議", recurringEventId = "abc123", start = new { dateTime = "2026-11-23T13:00:00+09:00" }, end = new { dateTime = "2026-11-23T14:00:00+09:00" } },
                },
            }));
        IGoogleCalendarRawEventListApi api = CreateApi();

        var result = await api.ListAsync(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25));

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task ListAsyncでCalendarAPIの応答が複数のページに分かれている場合すべてのページのEventが取得される()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events").UsingGet()
                .WithParam("pageToken", MatchBehaviour.RejectOnMatch))
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                kind = "calendar#events",
                nextPageToken = "page-2",
                items = new[]
                {
                    new { id = "event-1", etag = "etag-1", summary = "1ページ目の会議", start = new { dateTime = "2026-11-23T10:30:00+09:00" }, end = new { dateTime = "2026-11-23T11:30:00+09:00" } },
                },
            }));
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events").UsingGet()
                .WithParam("pageToken", "page-2"))
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                kind = "calendar#events",
                items = new[]
                {
                    new { id = "event-2", etag = "etag-2", summary = "2ページ目の会議", start = new { dateTime = "2026-11-24T10:30:00+09:00" }, end = new { dateTime = "2026-11-24T11:30:00+09:00" } },
                },
            }));
        IGoogleCalendarRawEventListApi api = CreateApi();

        var result = await api.ListAsync(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25));

        Assert.Equal(["event-1", "event-2"], result.Select(item => item.Id));
    }

    [Fact]
    public async Task ListAsyncで指定した期間がCalendarAPIのtimeMinとtimeMaxとして送信される()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new { kind = "calendar#events", items = Array.Empty<object>() }));
        IGoogleCalendarRawEventListApi api = CreateApi();

        await api.ListAsync(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25));

        var logEntry = Assert.Single(server.LogEntries);
        Assert.NotNull(logEntry.RequestMessage);
        var rawQuery = Uri.UnescapeDataString(logEntry.RequestMessage.RawQuery ?? string.Empty);
        Assert.Contains("2026-11-23", rawQuery);
        Assert.Contains("2026-11-25", rawQuery);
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
    public async Task GetAsyncを呼ぶと指定したIdのEventが生のまま取得される()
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

        Assert.Equal("event-1", result.Id);
        Assert.Equal("etag-1", result.ETag);
    }

    [Fact]
    public async Task InsertAsyncを呼ぶとEventの新規登録がCalendarAPIに送信される()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events").UsingPost()
                .WithBody(body => body != null && body.Contains("会議")))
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

        var result = await api.InsertAsync(new Google.Apis.Calendar.v3.Data.Event
        {
            Summary = "会議",
            Start = new Google.Apis.Calendar.v3.Data.EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 10, 30, 0, TimeSpan.FromHours(9)) },
            End = new Google.Apis.Calendar.v3.Data.EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 11, 30, 0, TimeSpan.FromHours(9)) },
        });

        Assert.Equal("event-1", result.Id);
        Assert.Equal("etag-1", result.ETag);
    }

    [Fact]
    public async Task UpdateAsyncを呼ぶとEventの更新がCalendarAPIにPATCHで送信される()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingPatch()
                .WithBody(body => body != null && body.Contains("別の予定")))
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new
            {
                kind = "calendar#event",
                id = "event-1",
                etag = "etag-2",
                summary = "別の予定",
                start = new { dateTime = "2026-11-23T10:30:00+09:00" },
                end = new { dateTime = "2026-11-23T11:30:00+09:00" },
            }));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        var result = await api.UpdateAsync(
            new Google.Apis.Calendar.v3.Data.Event
            {
                Summary = "別の予定",
                ETag = "etag-1",
                Start = new Google.Apis.Calendar.v3.Data.EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 10, 30, 0, TimeSpan.FromHours(9)) },
                End = new Google.Apis.Calendar.v3.Data.EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 11, 30, 0, TimeSpan.FromHours(9)) },
            },
            "event-1");

        Assert.Equal("etag-2", result.ETag);
    }

    [Fact]
    public async Task UpdateAsyncを呼ぶとETagがIfMatchヘッダーとして送信される()
    {
        SetupUpdateResponse();
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await api.UpdateAsync(
            new Google.Apis.Calendar.v3.Data.Event
            {
                ETag = "\"etag-1\"",
                Start = new Google.Apis.Calendar.v3.Data.EventDateTime { Date = "2026-11-23" },
                End = new Google.Apis.Calendar.v3.Data.EventDateTime { Date = "2026-11-24" },
            },
            "event-1");

        var logEntry = Assert.Single(server.LogEntries);
        Assert.NotNull(logEntry.RequestMessage);
        Assert.Equal("\"etag-1\"", logEntry.RequestMessage.Headers!["If-Match"].Single());
    }

    // PATCHではstartとendの中身も既存の値と合成されるため、使わない側をnullで消さないと、終日と時刻ありを切り替えたときに両方が残る。
    [Fact]
    public async Task UpdateAsyncに終日のEventを渡すと開始と終了のdateTimeがnullで送信される()
    {
        SetupUpdateResponse();
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await api.UpdateAsync(
            new Google.Apis.Calendar.v3.Data.Event
            {
                Start = new Google.Apis.Calendar.v3.Data.EventDateTime { Date = "2026-11-23" },
                End = new Google.Apis.Calendar.v3.Data.EventDateTime { Date = "2026-11-24" },
            },
            "event-1");

        using var body = ParseSentBody();
        var start = body.RootElement.GetProperty("start");
        var end = body.RootElement.GetProperty("end");
        Assert.Equal("2026-11-23", start.GetProperty("date").GetString());
        Assert.Equal("2026-11-24", end.GetProperty("date").GetString());
        AssertSentAsNull(start, "dateTime");
        AssertSentAsNull(end, "dateTime");
    }

    [Fact]
    public async Task UpdateAsyncに時刻ありのEventを渡すと開始と終了のdateがnullで送信される()
    {
        SetupUpdateResponse();
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await api.UpdateAsync(
            new Google.Apis.Calendar.v3.Data.Event
            {
                Start = new Google.Apis.Calendar.v3.Data.EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 10, 30, 0, TimeSpan.FromHours(9)) },
                End = new Google.Apis.Calendar.v3.Data.EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 11, 30, 0, TimeSpan.FromHours(9)) },
            },
            "event-1");

        using var body = ParseSentBody();
        var start = body.RootElement.GetProperty("start");
        var end = body.RootElement.GetProperty("end");
        Assert.StartsWith("2026-11-23T10:30:00", start.GetProperty("dateTime").GetString());
        Assert.StartsWith("2026-11-23T11:30:00", end.GetProperty("dateTime").GetString());
        AssertSentAsNull(start, "date");
        AssertSentAsNull(end, "date");
    }

    // 送信内容だけを確かめるテスト用。メソッドの確認は別のテストで行うため、ここでは限定しない。
    private void SetupUpdateResponse()
        => server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1"))
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(new { kind = "calendar#event", id = "event-1", etag = "etag-2" }));

    private JsonDocument ParseSentBody()
    {
        var logEntry = Assert.Single(server.LogEntries);
        Assert.NotNull(logEntry.RequestMessage);
        Assert.NotNull(logEntry.RequestMessage.Body);
        return JsonDocument.Parse(logEntry.RequestMessage.Body);
    }

    private static void AssertSentAsNull(JsonElement parent, string propertyName)
    {
        Assert.True(parent.TryGetProperty(propertyName, out var value), $"{propertyName}が送信されていません。");
        Assert.Equal(JsonValueKind.Null, value.ValueKind);
    }

    [Fact]
    public async Task DeleteAsyncを呼ぶとEventの削除がCalendarAPIに送信される()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(204));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await api.DeleteAsync("event-1", "etag-1");

        var logEntry = Assert.Single(server.LogEntries);
        Assert.NotNull(logEntry.RequestMessage);
        Assert.Equal("DELETE", logEntry.RequestMessage.Method);
    }

    [Fact]
    public async Task DeleteAsyncを呼ぶとETagがIfMatchヘッダーとして送信される()
    {
        server.Given(Request.Create().WithPath("/calendar/v3/calendars/primary/events/event-1").UsingDelete()
                .WithHeader("If-Match", "etag-1"))
            .RespondWith(Response.Create().WithStatusCode(204));
        IGoogleCalendarRawEventWriteApi api = CreateApi();

        await api.DeleteAsync("event-1", "etag-1");

        var logEntry = Assert.Single(server.LogEntries);
        Assert.NotNull(logEntry.RequestMessage);
        Assert.Equal("etag-1", logEntry.RequestMessage.Headers!["If-Match"].Single());
    }
}
