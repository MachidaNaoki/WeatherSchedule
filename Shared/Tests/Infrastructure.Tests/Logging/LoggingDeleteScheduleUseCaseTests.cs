using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingDeleteScheduleUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var identity = new ScheduleIdentity(new ScheduleId("event-1"), "version-1");
        var innerMock = new Mock<IDeleteScheduleUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(identity))
            .ReturnsAsync((DeleteScheduleResult)new DeleteScheduleChangedByOthers());
        var entries = new List<LogEntry>();
        var useCase = new LoggingDeleteScheduleUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingDeleteScheduleUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(identity);

        Assert.True(result is DeleteScheduleChangedByOthers);
        Assert.Contains(entries, entry => entry.Message == "DeleteScheduleUseCaseを開始しました");
    }
}
