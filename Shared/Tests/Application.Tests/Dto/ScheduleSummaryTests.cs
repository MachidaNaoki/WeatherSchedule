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
    public void OutlineからCreateすると警告条件に合致する天気の場合HasWeatherWarningがtrueになる()
    {
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)), new DateOnly(2026, 12, 10), new ScheduleTimeRange(null, null));
        var warningConditions = DateWarningConditions.Create(period, new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
        }));
        var outline = CreateOutline(warningConditions);
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 10)] = WeatherCondition.Rain };

        var summary = ScheduleSummary.Create(outline, weathersByDate);

        Assert.True(summary.HasWeatherWarning);
    }

    [Fact]
    public void OutlineからCreateすると警告条件に合致しない天気の場合HasWeatherWarningがfalseになる()
    {
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)), new DateOnly(2026, 12, 10), new ScheduleTimeRange(null, null));
        var warningConditions = DateWarningConditions.Create(period, new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
        }));
        var outline = CreateOutline(warningConditions);
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 10)] = WeatherCondition.Clear };

        var summary = ScheduleSummary.Create(outline, weathersByDate);

        Assert.False(summary.HasWeatherWarning);
    }

    [Fact]
    public void OutlineからCreateすると警告条件がnullの場合HasWeatherWarningがfalseになる()
    {
        var outline = CreateOutline(null);
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 10)] = WeatherCondition.Rain };

        var summary = ScheduleSummary.Create(outline, weathersByDate);

        Assert.False(summary.HasWeatherWarning);
    }
}
