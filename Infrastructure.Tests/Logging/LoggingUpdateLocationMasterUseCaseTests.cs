using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingUpdateLocationMasterUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var identity = new LocationMasterIdentity(new LocationName("東京"), 1);
        var coordinate = new GeoCoordinate(35m, 139m);
        var innerMock = new Mock<IUpdateLocationMasterUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(identity, coordinate))
            .ReturnsAsync((UpdateLocationMasterResult)new UpdateLocationMasterChangedByOthers());
        var entries = new List<LogEntry>();
        var useCase = new LoggingUpdateLocationMasterUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingUpdateLocationMasterUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(identity, coordinate);

        Assert.True(result is UpdateLocationMasterChangedByOthers);
        Assert.Contains(entries, entry => entry.Message == "UpdateLocationMasterUseCaseを開始しました");
    }
}
