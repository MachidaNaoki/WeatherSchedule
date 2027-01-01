using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class ScheduleLocationGroupingTests
{
    private static ScheduleOutline CreateOutline(string title, DateOnly? startDate = null, string scheduleId = "event-id", WeatherWarningConditions? warningConditions = null)
    {
        var date = startDate ?? new DateOnly(2026, 11, 23);
        var period = new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(null, null));
        return new ScheduleOutline(
            new ScheduleId(scheduleId),
            new ScheduleTitle(title),
            period,
            warningConditions is null ? null : DateWarningConditions.Create(period, warningConditions));
    }

    // 未登録・登録済みの予定は、場所名ごとに渡す。座標は分類に使わないため、(0, 0)とする
    private static LocationGroupedSchedules CreateSchedules(
        ScheduleOutlines? noLocation = null,
        Dictionary<LocationName, ScheduleOutlines>? unregistered = null,
        Dictionary<LocationName, ScheduleOutlines>? registered = null)
        => new(
            noLocation,
            new LocationGroupedScheduleOutlines(unregistered ?? []),
            new RegisteredLocationScheduleOutlines(
                new LocationGroupedScheduleOutlines(registered ?? []),
                (registered ?? []).Keys.ToDictionary(name => name, _ => new GeoCoordinate(0m, 0m))));

    [Fact]
    public void 登録済みの場所の予定は登録済みグループになり天気が詰められる()
    {
        var tokyo = new LocationName("東京");
        var weathers = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain };
        var schedules = CreateSchedules(registered: new() { [tokyo] = new(new[] { CreateOutline("会議A") }) });

        var result = ScheduleLocationGrouping.Group(
            schedules,
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>> { [tokyo] = weathers });

        Assert.Empty(result.UnregisteredLocationGroups);
        var group = Assert.Single(result.RegisteredLocationGroups);
        Assert.Equal(tokyo, group.LocationName);
        Assert.Same(weathers, group.Weathers);
        Assert.Equal("会議A", Assert.Single(group.Schedules).Title?.Value);
    }

    [Fact]
    public void 未登録の場所の予定は未登録グループになる()
    {
        var osaka = new LocationName("大阪");
        var schedules = CreateSchedules(unregistered: new() { [osaka] = new(new[] { CreateOutline("会議A") }) });

        var result = ScheduleLocationGrouping.Group(schedules, new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.Empty(result.RegisteredLocationGroups);
        var group = Assert.Single(result.UnregisteredLocationGroups);
        Assert.Equal(osaka, group.LocationName);
        Assert.Equal("会議A", Assert.Single(group.Schedules).Title?.Value);
    }

    [Fact]
    public void 場所の無い予定があれば場所名nullの未登録グループが先頭に追加される()
    {
        var tokyo = new LocationName("東京");
        var located = new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = new(new[] { CreateOutline("会議A") }) };
        var noLocationSchedules = new ScheduleOutlines(new[] { CreateOutline("会議B", scheduleId: "event-2") });

        var result = ScheduleLocationGrouping.Group(
            CreateSchedules(noLocationSchedules, unregistered: located),
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.Equal(new LocationName?[] { null, tokyo }, result.UnregisteredLocationGroups.Select(g => g.LocationName));
        Assert.Equal("会議B", Assert.Single(result.UnregisteredLocationGroups[0].Schedules).Title?.Value);
    }

    [Fact]
    public void 場所の無い予定が無ければ場所名nullの未登録グループは追加されない()
    {
        var tokyo = new LocationName("東京");
        var located = new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = new(new[] { CreateOutline("会議A") }) };

        var result = ScheduleLocationGrouping.Group(CreateSchedules(unregistered: located), new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.DoesNotContain(null, result.UnregisteredLocationGroups.Select(g => g.LocationName));
    }

    [Fact]
    public void 場所と予定の並び順は渡された順のまま変わらない()
    {
        var tokyo = new LocationName("東京");
        var osaka = new LocationName("大阪");
        var located = new Dictionary<LocationName, ScheduleOutlines>
        {
            [tokyo] = new(new[]
            {
                CreateOutline("会議B", new DateOnly(2026, 11, 24), scheduleId: "event-1"),
                CreateOutline("会議A", new DateOnly(2026, 11, 23), scheduleId: "event-2"),
            }),
            [osaka] = new(new[] { CreateOutline("会議C", scheduleId: "event-3") }),
        };
        var weathersByLocation = new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>
        {
            [tokyo] = new Dictionary<DateOnly, WeatherCondition>(),
            [osaka] = new Dictionary<DateOnly, WeatherCondition>(),
        };

        var registered = ScheduleLocationGrouping.Group(CreateSchedules(registered: located), weathersByLocation);
        var unregistered = ScheduleLocationGrouping.Group(
            CreateSchedules(unregistered: located), new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.Equal([osaka, tokyo], registered.RegisteredLocationGroups.Select(g => g.LocationName));
        Assert.Equal(["会議A", "会議B"], registered.RegisteredLocationGroups[1].Schedules.Select(s => s.Title?.Value));
        Assert.Equal([osaka, tokyo], unregistered.UnregisteredLocationGroups.Select(g => g.LocationName));
        Assert.Equal(["会議A", "会議B"], unregistered.UnregisteredLocationGroups[1].Schedules.Select(s => s.Title?.Value));
    }

    [Fact]
    public void 登録済みの場所の予定は警告条件に合致する天気があればHasWeatherWarningがtrueになる()
    {
        var tokyo = new LocationName("東京");
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
        });
        var located = new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = new(new[] { CreateOutline("会議A", warningConditions: warningConditions) }) };
        var weathersByLocation = new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>
        {
            [tokyo] = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain },
        };

        var result = ScheduleLocationGrouping.Group(CreateSchedules(registered: located), weathersByLocation);

        var group = Assert.Single(result.RegisteredLocationGroups);
        Assert.True(Assert.Single(group.Schedules).HasWeatherWarning);
    }

    [Fact]
    public void 場所の無い予定は天気が無いためHasWeatherWarningが常にfalseになる()
    {
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
        });
        var noLocationSchedules = new ScheduleOutlines(new[] { CreateOutline("会議A", warningConditions: warningConditions) });

        var result = ScheduleLocationGrouping.Group(
            CreateSchedules(noLocationSchedules),
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.False(Assert.Single(result.UnregisteredLocationGroups[0].Schedules).HasWeatherWarning);
    }
}
