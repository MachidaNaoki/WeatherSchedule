using Application;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

public class LoggingLoginUseCaseTests
{
    [Fact]
    public async Task 実行すると引数がそのまま内側に渡され内側の結果が返りUseCase名が記録される()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var innerMock = new Mock<ILoginUseCase>();
        innerMock.Setup(u => u.ExecuteAsync(cancellationTokenSource.Token))
            .ReturnsAsync((LoginResult)new LoginDenied());
        var entries = new List<LogEntry>();
        var useCase = new LoggingLoginUseCase(
            innerMock.Object, LoggerMock.Create<ILogger<LoggingLoginUseCase>>(entries).Object);

        var result = await useCase.ExecuteAsync(cancellationTokenSource.Token);

        Assert.True(result is LoginDenied);
        Assert.Contains(entries, entry => entry.Message == "LoginUseCaseを開始しました");
    }
}
