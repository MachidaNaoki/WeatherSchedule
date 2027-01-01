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

    private static void AssertScheduleHoldsTitleAndPeriodAndLocationAndDescription(LocationName? location)
    {
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new DateOnly(2026, 11, 21), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var description = new ScheduleDescription("会議の詳細");

        var schedule = new Schedule(title, period, location, description);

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
        var period = new SchedulePeriod(new DateOnly(2026, 11, 21), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var location = new LocationName("東京");
        var description = new ScheduleDescription("会議の詳細");

        var schedule = new Schedule(identity, title, period, location, description);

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
        var period = new SchedulePeriod(new DateOnly(2026, 11, 21), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var schedule = new Schedule(identity, title, period, new LocationName("東京"), new ScheduleDescription("会議の詳細"));
        var newTitle = new ScheduleTitle("別の予定");
        var newPeriod = new SchedulePeriod(new DateOnly(2026, 11, 22), new DateOnly(2026, 11, 22), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var newLocation = new LocationName("大阪");
        var newDescription = new ScheduleDescription("別の予定の詳細");

        schedule.Update(newTitle, newPeriod, newLocation, newDescription);

        Assert.Equal(newTitle, schedule.Title);
        Assert.Equal(newPeriod, schedule.Period);
        Assert.Equal(newLocation, schedule.Location);
        Assert.Equal(newDescription, schedule.Description);
    }

    [Fact]
    public void Deleteを呼ぶとIsDeletedがtrueになる()
    {
        var identity = new ScheduleIdentity(new ScheduleId("event-1"), "etag-1");
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new DateOnly(2026, 11, 21), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var schedule = new Schedule(identity, title, period, new LocationName("東京"), new ScheduleDescription(""));

        schedule.Delete();

        Assert.True(schedule.IsDeleted);
    }
}
