using Domain;
using Xunit;

namespace Domain.Tests;

public class DateWarningConditionsTests
{
    [Fact]
    public void CreateするとPeriodのStartDateを基準にOffsetを加算した日付のDictionaryになる()
    {
        var conditions = new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain, WeatherCondition.Thunderstorm }),
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
        };
        var warningConditions = new WeatherWarningConditions(conditions);
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)),
            new DateOnly(2026, 12, 10),
            new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));

        var dateWarningConditions = DateWarningConditions.Create(period, warningConditions);

        var expected = new Dictionary<WarningJudgmentDate, WarningConditionSet>
        {
            [new WarningJudgmentDate(new DateOnly(2026, 12, 9))] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain, WeatherCondition.Thunderstorm }),
            [new WarningJudgmentDate(new DateOnly(2026, 12, 10))] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
        };
        WarningConditionAssert.SameConditions(expected, dateWarningConditions.Conditions);
    }

    [Fact]
    public void WarningDatesはConditionsのキーの集合になる()
    {
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
        });
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)),
            new DateOnly(2026, 12, 10),
            new ScheduleTimeRange(null, null));

        var dateWarningConditions = DateWarningConditions.Create(period, warningConditions);

        Assert.Equal(new HashSet<WarningJudgmentDate> { new WarningJudgmentDate(new DateOnly(2026, 12, 9)), new WarningJudgmentDate(new DateOnly(2026, 12, 10)) }, dateWarningConditions.WarningDates);
    }

    [Fact]
    public void 条件に合致する天気の日が1日もあればtrueを返す()
    {
        var dateWarningConditions = DateWarningConditions.Create(
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)), new DateOnly(2026, 12, 10), new ScheduleTimeRange(null, null)),
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
                [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
            }));
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition>
        {
            [new DateOnly(2026, 12, 9)] = WeatherCondition.Clear,
            [new DateOnly(2026, 12, 10)] = WeatherCondition.Snow,
        };

        var result = dateWarningConditions.IsTriggered(weathersByDate);

        Assert.True(result);
    }

    [Fact]
    public void 条件に合致する天気の日が1日も無ければfalseを返す()
    {
        var dateWarningConditions = DateWarningConditions.Create(
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)), new DateOnly(2026, 12, 10), new ScheduleTimeRange(null, null)),
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
                [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
            }));
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition>
        {
            [new DateOnly(2026, 12, 9)] = WeatherCondition.Clear,
            [new DateOnly(2026, 12, 10)] = WeatherCondition.Cloudy,
        };

        var result = dateWarningConditions.IsTriggered(weathersByDate);

        Assert.False(result);
    }

    [Fact]
    public void FindWarningReasonは条件に合致した判定日とその日の天気だけを理由に持つ()
    {
        var dateWarningConditions = DateWarningConditions.Create(
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)), new DateOnly(2026, 12, 10), new ScheduleTimeRange(null, null)),
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(-2)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
                [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
                [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow, WeatherCondition.Thunderstorm }),
            }));
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition>
        {
            [new DateOnly(2026, 12, 8)] = WeatherCondition.Rain,
            [new DateOnly(2026, 12, 9)] = WeatherCondition.Clear,
            [new DateOnly(2026, 12, 10)] = WeatherCondition.Thunderstorm,
        };

        var result = dateWarningConditions.FindWarningReason(weathersByDate);

        var expected = new Dictionary<WarningJudgmentDate, WeatherCondition>
        {
            [new WarningJudgmentDate(new DateOnly(2026, 12, 8))] = WeatherCondition.Rain,
            [new WarningJudgmentDate(new DateOnly(2026, 12, 10))] = WeatherCondition.Thunderstorm,
        };
        Assert.NotNull(result);
        Assert.Equal(expected, result.TriggeredWeathers);
    }

    [Fact]
    public void FindWarningReasonは天気が取得できない判定日を理由に含めない()
    {
        var dateWarningConditions = DateWarningConditions.Create(
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)), new DateOnly(2026, 12, 10), new ScheduleTimeRange(null, null)),
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
                [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
            }));
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition>
        {
            [new DateOnly(2026, 12, 10)] = WeatherCondition.Rain,
        };

        var result = dateWarningConditions.FindWarningReason(weathersByDate);

        var expected = new Dictionary<WarningJudgmentDate, WeatherCondition>
        {
            [new WarningJudgmentDate(new DateOnly(2026, 12, 10))] = WeatherCondition.Rain,
        };
        Assert.NotNull(result);
        Assert.Equal(expected, result.TriggeredWeathers);
    }

    [Fact]
    public void FindWarningReasonは条件に合致する日が1日も無ければnullを返す()
    {
        var dateWarningConditions = DateWarningConditions.Create(
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 10)), new DateOnly(2026, 12, 10), new ScheduleTimeRange(null, null)),
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
            }));
        var weathersByDate = new Dictionary<DateOnly, WeatherCondition>
        {
            [new DateOnly(2026, 12, 10)] = WeatherCondition.Cloudy,
        };

        var result = dateWarningConditions.FindWarningReason(weathersByDate);

        Assert.Null(result);
    }
}
