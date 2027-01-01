using Microsoft.Windows.AppNotifications;

namespace Infrastructure;

// Windows App SDKへの通知の登録。作ると登録し、Disposeで解除する。プロセスで1回だけ作るものなので、コンポジションルートで使う
public sealed class WindowsAppNotificationRegistration : IDisposable
{
    // 通知がクリックされると、Windows App SDKがこの引数を付けてexeを起動する
    private const string ClickedArgument = "----AppNotificationActivated:";

    public WindowsAppNotificationRegistration() => AppNotificationManager.Default.Register();

    public void Dispose() => AppNotificationManager.Default.Unregister();

    public static bool IsLaunchedByClick(IReadOnlyList<string> args)
        => args.Count > 0 && args[0].StartsWith(ClickedArgument, StringComparison.Ordinal);

    // クリックされても何もしないが、登録して受け取っておく。受け取らずに終わると、次に実行したバッチの登録解除が約30秒待たされる
    public static void ReceiveClick()
    {
        using var registration = new WindowsAppNotificationRegistration();
    }
}
