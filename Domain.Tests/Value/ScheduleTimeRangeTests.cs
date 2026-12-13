using Domain;
using Xunit;

namespace Domain.Tests;

public class ScheduleTimeRangeTests
{
    [Fact]
    public void 開始終了時刻を渡すと値を保持しIsAllDayはfalseになる()
    {
        var startTime = new TimeOnly(10, 0);
        var endTime = new TimeOnly(11, 0);

        var timeRange = new ScheduleTimeRange(startTime, endTime);

        Assert.Equal(startTime, timeRange.StartTime);
        Assert.Equal(endTime, timeRange.EndTime);
        Assert.False(timeRange.IsAllDay);
    }

    [Fact]
    public void 開始終了時刻をどちらもnullで渡すとIsAllDayはtrueになる()
    {
        var timeRange = new ScheduleTimeRange(null, null);

        Assert.Null(timeRange.StartTime);
        Assert.Null(timeRange.EndTime);
        Assert.True(timeRange.IsAllDay);
    }

    [Fact]
    public void 開始時刻のみnullの場合は例外がスローされる()
    {
        Assert.Throws<ArgumentException>(() => new ScheduleTimeRange(null, new TimeOnly(11, 0)));
    }

    [Fact]
    public void 終了時刻のみnullの場合は例外がスローされる()
    {
        Assert.Throws<ArgumentException>(() => new ScheduleTimeRange(new TimeOnly(10, 0), null));
    }
}
