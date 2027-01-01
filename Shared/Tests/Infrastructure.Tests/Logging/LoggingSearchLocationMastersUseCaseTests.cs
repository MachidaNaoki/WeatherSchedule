using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingSearchLocationMastersUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var expected = new List<LocationMasterDto> { new(new LocationMasterIdentity(new LocationName("東京"), 1), new GeoCoordinate(35m, 139m)) };
        var innerMock = new Mock<ISearchLocationMastersUseCase>();
        innerMock.Setup(u => u.ExecuteAsync("東京")).ReturnsAsync(expected);
        var entries = new List<LogEntry>();
        var useCase = new LoggingSearchLocationMastersUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingSearchLocationMastersUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync("東京");

        Assert.Same(expected, result);
        Assert.Contains(entries, entry => entry.Message == "SearchLocationMastersUseCaseを開始しました");
    }
}
