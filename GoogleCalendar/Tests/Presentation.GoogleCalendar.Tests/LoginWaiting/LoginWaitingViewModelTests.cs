using System.Diagnostics;
using Application;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class LoginWaitingViewModelTests
{
    [Fact]
    public async Task ログインに成功するとLoginSucceededイベントが発火する()
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.LoginAsync(It.IsAny<CancellationToken>())).ReturnsAsync((LoginResult)new LoginSucceeded());
        var viewModel = new LoginWaitingViewModel(new LoginUseCase(authenticatorMock.Object));
        var raised = false;
        viewModel.LoginSucceeded += (_, _) => raised = true;

        await viewModel.StartLoginAsync();

        Assert.True(raised);
    }

    [Fact]
    public async Task ログインが拒否されるとLoginSucceededイベントは発火しない()
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        authenticatorMock.Setup(a => a.LoginAsync(It.IsAny<CancellationToken>())).ReturnsAsync((LoginResult)new LoginDenied());
        var viewModel = new LoginWaitingViewModel(new LoginUseCase(authenticatorMock.Object));
        var succeeded = false;
        viewModel.LoginSucceeded += (_, _) => succeeded = true;

        await viewModel.StartLoginAsync();

        Assert.False(succeeded);
    }

    [Fact]
    public async Task 再試行ボタンを押すと前回の試行がキャンセルされ例外を出さずに新しいTokenでログインが再実行される()
    {
        var authenticatorMock = new Mock<IGoogleAccountAuthenticator>();
        var firstCallStarted = new TaskCompletionSource();
        var callCount = 0;
        var firstToken = default(CancellationToken);
        var secondToken = default(CancellationToken);
        authenticatorMock.Setup(a => a.LoginAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(async token =>
            {
                callCount++;
                if (callCount == 1)
                {
                    firstToken = token;
                    firstCallStarted.SetResult();
                    // 取り消されるとOperationCanceledException(TaskCanceledException)がそのまま上に通る。
                    await Task.Delay(Timeout.Infinite, token);
                    throw new UnreachableException();
                }

                secondToken = token;
                return new LoginSucceeded();
            });
        var viewModel = new LoginWaitingViewModel(new LoginUseCase(authenticatorMock.Object));

        var firstLoginTask = viewModel.StartLoginAsync();
        await firstCallStarted.Task;
        await viewModel.ReopenLoginButtonClickedCommand.ExecuteAsync(null);
        await firstLoginTask;

        Assert.True(firstToken.IsCancellationRequested);
        Assert.NotEqual(firstToken, secondToken);
    }
}
