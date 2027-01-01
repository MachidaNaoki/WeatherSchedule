using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class LocationGroupedScheduleOutlinesTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var tokyo = new LocationName("東京");
        var tokyoOutlines = new ScheduleOutlines(Array.Empty<ScheduleOutline>());
        var source = new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = tokyoOutlines };

        var grouped = new LocationGroupedScheduleOutlines(source);

        var group = Assert.Single(grouped.Groups);
        Assert.Equal(tokyo, group.LocationName);
        Assert.Same(tokyoOutlines, group.Schedules);
    }

    [Fact]
    public void 場所は場所名の昇順に並ぶ()
    {
        var tokyo = new LocationName("東京");
        var osaka = new LocationName("大阪");
        var source = new Dictionary<LocationName, ScheduleOutlines>
        {
            [tokyo] = new ScheduleOutlines(Array.Empty<ScheduleOutline>()),
            [osaka] = new ScheduleOutlines(Array.Empty<ScheduleOutline>()),
        };

        var grouped = new LocationGroupedScheduleOutlines(source);

        Assert.Equal([osaka, tokyo], grouped.Groups.Select(group => group.LocationName));
    }

    [Fact]
    public void コンストラクタに渡したDictionaryを後から変更しても影響を受けない()
    {
        var tokyo = new LocationName("東京");
        var source = new Dictionary<LocationName, ScheduleOutlines>
        {
            [tokyo] = new ScheduleOutlines(Array.Empty<ScheduleOutline>()),
        };
        var grouped = new LocationGroupedScheduleOutlines(source);

        source[new LocationName("大阪")] = new ScheduleOutlines(Array.Empty<ScheduleOutline>());

        Assert.Single(grouped.Groups);
    }

    private static ScheduleOutline CreateOutline(string eventId, WeatherWarningConditions warningConditions, DateOnly startDate)
    {
        var period = new SchedulePeriod(new ScheduleStartDate(startDate), startDate, new ScheduleTimeRange(null, null));
        return new(new ScheduleId(eventId), new ScheduleTitle("会議"), period, DateWarningConditions.Create(period, warningConditions));
    }

    [Fact]
    public void WarningDatesByLocationは場所ごとにScheduleOutlinesのWarningDatesを返す()
    {
        var tokyo = new LocationName("東京");
        var osaka = new LocationName("大阪");
        var tokyoOutline = CreateOutline(
            "event-1",
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
            }),
            new DateOnly(2026, 12, 8));
        var osakaOutline = CreateOutline(
            "event-2",
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(-1)] = new WarningConditionSet(new[] { WeatherCondition.Snow }),
            }),
            new DateOnly(2026, 12, 10));
        var grouped = new LocationGroupedScheduleOutlines(new Dictionary<LocationName, ScheduleOutlines>
        {
            [tokyo] = new ScheduleOutlines(new[] { tokyoOutline }),
            [osaka] = new ScheduleOutlines(new[] { osakaOutline }),
        });

        Assert.Equal(new HashSet<WarningJudgmentDate> { new(new DateOnly(2026, 12, 8)) }, grouped.WarningDatesByLocation[tokyo]);
        Assert.Equal(new HashSet<WarningJudgmentDate> { new(new DateOnly(2026, 12, 9)) }, grouped.WarningDatesByLocation[osaka]);
    }
}
