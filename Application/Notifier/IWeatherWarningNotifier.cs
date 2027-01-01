namespace Application;

public interface IWeatherWarningNotifier
{
    Task NotifyAsync(IReadOnlyList<WeatherWarningNotification> notifications, CancellationToken cancellationToken = default);
}
