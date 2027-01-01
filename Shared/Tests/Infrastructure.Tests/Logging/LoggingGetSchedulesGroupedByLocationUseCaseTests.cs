using Application;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingGetSchedulesGroupedByLocationUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 12, 31), new DateTime(2027, 1, 1));
        using var cancellationTokenSource = new CancellationTokenSource();
        var expected = new GroupedSchedules([], []);
        var innerMock = new Mock<IGetSchedulesGroupedByLocationUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(period, cancellationTokenSource.Token)).ReturnsAsync(expected);
        var entries = new List<LogEntry>();
        var useCase = new LoggingGetSchedulesGroupedByLocationUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingGetSchedulesGroupedByLocationUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(period, cancellationTokenSource.Token);

        Assert.Same(expected, result);
        Assert.Contains(entries, entry => entry.Message == "GetSchedulesGroupedByLocationUseCaseを開始しました");
    }
}
