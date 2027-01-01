using Application;
using Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggedUseCaseServiceCollectionExtensionsTests
{
    [Fact]
    public async Task 登録したIFを解決して実行するとUseCaseが実行され記録も残る()
    {
        var expected = new List<LocationName> { new("東京") };
        var queryRepositoryMock = new Mock<IScheduleLocationQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(expected);
        var entries = new List<LogEntry>();
        var services = new ServiceCollection();
        services.AddSingleton(queryRepositoryMock.Object);
        services.AddSingleton(LoggerMock.Create<ILogger<LoggingGetScheduleLocationsUseCase>>(entries).Object);
        services.AddLoggedUseCase<IGetScheduleLocationsUseCase, GetScheduleLocationsUseCase, LoggingGetScheduleLocationsUseCase>();
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IGetScheduleLocationsUseCase>().ExecuteAsync();

        Assert.Same(expected, result);
        Assert.Contains(entries, entry => entry.Message == "GetScheduleLocationsUseCaseを開始しました");
    }
}
