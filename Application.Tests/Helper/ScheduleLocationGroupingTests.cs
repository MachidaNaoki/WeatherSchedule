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
            DateWarningConditions.Create(period, warningConditions ?? new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>())));
    }

    [Fact]
    public void LocatedSchedulesの場所がweathersByLocationにあれば登録済みグループになり天気が詰められる()
    {
        var tokyo = new LocationName("東京");
        var weathers = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain };
        var locatedSchedules = new LocationGroupedScheduleOutlines(
            new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = new(new[] { CreateOutline("会議A") }) });

        var result = ScheduleLocationGrouping.Group(
            null,
            locatedSchedules,
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>> { [tokyo] = weathers });

        var group = Assert.Single(result.RegisteredLocationGroups);
        Assert.Equal(tokyo, group.LocationName);
        Assert.Same(weathers, group.Weathers);
        Assert.Equal("会議A", Assert.Single(group.Schedules).Title?.Value);
    }

    [Fact]
    public void LocatedSchedulesの場所がweathersByLocationに無ければ未登録グループになる()
    {
        var osaka = new LocationName("大阪");
        var locatedSchedules = new LocationGroupedScheduleOutlines(
            new Dictionary<LocationName, ScheduleOutlines> { [osaka] = new(new[] { CreateOutline("会議A") }) });

        var result = ScheduleLocationGrouping.Group(
            null,
            locatedSchedules,
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.Empty(result.RegisteredLocationGroups);
        var group = Assert.Single(result.UnregisteredLocationGroups);
        Assert.Equal(osaka, group.LocationName);
    }

    [Fact]
    public void NoLocationSchedulesがnullでなければ場所名nullの未登録グループが先頭に追加される()
    {
        var tokyo = new LocationName("東京");
        var locatedSchedules = new LocationGroupedScheduleOutlines(
            new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = new(new[] { CreateOutline("会議A") }) });
        var noLocationSchedules = new ScheduleOutlines(new[] { CreateOutline("会議B", scheduleId: "event-2") });

        var result = ScheduleLocationGrouping.Group(
            noLocationSchedules,
            locatedSchedules,
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.Equal(new LocationName?[] { null, tokyo }, result.UnregisteredLocationGroups.Select(g => g.LocationName));
        Assert.Equal("会議B", Assert.Single(result.UnregisteredLocationGroups[0].Schedules).Title?.Value);
    }

    [Fact]
    public void NoLocationSchedulesがnullなら場所名nullの未登録グループは追加されない()
    {
        var tokyo = new LocationName("東京");
        var locatedSchedules = new LocationGroupedScheduleOutlines(
            new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = new(new[] { CreateOutline("会議A") }) });

        var result = ScheduleLocationGrouping.Group(
            null,
            locatedSchedules,
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.DoesNotContain(null, result.UnregisteredLocationGroups.Select(g => g.LocationName));
    }

    [Fact]
    public void LocatedSchedulesの登録済みグループは場所名昇順で並ぶ()
    {
        var tokyo = new LocationName("東京");
        var osaka = new LocationName("大阪");
        var locatedSchedules = new LocationGroupedScheduleOutlines(new Dictionary<LocationName, ScheduleOutlines>
        {
            [tokyo] = new(new[] { CreateOutline("会議A") }),
            [osaka] = new(new[] { CreateOutline("会議B", scheduleId: "event-2") }),
        });
        var weathersByLocation = new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>
        {
            [tokyo] = new Dictionary<DateOnly, WeatherCondition>(),
            [osaka] = new Dictionary<DateOnly, WeatherCondition>(),
        };

        var result = ScheduleLocationGrouping.Group(null, locatedSchedules, weathersByLocation);

        Assert.Equal(new[] { osaka, tokyo }, result.RegisteredLocationGroups.Select(g => g.LocationName));
    }

    [Fact]
    public void LocatedSchedulesの未登録グループは場所名昇順で並ぶ()
    {
        var tokyo = new LocationName("東京");
        var osaka = new LocationName("大阪");
        var locatedSchedules = new LocationGroupedScheduleOutlines(new Dictionary<LocationName, ScheduleOutlines>
        {
            [tokyo] = new(new[] { CreateOutline("会議A") }),
            [osaka] = new(new[] { CreateOutline("会議B", scheduleId: "event-2") }),
        });

        var result = ScheduleLocationGrouping.Group(
            null,
            locatedSchedules,
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.Equal(new[] { osaka, tokyo }, result.UnregisteredLocationGroups.Select(g => g.LocationName));
    }

    [Fact]
    public void LocatedSchedulesのグループ内の予定は開始日昇順で並ぶ()
    {
        var tokyo = new LocationName("東京");
        var locatedSchedules = new LocationGroupedScheduleOutlines(new Dictionary<LocationName, ScheduleOutlines>
        {
            [tokyo] = new(new[]
            {
                CreateOutline("会議B", new DateOnly(2026, 11, 24), scheduleId: "event-1"),
                CreateOutline("会議A", new DateOnly(2026, 11, 23), scheduleId: "event-2"),
            }),
        });

        var result = ScheduleLocationGrouping.Group(
            null,
            locatedSchedules,
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        var group = Assert.Single(result.UnregisteredLocationGroups);
        Assert.Equal(new[] { "会議A", "会議B" }, group.Schedules.Select(s => s.Title?.Value));
    }

    [Fact]
    public void LocatedSchedulesの警告条件に合致する天気がweathersByLocationにあればHasWeatherWarningがtrueになる()
    {
        var tokyo = new LocationName("東京");
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
        });
        var locatedSchedules = new LocationGroupedScheduleOutlines(
            new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = new(new[] { CreateOutline("会議A", warningConditions: warningConditions) }) });
        var weathersByLocation = new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>
        {
            [tokyo] = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain },
        };

        var result = ScheduleLocationGrouping.Group(null, locatedSchedules, weathersByLocation);

        var group = Assert.Single(result.RegisteredLocationGroups);
        Assert.True(Assert.Single(group.Schedules).HasWeatherWarning);
    }

    [Fact]
    public void NoLocationSchedulesは天気が無いためHasWeatherWarningが常にfalseになる()
    {
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
        });
        var noLocationSchedules = new ScheduleOutlines(new[] { CreateOutline("会議A", warningConditions: warningConditions) });
        var locatedSchedules = new LocationGroupedScheduleOutlines(new Dictionary<LocationName, ScheduleOutlines>());

        var result = ScheduleLocationGrouping.Group(
            noLocationSchedules,
            locatedSchedules,
            new Dictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>());

        Assert.False(Assert.Single(result.UnregisteredLocationGroups[0].Schedules).HasWeatherWarning);
    }
}
