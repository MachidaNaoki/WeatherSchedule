using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingDeleteLocationMasterUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var identity = new LocationMasterIdentity(new LocationName("東京"), 1);
        var innerMock = new Mock<IDeleteLocationMasterUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(identity))
            .ReturnsAsync((DeleteLocationMasterResult)new DeleteLocationMasterChangedByOthers());
        var entries = new List<LogEntry>();
        var useCase = new LoggingDeleteLocationMasterUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingDeleteLocationMasterUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(identity);

        Assert.True(result is DeleteLocationMasterChangedByOthers);
        Assert.Contains(entries, entry => entry.Message == "DeleteLocationMasterUseCaseを開始しました");
    }
}
