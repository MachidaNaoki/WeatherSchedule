using Application;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingLogoutUseCaseTests
{
    [Fact]
    public async Task 実行すると内側が呼ばれUseCase名が記録される()
    {
        var innerMock = new Mock<ILogoutUseCase>();
        var entries = new List<LogEntry>();
        var useCase = new LoggingLogoutUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingLogoutUseCase>>(entries).Object);

        await useCase.ExecuteAsync();

        innerMock.Verify(u => u.ExecuteAsync(), Times.Once());
        Assert.Contains(entries, entry => entry.Message == "LogoutUseCaseを開始しました");
    }
}
