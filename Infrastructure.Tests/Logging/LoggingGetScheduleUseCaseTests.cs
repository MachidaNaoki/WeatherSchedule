using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingGetScheduleUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var id = new ScheduleId("event-1");
        var innerMock = new Mock<IGetScheduleUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(id))
            .ReturnsAsync((GetScheduleResult)new GetScheduleNotFound());
        var entries = new List<LogEntry>();
        var useCase = new LoggingGetScheduleUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingGetScheduleUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(id);

        Assert.True(result is GetScheduleNotFound);
        Assert.Contains(entries, entry => entry.Message == "GetScheduleUseCaseを開始しました");
    }
}
