using Moq;

namespace Infrastructure.Tests;

internal static class TestTimeProvider
{
    // 実行環境のタイムゾーンに結果が左右されないよう、現地時刻は日本時間(UTC+9)に固定する
    private static readonly TimeZoneInfo JapanTimeZone =
        TimeZoneInfo.CreateCustomTimeZone("Test Japan Standard Time", TimeSpan.FromHours(9), "Test Japan Standard Time", "Test Japan Standard Time");

    public static TimeProvider At(DateTimeOffset now)
    {
        var timeProviderMock = new Mock<TimeProvider>();
        timeProviderMock.Setup(p => p.GetUtcNow()).Returns(now.ToUniversalTime());
        timeProviderMock.Setup(p => p.LocalTimeZone).Returns(JapanTimeZone);
        return timeProviderMock.Object;
    }
}
