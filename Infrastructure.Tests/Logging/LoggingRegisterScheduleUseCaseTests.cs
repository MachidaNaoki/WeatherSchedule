using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingRegisterScheduleUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡されUseCase名が記録される()
    {
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 12, 31)), new DateOnly(2026, 12, 31), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var location = new LocationName("東京");
        var description = new ScheduleDescription("議題");
        var innerMock = new Mock<IRegisterScheduleUseCase>();
        var entries = new List<LogEntry>();
        var useCase = new LoggingRegisterScheduleUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingRegisterScheduleUseCase>>(entries).Object);

        await useCase.ExecuteAsync(title, period, location, description, null);

        innerMock.Verify(u => u.ExecuteAsync(title, period, location, description, null), Times.Once());
        Assert.Contains(entries, entry => entry.Message == "RegisterScheduleUseCaseを開始しました");
    }
}
