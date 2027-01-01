using Application;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace Infrastructure;

// Windows App SDKのトースト通知で、予定1件につき1つのトーストを出す。OSとのやりとりのため自動テストはしない
// 使う前に、コンポジションルートでWindowsAppNotificationRegistrationを作って登録しておく
public sealed class WindowsAppNotificationWeatherWarningNotifier : IWeatherWarningNotifier
{
    public Task NotifyAsync(IReadOnlyList<WeatherWarningNotification> notifications, CancellationToken cancellationToken = default)
    {
        foreach (var notification in notifications)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var content = WeatherWarningToastContentFormatter.Format(notification);
            var appNotification = new AppNotificationBuilder()
                .AddText(content.Title)
                .AddText(content.Schedule)
                .AddText(content.Reason)
                // 天気データの出典。Open-Meteoのライセンスでリンクが求められているが、本文にはリンクを置けないためボタンにする
                .AddButton(new AppNotificationButton("Weather data by Open-Meteo.com")
                    .SetInvokeUri(new Uri("https://open-meteo.com/")))
                .BuildNotification();
            AppNotificationManager.Default.Show(appNotification);
        }

        return Task.CompletedTask;
    }
}
