using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class DeleteScheduleUseCaseTests
{
    private static readonly ScheduleIdentity Identity = new(new ScheduleId("event-1"), "etag-1");

    private static Schedule CreateExistingSchedule() => new(
        Identity,
        new ScheduleTitle("会議"),
        new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))),
        new LocationName("東京"),
        new ScheduleDescription(""),
        new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>()));

    [Fact]
    public async Task ScheduleIdentityを渡して実行すると成功しロードしたScheduleを削除して保存する()
    {
        var existingSchedule = CreateExistingSchedule();
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(Identity)).ReturnsAsync((ScheduleLoadResult)existingSchedule);
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<Schedule>())).ReturnsAsync((ScheduleSaveResult)new ScheduleSaveSucceeded());

        var result = await new DeleteScheduleUseCase(repositoryMock.Object).ExecuteAsync(Identity);

        Assert.True(result is DeleteScheduleSucceeded);
        repositoryMock.Verify(
            r => r.SaveAsync(It.Is<Schedule>(s => s == existingSchedule && s.IsDeleted)),
            Times.Once());
    }

    [Fact]
    public async Task 読み込みが他で変更済みのため失敗するとChangedByOthersで失敗しSaveAsyncは呼ばれない()
    {
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(Identity)).ReturnsAsync((ScheduleLoadResult)new ScheduleLoadChangedByOthers());

        var result = await new DeleteScheduleUseCase(repositoryMock.Object).ExecuteAsync(Identity);

        Assert.True(result is DeleteScheduleChangedByOthers);
        repositoryMock.Verify(r => r.SaveAsync(It.IsAny<Schedule>()), Times.Never());
    }

    [Fact]
    public async Task 保存が他で変更済みのため失敗するとChangedByOthersで失敗する()
    {
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.LoadAsync(Identity)).ReturnsAsync((ScheduleLoadResult)CreateExistingSchedule());
        repositoryMock.Setup(r => r.SaveAsync(It.IsAny<Schedule>())).ReturnsAsync((ScheduleSaveResult)new ScheduleSaveChangedByOthers());

        var result = await new DeleteScheduleUseCase(repositoryMock.Object).ExecuteAsync(Identity);

        Assert.True(result is DeleteScheduleChangedByOthers);
    }
}
