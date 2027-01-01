using Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggedUseCaseServiceCollectionExtensionsTests
{
    [Fact]
    public async Task 登録したIFを解決して実行するとUseCaseが実行され記録も残る()
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.GetLoginStatusAsync(CancellationToken.None)).ReturnsAsync((LoginStatus)new LoggedIn());
        var entries = new List<LogEntry>();
        var services = new ServiceCollection();
        services.AddSingleton(authenticatorMock.Object);
        services.AddSingleton(LoggerMock.Create<ILogger<LoggingCheckLoginStatusUseCase>>(entries).Object);
        services.AddLoggedUseCase<ICheckLoginStatusUseCase, CheckLoginStatusUseCase, LoggingCheckLoginStatusUseCase>();
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<ICheckLoginStatusUseCase>().ExecuteAsync(CancellationToken.None);

        Assert.True(result is LoggedIn);
        Assert.Contains(entries, entry => entry.Message == "CheckLoginStatusUseCaseを開始しました");
    }
}
