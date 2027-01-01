using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingGetLocationWeatherUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var location = new LocationName("東京");
        var dates = new HashSet<DateOnly> { new DateOnly(2026, 12, 31) };
        using var cancellationTokenSource = new CancellationTokenSource();
        var expected = new Dictionary<DateOnly, WeatherCondition> { [new DateOnly(2026, 12, 31)] = WeatherCondition.Rain };
        var innerMock = new Mock<IGetLocationWeatherUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(location, dates, cancellationTokenSource.Token)).ReturnsAsync(expected);
        var entries = new List<LogEntry>();
        var useCase = new LoggingGetLocationWeatherUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingGetLocationWeatherUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(location, dates, cancellationTokenSource.Token);

        Assert.Same(expected, result);
        Assert.Contains(entries, entry => entry.Message == "GetLocationWeatherUseCaseを開始しました");
    }
}
