using Application;
using Moq;
using Xunit;

namespace Application.Tests;

public class LogoutUseCaseTests
{
    [Fact]
    public async Task 実行すると認証のLogoutAsyncが呼ばれる()
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        var useCase = new LogoutUseCase(authenticatorMock.Object);

        await useCase.ExecuteAsync();

        authenticatorMock.Verify(a => a.LogoutAsync(), Times.Once());
    }
}
