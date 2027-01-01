using System.Net;
using Application;
using Domain;
using Google;
using Google.Apis.Calendar.v3.Data;
using Infrastructure;
using Moq;
using Xunit;

namespace Infrastructure.Tests;

public class GoogleCalendarEventAdapterTests
{
    private static Event CreateTimedEvent(string id, string eTag, string? summary,string? location = null, string? description = null, string? recurringEventId = null) => new()
    {
        Id = id,
        ETag = eTag,
        Summary = summary,
        Location = location,
        Description = description,
        RecurringEventId = recurringEventId,
        Start = new EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 10, 30, 0, TimeSpan.FromHours(9)) },
        End = new EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 11, 30, 0, TimeSpan.FromHours(9)) },
    };

    private static GoogleApiException CreateApiException(HttpStatusCode statusCode) => new("calendar") { HttpStatusCode = statusCode };

    private static GoogleCalendarEventAdapter CreateAdapter(
        out Mock<IGoogleCalendarRawEventListApi> listApiMock,
        out Mock<IGoogleCalendarRawEventGetApi> getApiMock,
        out Mock<IGoogleCalendarRawEventWriteApi> writeApiMock)
    {
        listApiMock = new Mock<IGoogleCalendarRawEventListApi>();
        getApiMock = new Mock<IGoogleCalendarRawEventGetApi>();
        writeApiMock = new Mock<IGoogleCalendarRawEventWriteApi>();
        return new GoogleCalendarEventAdapter(listApiMock.Object, getApiMock.Object, writeApiMock.Object);
    }

    [Fact]
    public async Task ListAsyncでは繰り返し予定のインスタンスは結果から除外される()
    {
        var adapter = CreateAdapter(out var listApiMock, out _, out _);
        listApiMock.Setup(a => a.ListAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Event>
        {
            CreateTimedEvent("event-1", "etag-1", "通常の会議"),
            CreateTimedEvent("event-2", "etag-2", "繰り返しの会議", recurringEventId: "abc123"),
        });

        var result = await adapter.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var item = Assert.Single(result);
        Assert.Equal("event-1", item.Id.Value);
    }

    [Fact]
    public async Task ListAsyncでは単日の終日予定の終了日が開始日と同じSchedulePeriodになる()
    {
        var adapter = CreateAdapter(out var listApiMock, out _, out _);
        listApiMock.Setup(a => a.ListAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Event>
        {
            new()
            {
                Id = "event-1",
                ETag = "etag-1",
                Summary = "会議",
                Start = new EventDateTime { Date = "2026-11-23" },
                End = new EventDateTime { Date = "2026-11-24" },
            },
        });

        var result = await adapter.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var item = Assert.Single(result);
        Assert.Equal(new ScheduleStartDate(new DateOnly(2026, 11, 23)), item.Period.StartDate);
        Assert.Equal(new DateOnly(2026, 11, 23), item.Period.EndDate);
    }

    [Fact]
    public async Task ListAsyncでは複数日の終日予定の終了日が1日前のSchedulePeriodになる()
    {
        var adapter = CreateAdapter(out var listApiMock, out _, out _);
        listApiMock.Setup(a => a.ListAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Event>
        {
            new()
            {
                Id = "event-1",
                ETag = "etag-1",
                Summary = "会議",
                Start = new EventDateTime { Date = "2026-11-23" },
                End = new EventDateTime { Date = "2026-11-26" },
            },
        });

        var result = await adapter.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 28)));

        var item = Assert.Single(result);
        Assert.Equal(new ScheduleStartDate(new DateOnly(2026, 11, 23)), item.Period.StartDate);
        Assert.Equal(new DateOnly(2026, 11, 25), item.Period.EndDate);
    }

    [Fact]
    public async Task ListAsyncでCalendarAPIがExtendedPropertiesを返す場合警告条件がScheduleReadModelに設定される()
    {
        var adapter = CreateAdapter(out var listApiMock, out _, out _);
        var calendarEvent = CreateTimedEvent("event-1", "etag-1", "会議");
        calendarEvent.ExtendedProperties = new Event.ExtendedPropertiesData
        {
            Private__ = new Dictionary<string, string> { ["weatherWarningConditions"] = "{\"1\":[\"snow\"]}" },
        };
        listApiMock.Setup(a => a.ListAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync(new List<Event> { calendarEvent });

        var result = await adapter.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var item = Assert.Single(result);
        Assert.NotNull(item.WarningConditions);
        var warningConditions = Assert.Single(item.WarningConditions.Conditions);
        Assert.Equal(new DayOffset(1), warningConditions.Key);
        Assert.True(warningConditions.Value.Value.SetEquals(new HashSet<WeatherCondition> { WeatherCondition.Snow }));
    }

    [Fact]
    public async Task ListAsyncでCalendarAPIがExtendedPropertiesを返さない場合警告条件がnullになる()
    {
        var adapter = CreateAdapter(out var listApiMock, out _, out _);
        listApiMock.Setup(a => a.ListAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync(new List<Event> { CreateTimedEvent("event-1", "etag-1", "会議") });

        var result = await adapter.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        Assert.Null(Assert.Single(result).WarningConditions);
    }

    [Fact]
    public async Task ListAsyncでは場所が空文字の場合Locationがnullになる()
    {
        var adapter = CreateAdapter(out var listApiMock, out _, out _);
        listApiMock.Setup(a => a.ListAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Event>
        {
            CreateTimedEvent("event-1", "etag-1", "会議", location: ""),
        });

        var result = await adapter.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var item = Assert.Single(result);
        Assert.Null(item.Location);
    }

    [Theory]
    [InlineData(null)] // Google Calendarのタイトル無しの予定
    [InlineData("")] // ScheduleTitleで空と判定される値
    public async Task ListAsyncではタイトルがnullや空の場合Titleがnullになる(string? summary)
    {
        var adapter = CreateAdapter(out var listApiMock, out _, out _);
        listApiMock.Setup(a => a.ListAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Event>
        {
            CreateTimedEvent("event-1", "etag-1", summary),
        });

        var result = await adapter.ListAsync(new ScheduleRetrievalPeriod(new DateTime(2026, 11, 23), new DateTime(2026, 11, 25)));

        var item = Assert.Single(result);
        Assert.Null(item.Title);
    }

    [Fact]
    public async Task ListAsyncに渡されたCancellationTokenがlistApiに渡される()
    {
        var adapter = CreateAdapter(out var listApiMock, out _, out _);
        var start = new DateTime(2026, 11, 23);
        var end = new DateTime(2026, 11, 25);
        listApiMock.Setup(a => a.ListAsync(start, end, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Event>());
        using var cancellationTokenSource = new CancellationTokenSource();

        await adapter.ListAsync(new ScheduleRetrievalPeriod(start, end), cancellationTokenSource.Token);

        listApiMock.Verify(a => a.ListAsync(start, end, cancellationTokenSource.Token), Times.Once());
    }

    [Fact]
    public async Task GetAsyncを呼ぶと指定したIdのEventがScheduleDetailDtoに変換される()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out _);
        getApiMock.Setup(a => a.GetAsync("event-1")).ReturnsAsync(CreateTimedEvent("event-1", "etag-1", "会議", location: "東京", description: "詳細"));

        var result = (await adapter.GetAsync(new ScheduleId("event-1"))) switch
        {
            ScheduleDetailDto value => value,
            ScheduleDetailQueryNotFound => throw new Xunit.Sdk.XunitException("Expected ScheduleDetailDto result."),
        };
        Assert.Equal(new ScheduleId("event-1"), result.Identity.Id);
        Assert.Equal("etag-1", result.Identity.Version);
        Assert.Equal("会議", result.Title?.Value);
        Assert.Equal(
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)), new DateOnly(2026, 11, 23), new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30))),
            result.Period);
        Assert.Equal("東京", result.Location?.Value);
        Assert.Equal("詳細", result.Description.Value);
    }

    [Fact]
    public async Task GetAsyncでCalendarAPIがExtendedPropertiesを返す場合警告条件がScheduleDetailDtoに設定される()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out _);
        var eventWithExtendedProperties = CreateTimedEvent("event-1", "etag-1", "会議");
        eventWithExtendedProperties.ExtendedProperties = new Event.ExtendedPropertiesData
        {
            Private__ = new Dictionary<string, string> { ["weatherWarningConditions"] = "{\"-1\":[\"rain\"]}" },
        };
        getApiMock.Setup(a => a.GetAsync("event-1")).ReturnsAsync(eventWithExtendedProperties);

        var result = (await adapter.GetAsync(new ScheduleId("event-1"))) switch
        {
            ScheduleDetailDto value => value,
            _ => throw new Xunit.Sdk.XunitException("Expected ScheduleDetailDto result."),
        };
        Assert.NotNull(result.WarningConditions);
        var warningConditions = Assert.Single(result.WarningConditions.Conditions);
        Assert.Equal(new DayOffset(-1), warningConditions.Key);
        Assert.True(warningConditions.Value.Value.SetEquals(new HashSet<WeatherCondition> { WeatherCondition.Rain }));
    }

    [Fact]
    public async Task GetAsyncでCalendarAPIが404に対応するGoogleApiExceptionをスローした場合NotFoundで失敗する()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out _);
        getApiMock.Setup(a => a.GetAsync("event-1")).ThrowsAsync(CreateApiException(HttpStatusCode.NotFound));

        var result = await adapter.GetAsync(new ScheduleId("event-1"));

        Assert.True(result is ScheduleDetailQueryNotFound);
    }

    [Fact]
    public async Task LoadAsyncでETagが一致する場合指定したIdのEventがScheduleに変換される()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out _);
        getApiMock.Setup(a => a.GetAsync("event-1")).ReturnsAsync(CreateTimedEvent("event-1", "etag-1", "会議", location: "東京", description: "詳細"));

        var schedule = (await adapter.LoadAsync(new ScheduleIdentity(new ScheduleId("event-1"), "etag-1"))) switch
        {
            Schedule value => value,
            ScheduleLoadChangedByOthers => throw new Xunit.Sdk.XunitException("Expected Schedule result."),
        };
        Assert.Equal(new ScheduleId("event-1"), schedule.Identity?.Id);
        Assert.Equal("etag-1", schedule.Identity?.Version);
        Assert.Equal("会議", schedule.Title?.Value);
        Assert.Equal(
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)), new DateOnly(2026, 11, 23), new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30))),
            schedule.Period);
        Assert.Equal("東京", schedule.Location?.Value);
        Assert.Equal("詳細", schedule.Description.Value);
    }

    [Fact]
    public async Task LoadAsyncでCalendarAPIがExtendedPropertiesを返す場合警告条件がScheduleに設定される()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out _);
        var eventWithExtendedProperties = CreateTimedEvent("event-1", "etag-1", "会議");
        eventWithExtendedProperties.ExtendedProperties = new Event.ExtendedPropertiesData
        {
            Private__ = new Dictionary<string, string> { ["weatherWarningConditions"] = "{\"1\":[\"snow\"]}" },
        };
        getApiMock.Setup(a => a.GetAsync("event-1")).ReturnsAsync(eventWithExtendedProperties);

        var result = (await adapter.LoadAsync(new ScheduleIdentity(new ScheduleId("event-1"), "etag-1"))) switch
        {
            Schedule value => value,
            _ => throw new Xunit.Sdk.XunitException("Expected Schedule result."),
        };
        Assert.NotNull(result.WarningConditions);
        var warningConditions = Assert.Single(result.WarningConditions.Conditions);
        Assert.Equal(new DayOffset(1), warningConditions.Key);
        Assert.True(warningConditions.Value.Value.SetEquals(new HashSet<WeatherCondition> { WeatherCondition.Snow }));
    }

    [Fact]
    public async Task LoadAsyncでETagが一致しない場合ChangedByOthersで失敗する()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out _);
        getApiMock.Setup(a => a.GetAsync("event-1")).ReturnsAsync(CreateTimedEvent("event-1", "etag-2", "会議"));

        var result = await adapter.LoadAsync(new ScheduleIdentity(new ScheduleId("event-1"), "etag-1"));

        Assert.True(result is ScheduleLoadChangedByOthers);
    }

    [Fact]
    public async Task LoadAsyncでCalendarAPIが404に対応するGoogleApiExceptionをスローした場合ChangedByOthersで失敗する()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out _);
        getApiMock.Setup(a => a.GetAsync("event-1")).ThrowsAsync(CreateApiException(HttpStatusCode.NotFound));

        var result = await adapter.LoadAsync(new ScheduleIdentity(new ScheduleId("event-1"), "etag-1"));

        Assert.True(result is ScheduleLoadChangedByOthers);
    }

    private static Schedule CreateSchedule(string? title, string? location = null, string description = "", WeatherWarningConditions? warningConditions = null) =>
        new(
            title is null ? null : new ScheduleTitle(title),
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)), new DateOnly(2026, 11, 23), new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30))),
            location is null ? null : new LocationName(location),
            new ScheduleDescription(description),
            warningConditions);

    private static async Task<Schedule> LoadAndUpdateAsync(
        GoogleCalendarEventAdapter adapter, Mock<IGoogleCalendarRawEventGetApi> getApiMock,
        string? storedWarningConditionsJson, WeatherWarningConditions? warningConditions)
    {
        var storedEvent = CreateTimedEvent("event-1", "etag-1", "会議");
        storedEvent.ExtendedProperties = storedWarningConditionsJson is null
            ? null
            : new Event.ExtendedPropertiesData
            {
                Private__ = new Dictionary<string, string> { ["weatherWarningConditions"] = storedWarningConditionsJson },
            };
        getApiMock.Setup(a => a.GetAsync("event-1")).ReturnsAsync(storedEvent);

        var schedule = (await adapter.LoadAsync(new ScheduleIdentity(new ScheduleId("event-1"), "etag-1"))) switch
        {
            Schedule value => value,
            ScheduleLoadChangedByOthers => throw new Xunit.Sdk.XunitException("Expected Schedule result."),
        };
        schedule.Update(new ScheduleTitle("別の予定"), schedule.Period, schedule.Location, schedule.Description, warningConditions);
        return schedule;
    }

    private static Schedule CreateExistingSchedule() => new(
        new ScheduleIdentity(new ScheduleId("event-1"), "etag-1"),
        new ScheduleTitle("別の予定"),
        new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)), new DateOnly(2026, 11, 23), new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30))),
        null,
        new ScheduleDescription(""),
        null);

    [Fact]
    public async Task AddAsyncを呼ぶと件名と場所と説明がEventに変換されてWriteApiに渡される()
    {
        var adapter = CreateAdapter(out _, out _, out var writeApiMock);
        writeApiMock.Setup(a => a.InsertAsync(It.IsAny<Event>())).ReturnsAsync(CreateTimedEvent("event-1", "etag-1", "会議"));
        var schedule = CreateSchedule("会議", location: "東京", description: "詳細");

        await adapter.AddAsync(schedule);

        writeApiMock.Verify(a => a.InsertAsync(It.Is<Event>(e => e.Summary == "会議" && e.Location == "東京" && e.Description == "詳細")), Times.Once());
    }

    [Fact]
    public async Task AddAsyncでタイトル無しのScheduleを渡すと件名が空文字のEventとしてWriteApiに渡される()
    {
        var adapter = CreateAdapter(out _, out _, out var writeApiMock);
        writeApiMock.Setup(a => a.InsertAsync(It.IsAny<Event>())).ReturnsAsync(CreateTimedEvent("event-1", "etag-1", null));
        var schedule = CreateSchedule(null);

        await adapter.AddAsync(schedule);

        writeApiMock.Verify(a => a.InsertAsync(It.Is<Event>(e => e.Summary == "")), Times.Once());
    }

    [Fact]
    public async Task AddAsyncで終日のScheduleを渡すと終了日が1日後のEventとして送られる()
    {
        var adapter = CreateAdapter(out _, out _, out var writeApiMock);
        writeApiMock.Setup(a => a.InsertAsync(It.IsAny<Event>())).ReturnsAsync(CreateTimedEvent("event-1", "etag-1", "会議"));
        var schedule = new Schedule(
            new ScheduleTitle("会議"),
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)), new DateOnly(2026, 11, 25), new ScheduleTimeRange(null, null)),
            null,
            new ScheduleDescription(""),
            null);

        await adapter.AddAsync(schedule);

        writeApiMock.Verify(a => a.InsertAsync(It.Is<Event>(e =>
            e.Start.Date == "2026-11-23" && e.End.Date == "2026-11-26" && e.Start.DateTimeDateTimeOffset == null)), Times.Once());
    }

    [Fact]
    public async Task AddAsyncで警告条件がある場合ExtendedPropertiesにJSON文字列が設定されてWriteApiに渡される()
    {
        var adapter = CreateAdapter(out _, out _, out var writeApiMock);
        writeApiMock.Setup(a => a.InsertAsync(It.IsAny<Event>())).ReturnsAsync(CreateTimedEvent("event-1", "etag-1", "会議"));
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
        });
        var schedule = CreateSchedule("会議", warningConditions: warningConditions);

        await adapter.AddAsync(schedule);

        writeApiMock.Verify(a => a.InsertAsync(It.Is<Event>(e => e.ExtendedProperties!.Private__!["weatherWarningConditions"] == "{\"-1\":[\"rain\"]}")), Times.Once());
    }

    [Fact]
    public async Task AddAsyncで警告条件がnullの場合ExtendedPropertiesを設定せずにWriteApiに渡される()
    {
        var adapter = CreateAdapter(out _, out _, out var writeApiMock);
        writeApiMock.Setup(a => a.InsertAsync(It.IsAny<Event>())).ReturnsAsync(CreateTimedEvent("event-1", "etag-1", "会議"));

        await adapter.AddAsync(CreateSchedule("会議"));

        writeApiMock.Verify(a => a.InsertAsync(It.Is<Event>(e => e.ExtendedProperties == null)), Times.Once());
    }

    [Fact]
    public async Task SaveAsyncで削除されていないScheduleを渡すとETagが設定されたEventがidと共にWriteApiに渡され成功する()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out var writeApiMock);
        writeApiMock.Setup(a => a.UpdateAsync(It.IsAny<Event>(), "event-1")).ReturnsAsync(CreateTimedEvent("event-1", "etag-2", "別の予定"));
        var schedule = await LoadAndUpdateAsync(adapter, getApiMock, storedWarningConditionsJson: null, warningConditions: null);

        var result = await adapter.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveSucceeded);
        writeApiMock.Verify(a => a.UpdateAsync(It.Is<Event>(e => e.Summary == "別の予定" && e.ETag == "etag-1"), "event-1"), Times.Once());
        writeApiMock.Verify(a => a.DeleteAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
    }

    [Fact]
    public async Task SaveAsyncでの更新で警告条件がある場合ExtendedPropertiesにJSON文字列が設定されてWriteApiに渡される()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out var writeApiMock);
        writeApiMock.Setup(a => a.UpdateAsync(It.IsAny<Event>(), "event-1")).ReturnsAsync(CreateTimedEvent("event-1", "etag-2", "別の予定"));
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
        });
        var schedule = await LoadAndUpdateAsync(adapter, getApiMock, storedWarningConditionsJson: null, warningConditions);

        await adapter.SaveAsync(schedule);

        writeApiMock.Verify(a => a.UpdateAsync(It.Is<Event>(e => e.ExtendedProperties!.Private__!["weatherWarningConditions"] == "{\"-1\":[\"rain\"]}"), "event-1"), Times.Once());
    }

    [Fact]
    public async Task SaveAsyncでの更新で保存済みの警告条件を外した場合警告条件のキーだけがnullのExtendedPropertiesがWriteApiに渡される()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out var writeApiMock);
        Event? sentEvent = null;
        writeApiMock.Setup(a => a.UpdateAsync(It.IsAny<Event>(), "event-1"))
            .Callback<Event, string>((calendarEvent, _) => sentEvent = calendarEvent)
            .ReturnsAsync(CreateTimedEvent("event-1", "etag-2", "別の予定"));
        var schedule = await LoadAndUpdateAsync(adapter, getApiMock, storedWarningConditionsJson: "{\"1\":[\"snow\"]}", warningConditions: null);

        await adapter.SaveAsync(schedule);

        Assert.NotNull(sentEvent);
        Assert.NotNull(sentEvent.ExtendedProperties);
        var property = Assert.Single(sentEvent.ExtendedProperties.Private__);
        Assert.Equal("weatherWarningConditions", property.Key);
        Assert.Null(property.Value);
    }

    // 元々無いキーをnullで送ると、Google Calendarが400(Required)で拒否する。
    [Fact]
    public async Task SaveAsyncでの更新で警告条件が保存済みにも更新後にも無い場合ExtendedPropertiesを設定せずにWriteApiに渡される()
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out var writeApiMock);
        writeApiMock.Setup(a => a.UpdateAsync(It.IsAny<Event>(), "event-1")).ReturnsAsync(CreateTimedEvent("event-1", "etag-2", "別の予定"));
        var schedule = await LoadAndUpdateAsync(adapter, getApiMock, storedWarningConditionsJson: null, warningConditions: null);

        await adapter.SaveAsync(schedule);

        writeApiMock.Verify(a => a.UpdateAsync(It.Is<Event>(e => e.ExtendedProperties == null), "event-1"), Times.Once());
    }

    [Fact]
    public async Task SaveAsyncでLoadAsyncしていないScheduleを更新しようとするとInvalidOperationExceptionがスローされ更新は送られない()
    {
        var adapter = CreateAdapter(out _, out _, out var writeApiMock);

        await Assert.ThrowsAsync<InvalidOperationException>(() => adapter.SaveAsync(CreateExistingSchedule()));

        writeApiMock.Verify(a => a.UpdateAsync(It.IsAny<Event>(), It.IsAny<string>()), Times.Never());
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.PreconditionFailed)]
    public async Task SaveAsyncでの更新でCalendarAPIが404か412に対応するGoogleApiExceptionをスローした場合ChangedByOthersで失敗する(HttpStatusCode statusCode)
    {
        var adapter = CreateAdapter(out _, out var getApiMock, out var writeApiMock);
        writeApiMock.Setup(a => a.UpdateAsync(It.IsAny<Event>(), "event-1")).ThrowsAsync(CreateApiException(statusCode));
        var schedule = await LoadAndUpdateAsync(adapter, getApiMock, storedWarningConditionsJson: null, warningConditions: null);

        var result = await adapter.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveChangedByOthers);
    }

    [Fact]
    public async Task SaveAsyncで削除済みのScheduleを渡すとidとETagがそのままWriteApiの削除に渡され成功する()
    {
        var adapter = CreateAdapter(out _, out _, out var writeApiMock);
        var schedule = CreateExistingSchedule();
        schedule.Delete();

        var result = await adapter.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveSucceeded);
        writeApiMock.Verify(a => a.DeleteAsync("event-1", "etag-1"), Times.Once());
        writeApiMock.Verify(a => a.UpdateAsync(It.IsAny<Event>(), It.IsAny<string>()), Times.Never());
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.PreconditionFailed)]
    public async Task SaveAsyncでの削除でCalendarAPIが404か412に対応するGoogleApiExceptionをスローした場合ChangedByOthersで失敗する(HttpStatusCode statusCode)
    {
        var adapter = CreateAdapter(out _, out _, out var writeApiMock);
        writeApiMock.Setup(a => a.DeleteAsync("event-1", "etag-1")).ThrowsAsync(CreateApiException(statusCode));
        var schedule = CreateExistingSchedule();
        schedule.Delete();

        var result = await adapter.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveChangedByOthers);
    }
}
