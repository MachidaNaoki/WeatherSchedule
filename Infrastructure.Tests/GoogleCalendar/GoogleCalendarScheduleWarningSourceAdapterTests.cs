using Application;
using Domain;
using Google.Apis.Calendar.v3.Data;
using Infrastructure;
using Moq;
using Xunit;

namespace Infrastructure.Tests;

// 予定の変換の規則(終日の終了日・タイトル無し・空の場所・警告条件のJSON)はGoogleCalendarEventAdapterTestsで網羅する。
// ここでは、その変換を使っていることだけを確かめる。
public class GoogleCalendarScheduleWarningSourceAdapterTests
{
    private static readonly ScheduleRetrievalPeriod Period = new(new DateTime(2026, 11, 23), new DateTime(2026, 11, 28));

    private static Event CreateEvent(string id, string summary, string? recurringEventId = null) => new()
    {
        Id = id,
        ETag = $"etag-{id}",
        Summary = summary,
        RecurringEventId = recurringEventId,
        Start = new EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 10, 30, 0, TimeSpan.FromHours(9)) },
        End = new EventDateTime { DateTimeDateTimeOffset = new DateTimeOffset(2026, 11, 23, 11, 30, 0, TimeSpan.FromHours(9)) },
    };

    private static GoogleCalendarScheduleWarningSourceAdapter CreateAdapter(out Mock<IGoogleCalendarRawEventListApi> listApiMock, params Event[] items)
    {
        listApiMock = new Mock<IGoogleCalendarRawEventListApi>();
        listApiMock.Setup(a => a.ListAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(items);
        return new GoogleCalendarScheduleWarningSourceAdapter(listApiMock.Object);
    }

    [Fact]
    public async Task 予定のタイトルと期間と場所と警告条件が変換されて入る()
    {
        var adapter = CreateAdapter(out _, new Event
        {
            Id = "event-1",
            ETag = "etag-1",
            Summary = "会議",
            Location = "東京",
            // 終日予定のEnd.Dateは排他的(翌日)なので、そのまま使うと終了日が1日ずれる
            Start = new EventDateTime { Date = "2026-11-23" },
            End = new EventDateTime { Date = "2026-11-26" },
            ExtendedProperties = new Event.ExtendedPropertiesData
            {
                Private__ = new Dictionary<string, string> { ["weatherWarningConditions"] = "{\"1\":[\"snow\"]}" },
            },
        });

        var result = await adapter.ListAsync(Period);

        var item = Assert.Single(result);
        Assert.Equal(new ScheduleTitle("会議"), item.Title);
        Assert.Equal(new ScheduleStartDate(new DateOnly(2026, 11, 23)), item.Period.StartDate);
        Assert.Equal(new DateOnly(2026, 11, 25), item.Period.EndDate);
        Assert.Equal(new LocationName("東京"), item.Location);
        Assert.NotNull(item.WarningConditions);
        var warningCondition = Assert.Single(item.WarningConditions.Conditions);
        Assert.Equal(new DayOffset(1), warningCondition.Key);
        Assert.True(warningCondition.Value.Value.SetEquals(new[] { WeatherCondition.Snow }));
    }

    [Fact]
    public async Task 繰り返し予定のインスタンスは結果から除外される()
    {
        var adapter = CreateAdapter(
            out _,
            CreateEvent("event-1", "通常の会議"),
            CreateEvent("event-2", "繰り返しの会議", recurringEventId: "abc123"));

        var result = await adapter.ListAsync(Period);

        Assert.Equal(new ScheduleTitle("通常の会議"), Assert.Single(result).Title);
    }

    [Fact]
    public async Task 期間とCancellationTokenがlistApiに渡される()
    {
        var adapter = CreateAdapter(out var listApiMock);
        using var cancellationTokenSource = new CancellationTokenSource();

        await adapter.ListAsync(Period, cancellationTokenSource.Token);

        listApiMock.Verify(a => a.ListAsync(Period.Start, Period.End, cancellationTokenSource.Token), Times.Once());
    }
}
