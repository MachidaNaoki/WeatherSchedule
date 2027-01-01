using Application;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingGetWeatherWarningTargetsUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 12, 31), new DateTime(2027, 1, 1));
        using var cancellationTokenSource = new CancellationTokenSource();
        var innerMock = new Mock<IGetWeatherWarningTargetsUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(period, cancellationTokenSource.Token))
            .ReturnsAsync((GetWeatherWarningTargetsResult)new NoWeatherWarningTargetSchedules());
        var entries = new List<LogEntry>();
        var useCase = new LoggingGetWeatherWarningTargetsUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingGetWeatherWarningTargetsUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(period, cancellationTokenSource.Token);

        Assert.True(result is NoWeatherWarningTargetSchedules);
        Assert.Contains(entries, entry => entry.Message == "GetWeatherWarningTargetsUseCaseを開始しました");
    }
}
