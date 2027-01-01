using Application;
using Domain;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingRegisterLocationMasterUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        var locationName = new LocationName("東京");
        var coordinate = new GeoCoordinate(35m, 139m);
        var innerMock = new Mock<IRegisterLocationMasterUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(locationName, coordinate))
            .ReturnsAsync((LocationMasterRegistrationResult)new LocationMasterRegistrationDuplicateName());
        var entries = new List<LogEntry>();
        var useCase = new LoggingRegisterLocationMasterUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingRegisterLocationMasterUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(locationName, coordinate);

        Assert.True(result is LocationMasterRegistrationDuplicateName);
        Assert.Contains(entries, entry => entry.Message == "RegisterLocationMasterUseCaseを開始しました");
    }
}
