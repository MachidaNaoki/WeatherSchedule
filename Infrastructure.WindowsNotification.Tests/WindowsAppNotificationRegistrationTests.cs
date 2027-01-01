namespace Infrastructure.Tests;

// 登録と解除はOSとのやりとりのためテストしない。起動の引数の判定だけを確かめる
public class WindowsAppNotificationRegistrationTests
{
    [Fact]
    public void 通知のクリックで付く引数で起動された場合はtrueを返す()
    {
        var result = WindowsAppNotificationRegistration.IsLaunchedByClick(new[] { "----AppNotificationActivated:", "-Embedding" });

        Assert.True(result);
    }

    [Theory]
    [InlineData] // 引数なし
    [InlineData("2026-12-28", "2027-01-03")]
    public void 通知のクリック以外で起動された場合はfalseを返す(params string[] args)
    {
        var result = WindowsAppNotificationRegistration.IsLaunchedByClick(args);

        Assert.False(result);
    }
}
