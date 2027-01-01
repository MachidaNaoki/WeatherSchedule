using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class ScheduleOutlineAssemblerTests
{
    private static ScheduleReadModel CreateReadModel(string scheduleId, LocationName? location, WeatherWarningConditions? warningConditions = null)
        => new(
            new ScheduleId(scheduleId),
            new ScheduleTitle("会議"),
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 8)), new DateOnly(2026, 12, 8), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))),
            location,
            warningConditions);

    [Fact]
    public void 場所の無い予定はNoLocationSchedulesに場所のある予定は場所名毎にLocatedSchedulesにグルーピングされてまとめられる()
    {
        var items = new[]
        {
            CreateReadModel("event-1", null),
            CreateReadModel("event-2", new LocationName("東京")),
            CreateReadModel("event-3", new LocationName("大阪")),
        };

        var (noLocationSchedules, locatedSchedules) = ScheduleOutlineAssembler.Assemble(items);

        Assert.Equal(new ScheduleId("event-1"), Assert.Single(noLocationSchedules!.Outlines).ScheduleId);
        Assert.Equal(
            [(new LocationName("大阪"), new ScheduleId("event-3")), (new LocationName("東京"), new ScheduleId("event-2"))],
            locatedSchedules.Groups.Select(group => (group.LocationName, Assert.Single(group.Schedules.Outlines).ScheduleId)));
    }

    [Fact]
    public void 場所の無い予定が無い場合はNoLocationSchedulesがnullになる()
    {
        var items = new[] { CreateReadModel("event-1", new LocationName("東京")) };

        var (noLocationSchedules, _) = ScheduleOutlineAssembler.Assemble(items);

        Assert.Null(noLocationSchedules);
    }

    [Fact]
    public void 場所のある予定が無い場合はLocatedSchedulesが空になる()
    {
        var items = new[] { CreateReadModel("event-1", null) };

        var (_, locatedSchedules) = ScheduleOutlineAssembler.Assemble(items);

        Assert.Empty(locatedSchedules.Groups);
    }

    [Fact]
    public void 同じ場所の複数の予定は1つのScheduleOutlinesにまとまる()
    {
        var tokyo = new LocationName("東京");
        var items = new[]
        {
            CreateReadModel("event-1", tokyo),
            CreateReadModel("event-2", tokyo),
        };

        var (_, locatedSchedules) = ScheduleOutlineAssembler.Assemble(items);

        var group = Assert.Single(locatedSchedules.Groups);
        Assert.Equal(2, group.Schedules.Outlines.Count);
    }

    [Fact]
    public void ReadModelのオフセット警告条件はOutlineの判定日警告条件に変換される()
    {
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
        });
        var items = new[] { CreateReadModel("event-1", null, warningConditions) };

        var (noLocationSchedules, _) = ScheduleOutlineAssembler.Assemble(items);

        var outline = Assert.Single(noLocationSchedules!.Outlines);
        Assert.NotNull(outline.WarningConditions);
        var warningCondition = Assert.Single(outline.WarningConditions.Conditions);
        Assert.Equal(new WarningJudgmentDate(new DateOnly(2026, 12, 7)), warningCondition.Key);
        Assert.True(warningCondition.Value.Value.SetEquals(new[] { WeatherCondition.Rain }));
    }

    [Fact]
    public void ReadModelの警告条件がnullの場合はOutlineの警告条件もnullになる()
    {
        var items = new[] { CreateReadModel("event-1", null, null) };

        var (noLocationSchedules, _) = ScheduleOutlineAssembler.Assemble(items);

        var outline = Assert.Single(noLocationSchedules!.Outlines);
        Assert.Null(outline.WarningConditions);
    }
}
