using Domain;
using Xunit;

namespace Domain.Tests;

public class ScheduleTests
{
    [Theory]
    [InlineData("東京")]
    [InlineData(null)]
    public void 生成時にTitleとPeriodとLocationとDescriptionを保持する(string? locationName)
    {
        AssertScheduleHoldsTitleAndPeriodAndLocationAndDescription(locationName is null ? null : new LocationName(locationName));
    }

    [Fact]
    public void 警告条件を渡すとWarningConditionsを保持する()
    {
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var description = new ScheduleDescription("会議の詳細");
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
        });

        var schedule = new Schedule(title, period, new LocationName("東京"), description, warningConditions);

        Assert.Equal(warningConditions.Conditions, schedule.WarningConditions.Conditions);
    }

    [Fact]
    public void 空の警告条件を渡すと空のまま保持する()
    {
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var description = new ScheduleDescription("会議の詳細");

        var schedule = new Schedule(title, period, new LocationName("東京"), description, EmptyWarningConditions());

        Assert.Empty(schedule.WarningConditions.Conditions);
    }

    private static void AssertScheduleHoldsTitleAndPeriodAndLocationAndDescription(LocationName? location)
    {
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var description = new ScheduleDescription("会議の詳細");

        var schedule = new Schedule(title, period, location, description, EmptyWarningConditions());

        Assert.Equal(title, schedule.Title);
        Assert.Equal(period, schedule.Period);
        Assert.Equal(location, schedule.Location);
        Assert.Equal(description, schedule.Description);
    }

    [Fact]
    public void Load用コンストラクタで生成時にIdentityとTitleとPeriodとLocationとDescriptionを保持する()
    {
        var identity = new ScheduleIdentity(new ScheduleId("event-1"), "etag-1");
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var location = new LocationName("東京");
        var description = new ScheduleDescription("会議の詳細");

        var schedule = new Schedule(identity, title, period, location, description, EmptyWarningConditions());

        Assert.Equal(identity, schedule.Identity);
        Assert.Equal(title, schedule.Title);
        Assert.Equal(period, schedule.Period);
        Assert.Equal(location, schedule.Location);
        Assert.Equal(description, schedule.Description);
    }

    [Fact]
    public void Updateを呼ぶとTitleとPeriodとLocationとDescriptionが遷移する()
    {
        var identity = new ScheduleIdentity(new ScheduleId("event-1"), "etag-1");
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var schedule = new Schedule(identity, title, period, new LocationName("東京"), new ScheduleDescription("会議の詳細"), EmptyWarningConditions());
        var newTitle = new ScheduleTitle("別の予定");
        var newPeriod = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 22)), new DateOnly(2026, 11, 22), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var newLocation = new LocationName("大阪");
        var newDescription = new ScheduleDescription("別の予定の詳細");

        schedule.Update(newTitle, newPeriod, newLocation, newDescription, EmptyWarningConditions());

        Assert.Equal(newTitle, schedule.Title);
        Assert.Equal(newPeriod, schedule.Period);
        Assert.Equal(newLocation, schedule.Location);
        Assert.Equal(newDescription, schedule.Description);
    }

    [Fact]
    public void Updateを呼ぶとWarningConditionsが遷移する()
    {
        var identity = new ScheduleIdentity(new ScheduleId("event-1"), "etag-1");
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var schedule = new Schedule(identity, title, period, new LocationName("東京"), new ScheduleDescription("会議の詳細"), EmptyWarningConditions());
        var newWarningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
        });

        schedule.Update(title, period, new LocationName("東京"), new ScheduleDescription("会議の詳細"), newWarningConditions);

        Assert.Equal(newWarningConditions.Conditions, schedule.WarningConditions.Conditions);
    }

    [Fact]
    public void Deleteを呼ぶとIsDeletedがtrueになる()
    {
        var identity = new ScheduleIdentity(new ScheduleId("event-1"), "etag-1");
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var schedule = new Schedule(identity, title, period, new LocationName("東京"), new ScheduleDescription(""), EmptyWarningConditions());

        schedule.Delete();

        Assert.True(schedule.IsDeleted);
    }

    private static WeatherWarningConditions EmptyWarningConditions() =>
        new(new Dictionary<DayOffset, WarningConditionSet>());
}
