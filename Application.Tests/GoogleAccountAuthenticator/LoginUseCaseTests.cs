using Application;
using Moq;
using Xunit;

namespace Application.Tests;

public class LoginUseCaseTests
{
    [Fact]
    public async Task 認証のLoginAsyncが成功するとSucceededを返す()
    {
        var result = await ExecuteWithLoginResultAsync(new LoginSucceeded());

        Assert.True(result is LoginSucceeded);
    }

    [Fact]
    public async Task 認証のLoginAsyncが拒否されるとDeniedを返す()
    {
        var result = await ExecuteWithLoginResultAsync(new LoginDenied());

        Assert.True(result is LoginDenied);
    }

    [Fact]
    public async Task 渡されたCancellationTokenが認証のLoginAsyncに渡される()
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.LoginAsync(It.IsAny<CancellationToken>())).ReturnsAsync((LoginResult)new LoginSucceeded());
        var useCase = new LoginUseCase(authenticatorMock.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(cancellationTokenSource.Token);

        authenticatorMock.Verify(a => a.LoginAsync(cancellationTokenSource.Token), Times.Once());
    }

    private static async Task<LoginResult> ExecuteWithLoginResultAsync(LoginResult loginResult)
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.LoginAsync(It.IsAny<CancellationToken>())).ReturnsAsync(loginResult);
        var useCase = new LoginUseCase(authenticatorMock.Object);

        return await useCase.ExecuteAsync(CancellationToken.None);
    }
}
