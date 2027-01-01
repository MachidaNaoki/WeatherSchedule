using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingNotifyWeatherWarningsUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var targets = new WeatherWarningTargets(
            new LocationGroupedScheduleWarningTargets(new Dictionary<LocationName, ScheduleWarningTargets>()),
            new Dictionary<LocationName, GeoCoordinate>());
        using var cancellationTokenSource = new CancellationTokenSource();
        var innerMock = new Mock<INotifyWeatherWarningsUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(targets, cancellationTokenSource.Token))
            .ReturnsAsync((NotifyWeatherWarningsResult)new NoWeatherWarnings());
        var entries = new List<LogEntry>();
        var useCase = new LoggingNotifyWeatherWarningsUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingNotifyWeatherWarningsUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(targets, cancellationTokenSource.Token);

        Assert.True(result is NoWeatherWarnings);
        Assert.Contains(entries, entry => entry.Message == "NotifyWeatherWarningsUseCaseを開始しました");
    }
}
