using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class ScheduleWarningTargetsTests
{
    private static ScheduleWarningTarget CreateTarget(string title, DayOffset offset, WeatherCondition weather, DateOnly startDate)
    {
        var period = new SchedulePeriod(new ScheduleStartDate(startDate), startDate, new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [offset] = new WarningConditionSet(new[] { weather }),
        });
        return new(new ScheduleTitle(title), period, DateWarningConditions.Create(period, warningConditions));
    }

    [Fact]
    public void 渡した値を保持する()
    {
        var target = CreateTarget("会議A", new DayOffset(0), WeatherCondition.Rain, new DateOnly(2026, 12, 8));

        var targets = new ScheduleWarningTargets(new List<ScheduleWarningTarget> { target });

        Assert.Equal(new[] { target }, targets.Targets);
    }

    [Fact]
    public void コンストラクタに渡したコレクションを後から変更しても影響を受けない()
    {
        var source = new List<ScheduleWarningTarget> { CreateTarget("会議A", new DayOffset(0), WeatherCondition.Rain, new DateOnly(2026, 12, 8)) };
        var targets = new ScheduleWarningTargets(source);

        source.Add(CreateTarget("会議B", new DayOffset(0), WeatherCondition.Rain, new DateOnly(2026, 12, 9)));

        Assert.Single(targets.Targets);
    }

    [Fact]
    public void WarningDatesは内部の全対象の判定日一覧をまとめたものになる()
    {
        var targets = new ScheduleWarningTargets(new[]
        {
            CreateTarget("会議A", new DayOffset(0), WeatherCondition.Rain, new DateOnly(2026, 12, 8)),
            CreateTarget("会議B", new DayOffset(-1), WeatherCondition.Snow, new DateOnly(2026, 12, 10)),
        });

        Assert.Equal(
            new HashSet<WarningJudgmentDate>
            {
                new(new DateOnly(2026, 12, 8)),
                new(new DateOnly(2026, 12, 9)),
            },
            targets.WarningDates);
    }
}
