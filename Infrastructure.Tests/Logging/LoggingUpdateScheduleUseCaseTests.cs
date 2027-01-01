using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingUpdateScheduleUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var identity = new ScheduleIdentity(new ScheduleId("event-1"), "version-1");
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 31)), new DateOnly(2026, 12, 31), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var location = new LocationName("東京");
        var description = new ScheduleDescription("議題");
        var innerMock = new Mock<IUpdateScheduleUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(identity, title, period, location, description, null))
            .ReturnsAsync((UpdateScheduleResult)new UpdateScheduleChangedByOthers());
        var entries = new List<LogEntry>();
        var useCase = new LoggingUpdateScheduleUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingUpdateScheduleUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(identity, title, period, location, description, null);

        Assert.True(result is UpdateScheduleChangedByOthers);
        Assert.Contains(entries, entry => entry.Message == "UpdateScheduleUseCaseを開始しました");
    }
}
