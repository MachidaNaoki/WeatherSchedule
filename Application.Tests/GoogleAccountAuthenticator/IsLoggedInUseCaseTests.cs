using Application;
using Moq;
using Xunit;

namespace Application.Tests;

public class IsLoggedInUseCaseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task 実行すると認証のIsLoggedInAsyncの結果をそのまま返す(bool isLoggedIn)
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.IsLoggedInAsync(CancellationToken.None)).ReturnsAsync(isLoggedIn);
        var useCase = new IsLoggedInUseCase(authenticatorMock.Object);

        var result = await useCase.ExecuteAsync(CancellationToken.None);

        Assert.Equal(isLoggedIn, result);
    }

    [Fact]
    public async Task 渡されたCancellationTokenが認証のIsLoggedInAsyncに渡される()
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.IsLoggedInAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var useCase = new IsLoggedInUseCase(authenticatorMock.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await useCase.ExecuteAsync(cancellationTokenSource.Token);

        authenticatorMock.Verify(a => a.IsLoggedInAsync(cancellationTokenSource.Token), Times.Once());
    }
}
