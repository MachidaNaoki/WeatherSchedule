using Application;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class LogoutViewModelTests
{
    [Fact]
    public void LogoutMenuItemClickedCommandを実行するとLogoutConfirmationRequestedイベントが発火する()
    {
        var viewModel = new LogoutViewModel(TestScopeFactory.Of(new LogoutUseCase(new Mock<IGoogleAccountAuthenticator>().Object)));
        var raised = false;
        viewModel.LogoutConfirmationRequested += (_, _) => raised = true;

        viewModel.LogoutMenuItemClickedCommand.Execute(null);

        Assert.True(raised);
    }

    [Fact]
    public async Task LogoutAsyncを呼ぶとLogoutUseCaseが呼ばれる()
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        var viewModel = new LogoutViewModel(TestScopeFactory.Of(new LogoutUseCase(authenticatorMock.Object)));

        await viewModel.LogoutAsync();

        authenticatorMock.Verify(a => a.LogoutAsync(), Times.Once());
    }

    [Fact]
    public async Task LogoutAsyncはログアウトUseCaseのScopeを1つ作りUseCase実行後に破棄する()
    {
        var calls = new List<string>();
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.LogoutAsync()).Callback(() => calls.Add("ログアウト")).Returns(Task.CompletedTask);
        var scopeMock = new Mock<IScope<LogoutUseCase>>();
        scopeMock.Setup(s => s.DisposeAsync()).Callback(() => calls.Add("破棄")).Returns(ValueTask.CompletedTask);
        var scopeFactoryMock = TestScopeFactory.CreateMock(new LogoutUseCase(authenticatorMock.Object), scopeMock);
        var viewModel = new LogoutViewModel(scopeFactoryMock.Object);

        await viewModel.LogoutAsync();

        scopeFactoryMock.Verify(f => f.Create(), Times.Once());
        Assert.Equal(new List<string> { "ログアウト", "破棄" }, calls);
    }
}
