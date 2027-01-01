using Application;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Presentation;

public partial class LoginWaitingViewModel(ILoginUseCase loginUseCase) : ObservableObject
{
    private CancellationTokenSource cancellationTokenSource = new();

    public event EventHandler? LoginSucceeded;

    // ログインの拒否は結果のケースで返る(想定内)。想定外の例外はcatchせず、グローバル例外ハンドラに任せる。
    // その場合も待機画面は開いたままで、再試行ボタンから再実行できる。
    public async Task StartLoginAsync()
    {
        try
        {
            switch (await loginUseCase.ExecuteAsync(cancellationTokenSource.Token))
            {
                case Application.LoginSucceeded:
                    LoginSucceeded?.Invoke(this, EventArgs.Empty);
                    break;
                case LoginDenied:
                    break;
            }
        }
        // 再試行ボタンで自分で前回分を取り消した結果なので、失敗ではない
        catch (OperationCanceledException)
        {
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ReopenLoginButtonClicked()
    {
        cancellationTokenSource.Cancel();
        cancellationTokenSource.Dispose();
        cancellationTokenSource = new CancellationTokenSource();
        await StartLoginAsync();
    }
}
