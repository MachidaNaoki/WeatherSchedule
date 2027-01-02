using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class ScheduleSummaryTests
{
    private static ScheduleOutline CreateOutline(DateWarningConditions? warningConditions)
        => new(
            new ScheduleId("event-id"),
            new ScheduleTitle("予定"),
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)), new DateOnly(2026, 12, 10), new ScheduleTimeRange(null, null)),
            warningConditions);

    [Fact]
    public void OutlineからCreateすると警告条件に合致した日だけがWarningReasonに入る()
    {
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)), new DateOnly(2026, 12, 10), new ScheduleTimeRange(null, null));
        var warningConditions = DateWarningConditions.Create(period, new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
        }));
        var outline = CreateOutline(warningConditions);
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition>
        {
            [new DateOnly(2026, 12, 9)] = WeatherCondition.Clear,
            [new DateOnly(2026, 12, 10)] = WeatherCondition.Rain,
        };

        var summary = ScheduleSummary.Create(outline, weathersByDate);

        var expected = new Dictionary<WarningJudgmentDate, WeatherCondition>
        {
            [new WarningJudgmentDate(new DateOnly(2026, 12, 10))] = WeatherCondition.Rain,
        };
        Assert.NotNull(summary.WarningReason);
        Assert.Equal(expected, summary.WarningReason.TriggeredWeathers);
    }

    [Fact]
    public void OutlineからCreateすると警告条件がnullの場合WarningReasonがnullになる()
    {
        var outline = CreateOutline(null);
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 10)] = WeatherCondition.Rain };

        var summary = ScheduleSummary.Create(outline, weathersByDate);

        Assert.Null(summary.WarningReason);
    }
}
