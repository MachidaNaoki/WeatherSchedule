using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class ScheduleOutlinesTests
{
    private static ScheduleOutline CreateOutline(string scheduleId)
        => new(
            new ScheduleId(scheduleId),
            new ScheduleTitle("会議"),
            new SchedulePeriod(new DateOnly(2026, 12, 8), new DateOnly(2026, 12, 8), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))));

    [Fact]
    public void 渡した値を保持する()
    {
        var outline = CreateOutline("event-1");

        var outlines = new ScheduleOutlines(new List<ScheduleOutline> { outline });

        Assert.Equal(new[] { outline }, outlines.Outlines);
    }

    [Fact]
    public void コンストラクタに渡したコレクションを後から変更しても影響を受けない()
    {
        var source = new List<ScheduleOutline> { CreateOutline("event-1") };
        var outlines = new ScheduleOutlines(source);

        source.Add(CreateOutline("event-2"));

        Assert.Single(outlines.Outlines);
    }
}
