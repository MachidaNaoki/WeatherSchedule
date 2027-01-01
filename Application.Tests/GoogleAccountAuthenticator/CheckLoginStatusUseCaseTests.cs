using Application;
using Moq;
using Xunit;

namespace Application.Tests;

public class CheckLoginStatusUseCaseTests
{
    [Fact]
    public async Task 認証のGetLoginStatusAsyncがログイン済みを返すとLoggedInを返す()
    {
        var result = await ExecuteWithLoginStatusAsync(new LoggedIn());

        Assert.True(result is LoggedIn);
    }

    [Fact]
    public async Task 認証のGetLoginStatusAsyncが未ログインを返すとNotLoggedInを返す()
    {
        var result = await ExecuteWithLoginStatusAsync(new NotLoggedIn());

        Assert.True(result is NotLoggedIn);
    }

    [Fact]
    public async Task 渡されたCancellationTokenが認証のGetLoginStatusAsyncに渡される()
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.GetLoginStatusAsync(It.IsAny<CancellationToken>())).ReturnsAsync((LoginStatus)new LoggedIn());
        var useCase = new CheckLoginStatusUseCase(authenticatorMock.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(cancellationTokenSource.Token);

        authenticatorMock.Verify(a => a.GetLoginStatusAsync(cancellationTokenSource.Token), Times.Once());
    }

    private static async Task<LoginStatus> ExecuteWithLoginStatusAsync(LoginStatus loginStatus)
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.GetLoginStatusAsync(It.IsAny<CancellationToken>())).ReturnsAsync(loginStatus);
        var useCase = new CheckLoginStatusUseCase(authenticatorMock.Object);

        return await useCase.ExecuteAsync(CancellationToken.None);
    }
}
