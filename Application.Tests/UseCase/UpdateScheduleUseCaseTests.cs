using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class UpdateScheduleUseCaseTests
{
    private static readonly ScheduleIdentity Identity = new(new ScheduleId("event-1"), "etag-1");

    private static readonly SchedulePeriod NewPeriod = new(new ScheduleStartDate(new DateOnly(2026, 11, 22)), new DateOnly(2026, 11, 22), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));

    private static readonly WeatherWarningConditions NewWarningConditions = new(new Dictionary<DayOffset, WarningConditionSet>
    {
        [new DayOffset(1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
    });

    private static Schedule CreateExistingSchedule() => new(
        Identity,
        new ScheduleTitle("会議"),
        new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))),
        new LocationName("東京"),
        new ScheduleDescription("会議の詳細"),
        new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>()));

    private static Task<UpdateScheduleResult> ExecuteAsync(Mock<IScheduleRepository> repositoryMock, LocationName? location = null)
        => new UpdateScheduleUseCase(repositoryMock.Object).ExecuteAsync(
            Identity,
            new ScheduleTitle("別の予定"),
            NewPeriod,
            location,
            new ScheduleDescription("別の予定の詳細"),
            NewWarningConditions);

    [Theory]
    [InlineData("大阪")]
    [InlineData(null)]
    public async Task 値オブジェクトを渡して実行すると成功しロードしたScheduleを遷移させて保存する(string? locationName)
    {
        var existingSchedule = CreateExistingSchedule();
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(Identity)).ReturnsAsync((ScheduleLoadResult)existingSchedule);
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<Schedule>())).ReturnsAsync((ScheduleSaveResult)new ScheduleSaveSucceeded());
        var location = locationName is null ? null : new LocationName(locationName);

        var result = await ExecuteAsync(repositoryMock, location);

        Assert.True(result is UpdateScheduleSucceeded);
        repositoryMock.Verify(
            r => r.SaveAsync(It.Is<Schedule>(s => s == existingSchedule && s.Title == new ScheduleTitle("別の予定") && s.Period == NewPeriod && s.Location == location && s.Description == new ScheduleDescription("別の予定の詳細") && s.WarningConditions == NewWarningConditions)),
            Times.Once());
    }

    [Fact]
    public async Task 読み込みが他で変更済みのため失敗するとChangedByOthersで失敗しSaveAsyncは呼ばれない()
    {
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(Identity)).ReturnsAsync((ScheduleLoadResult)new ScheduleLoadChangedByOthers());

        var result = await ExecuteAsync(repositoryMock);

        Assert.True(result is UpdateScheduleChangedByOthers);
        repositoryMock.Verify(r => r.SaveAsync(It.IsAny<Schedule>()), Times.Never());
    }

    [Fact]
    public async Task 保存が他で変更済みのため失敗するとChangedByOthersで失敗する()
    {
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(Identity)).ReturnsAsync((ScheduleLoadResult)CreateExistingSchedule());
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<Schedule>())).ReturnsAsync((ScheduleSaveResult)new ScheduleSaveChangedByOthers());

        var result = await ExecuteAsync(repositoryMock);

        Assert.True(result is UpdateScheduleChangedByOthers);
    }
}
