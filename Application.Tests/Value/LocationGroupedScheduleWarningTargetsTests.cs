using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class LocationGroupedScheduleWarningTargetsTests
{
    private static ScheduleWarningTarget CreateTarget(string title, DayOffset offset, WeatherCondition weather, DateOnly startDate)
    {
        var period = new SchedulePeriod(new ScheduleStartDate(startDate), startDate, new ScheduleTimeRange(null, null));
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [offset] = new WarningConditionSet(new[] { weather }),
        });
        return new(new ScheduleTitle(title), period, DateWarningConditions.Create(period, warningConditions));
    }

    [Fact]
    public void 渡した値を保持する()
    {
        var tokyo = new LocationName("東京");
        var tokyoTargets = new ScheduleWarningTargets(Array.Empty<ScheduleWarningTarget>());
        var source = new Dictionary<LocationName, ScheduleWarningTargets> { [tokyo] = tokyoTargets };

        var grouped = new LocationGroupedScheduleWarningTargets(source);

        Assert.Same(tokyoTargets, grouped.Groups[tokyo]);
    }

    [Fact]
    public void コンストラクタに渡したDictionaryを後から変更しても影響を受けない()
    {
        var source = new Dictionary<LocationName, ScheduleWarningTargets>
        {
            [new LocationName("東京")] = new ScheduleWarningTargets(Array.Empty<ScheduleWarningTarget>()),
        };
        var grouped = new LocationGroupedScheduleWarningTargets(source);

        source[new LocationName("大阪")] = new ScheduleWarningTargets(Array.Empty<ScheduleWarningTarget>());

        Assert.Single(grouped.Groups);
    }

    [Fact]
    public void WarningDatesByLocationは場所ごとにScheduleWarningTargetsのWarningDatesを返す()
    {
        var tokyo = new LocationName("東京");
        var osaka = new LocationName("大阪");
        var grouped = new LocationGroupedScheduleWarningTargets(new Dictionary<LocationName, ScheduleWarningTargets>
        {
            [tokyo] = new ScheduleWarningTargets(new[] { CreateTarget("会議A", new DayOffset(0), WeatherCondition.Rain, new DateOnly(2026, 12, 8)) }),
            [osaka] = new ScheduleWarningTargets(new[] { CreateTarget("会議B", new DayOffset(-1), WeatherCondition.Snow, new DateOnly(2026, 12, 10)) }),
        });

        Assert.Equal(new HashSet<WarningJudgmentDate> { new(new DateOnly(2026, 12, 8)) }, grouped.WarningDatesByLocation[tokyo]);
        Assert.Equal(new HashSet<WarningJudgmentDate> { new(new DateOnly(2026, 12, 9)) }, grouped.WarningDatesByLocation[osaka]);
    }
}
