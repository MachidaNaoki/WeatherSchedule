using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingGetScheduleLocationsUseCaseTests
{
    [Fact]
    public async Task 実行すると内側の結果が返りUseCase名が記録される()
    {
        var expected = new List<LocationName> { new("東京") };
        var innerMock = new Mock<IGetScheduleLocationsUseCase>();
        innerMock.Setup(u => u.ExecuteAsync()).ReturnsAsync(expected);
        var entries = new List<LogEntry>();
        var useCase = new LoggingGetScheduleLocationsUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingGetScheduleLocationsUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync();

        Assert.Same(expected, result);
        Assert.Contains(entries, entry => entry.Message == "GetScheduleLocationsUseCaseを開始しました");
    }
}
