using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class ScheduleWarningTargetAssemblerTests
{
    private static readonly SchedulePeriod Period =
        new(new ScheduleStartDate(new DateOnly(2026, 12, 8)), new DateOnly(2026, 12, 8), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));

    private static WeatherWarningConditions RainOnPreviousDay() => new(new Dictionary<DayOffset, WarningConditionSet>
    {
        [new DayOffset(-1)] = new WarningConditionSet(new[] { WeatherCondition.Rain }),
    });

    private static ScheduleWarningSource CreateSource(string title, LocationName? location, WeatherWarningConditions? warningConditions)
        => new(new ScheduleTitle(title), Period, location, warningConditions);

    [Fact]
    public void 場所と警告条件の両方がある予定だけが対象になる()
    {
        var items = new[]
        {
            CreateSource("会議A", null, null),
            CreateSource("会議B", new LocationName("東京"), null),
            CreateSource("会議C", null, RainOnPreviousDay()),
            CreateSource("会議D", new LocationName("東京"), RainOnPreviousDay()),
        };

        var grouped = ScheduleWarningTargetAssembler.Assemble(items);

        var group = Assert.Single(grouped.Groups);
        Assert.Equal(new LocationName("東京"), group.Key);
        Assert.Equal(new ScheduleTitle("会議D"), Assert.Single(group.Value.Targets).Title);
    }

    [Fact]
    public void 対象は場所名毎にまとめられる()
    {
        var items = new[]
        {
            CreateSource("会議A", new LocationName("東京"), RainOnPreviousDay()),
            CreateSource("会議B", new LocationName("大阪"), RainOnPreviousDay()),
            CreateSource("会議C", new LocationName("東京"), RainOnPreviousDay()),
        };

        var grouped = ScheduleWarningTargetAssembler.Assemble(items);

        Assert.Equal(2, grouped.Groups.Count);
        Assert.Equal(
            new[] { new ScheduleTitle("会議A"), new ScheduleTitle("会議C") },
            grouped.Groups[new LocationName("東京")].Targets.Select(target => target.Title));
        Assert.Equal(new ScheduleTitle("会議B"), Assert.Single(grouped.Groups[new LocationName("大阪")].Targets).Title);
    }

    [Fact]
    public void 対象には予定のタイトルと期間と判定日に変換した警告条件が入る()
    {
        var items = new[] { CreateSource("会議A", new LocationName("東京"), RainOnPreviousDay()) };

        var group = Assert.Single(ScheduleWarningTargetAssembler.Assemble(items).Groups);

        var target = Assert.Single(group.Value.Targets);
        Assert.Equal(new ScheduleTitle("会議A"), target.Title);
        Assert.Equal(Period, target.Period);
        var warningCondition = Assert.Single(target.WarningConditions.Conditions);
        Assert.Equal(new WarningJudgmentDate(new DateOnly(2026, 12, 7)), warningCondition.Key);
        Assert.True(warningCondition.Value.Value.SetEquals(new[] { WeatherCondition.Rain }));
    }
}
