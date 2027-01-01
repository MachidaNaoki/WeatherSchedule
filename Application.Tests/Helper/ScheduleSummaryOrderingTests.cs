using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class ScheduleSummaryOrderingTests
{
    private static ScheduleSummary CreateSummary(DateOnly startDate, DateOnly endDate, TimeOnly? startTime, TimeOnly? endTime, string scheduleId)
        => new(new ScheduleTitle("予定"), new SchedulePeriod(new ScheduleStartDate(startDate), endDate, new ScheduleTimeRange(startTime, endTime)), new ScheduleId(scheduleId));

    [Fact]
    public void 開始日の昇順になる()
    {
        var earlier = CreateSummary(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), null, null, "event-id-1");
        var later = CreateSummary(new DateOnly(2026, 11, 25), new DateOnly(2026, 11, 25), null, null, "event-id-2");

        var sorted = ScheduleSummaryOrdering.Order(new[] { later, earlier });

        Assert.Equal(new[] { earlier, later }, sorted);
    }

    [Fact]
    public void 同じ開始日なら終日予定が時刻指定予定より先になる()
    {
        var timed = CreateSummary(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), new TimeOnly(9, 0), new TimeOnly(10, 0), "event-id-1");
        var allDay = CreateSummary(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), null, null, "event-id-2");

        var sorted = ScheduleSummaryOrdering.Order(new[] { timed, allDay });

        Assert.Equal(new[] { allDay, timed }, sorted);
    }

    [Fact]
    public void 同じ開始日と終日区分なら開始時刻の昇順になる()
    {
        var later = CreateSummary(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), new TimeOnly(10, 0), new TimeOnly(11, 0), "event-id-1");
        var earlier = CreateSummary(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), new TimeOnly(9, 0), new TimeOnly(9, 30), "event-id-2");

        var sorted = ScheduleSummaryOrdering.Order(new[] { later, earlier });

        Assert.Equal(new[] { earlier, later }, sorted);
    }

    [Fact]
    public void 開始日と終日区分と開始時刻が同じならScheduleIdの昇順になる()
    {
        var zEvent = CreateSummary(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), new TimeOnly(9, 0), new TimeOnly(10, 0), "z-event");
        var aEvent = CreateSummary(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 23), new TimeOnly(9, 0), new TimeOnly(10, 0), "a-event");

        var sorted = ScheduleSummaryOrdering.Order(new[] { zEvent, aEvent });

        Assert.Equal(new[] { aEvent, zEvent }, sorted);
    }
}
