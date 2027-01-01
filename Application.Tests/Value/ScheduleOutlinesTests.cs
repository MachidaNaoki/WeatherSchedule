using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class ScheduleOutlinesTests
{
    private static ScheduleOutline CreateOutline(string scheduleId, WeatherWarningConditions? warningConditions = null, DateOnly? startDate = null)
    {
        var date = startDate ?? new DateOnly(2026, 12, 8);
        var period = new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        return new(
            new ScheduleId(scheduleId),
            new ScheduleTitle("会議"),
            period,
            warningConditions is null ? null : DateWarningConditions.Create(period, warningConditions));
    }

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

    private static ScheduleOutline CreateOutline(string scheduleId, DateOnly date, TimeOnly? startTime, TimeOnly? endTime)
        => new(
            new ScheduleId(scheduleId),
            new ScheduleTitle("会議"),
            new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(startTime, endTime)),
            null);

    [Fact]
    public void 予定は開始日の昇順に並ぶ()
    {
        var earlier = CreateOutline("event-id-1", new DateOnly(2026, 11, 23), null, null);
        var later = CreateOutline("event-id-2", new DateOnly(2026, 11, 25), null, null);

        var outlines = new ScheduleOutlines([later, earlier]);

        Assert.Equal([earlier, later], outlines.Outlines);
    }

    [Fact]
    public void 同じ開始日なら終日予定が時刻指定予定より先に並ぶ()
    {
        var timed = CreateOutline("event-id-1", new DateOnly(2026, 11, 23), new TimeOnly(9, 0), new TimeOnly(10, 0));
        var allDay = CreateOutline("event-id-2", new DateOnly(2026, 11, 23), null, null);

        var outlines = new ScheduleOutlines([timed, allDay]);

        Assert.Equal([allDay, timed], outlines.Outlines);
    }

    [Fact]
    public void 同じ開始日と終日区分なら開始時刻の昇順に並ぶ()
    {
        var later = CreateOutline("event-id-1", new DateOnly(2026, 11, 23), new TimeOnly(10, 0), new TimeOnly(11, 0));
        var earlier = CreateOutline("event-id-2", new DateOnly(2026, 11, 23), new TimeOnly(9, 0), new TimeOnly(9, 30));

        var outlines = new ScheduleOutlines([later, earlier]);

        Assert.Equal([earlier, later], outlines.Outlines);
    }

    [Fact]
    public void 開始日と終日区分と開始時刻が同じならScheduleIdの昇順に並ぶ()
    {
        var zEvent = CreateOutline("z-event", new DateOnly(2026, 11, 23), new TimeOnly(9, 0), new TimeOnly(10, 0));
        var aEvent = CreateOutline("a-event", new DateOnly(2026, 11, 23), new TimeOnly(9, 0), new TimeOnly(10, 0));

        var outlines = new ScheduleOutlines([zEvent, aEvent]);

        Assert.Equal([aEvent, zEvent], outlines.Outlines);
    }

    [Fact]
    public void WarningDatesは内部の全スケジュールの判定日一覧をまとめたものになる()
    {
        var outline1 = CreateOutline(
            "event-1",
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
            }),
            new DateOnly(2026, 12, 8));
        var outline2 = CreateOutline(
            "event-2",
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(-1)] = new WarningConditionSet(new[] { WeatherCondition.Snow }),
            }),
            new DateOnly(2026, 12, 10));
        var outlines = new ScheduleOutlines(new[] { outline1, outline2 });

        Assert.Equal(
            new HashSet<WarningJudgmentDate>
            {
                new(new DateOnly(2026, 12, 8)),
                new(new DateOnly(2026, 12, 9)),
            },
            outlines.WarningDates);
    }

    [Fact]
    public void WarningDatesは警告条件がnullの予定を判定日に含めない()
    {
        var outline1 = CreateOutline(
            "event-1",
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
            }),
            new DateOnly(2026, 12, 8));
        var outline2 = CreateOutline("event-2", null, new DateOnly(2026, 12, 10));
        var outlines = new ScheduleOutlines(new[] { outline1, outline2 });

        Assert.Equal(new HashSet<WarningJudgmentDate> { new(new DateOnly(2026, 12, 8)) }, outlines.WarningDates);
    }
}
