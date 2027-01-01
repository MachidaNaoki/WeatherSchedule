using Application;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingCheckLoginStatusUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var innerMock = new Mock<ICheckLoginStatusUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(cancellationTokenSource.Token))
            .ReturnsAsync((LoginStatus)new NotLoggedIn());
        var entries = new List<LogEntry>();
        var useCase = new LoggingCheckLoginStatusUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingCheckLoginStatusUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(cancellationTokenSource.Token);

        Assert.True(result is NotLoggedIn);
        Assert.Contains(entries, entry => entry.Message == "CheckLoginStatusUseCaseを開始しました");
    }
}
