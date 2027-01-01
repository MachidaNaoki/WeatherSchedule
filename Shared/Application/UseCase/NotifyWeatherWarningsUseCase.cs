using Domain;

namespace Application;

public interface INotifyWeatherWarningsUseCase
{
    Task<NotifyWeatherWarningsResult> ExecuteAsync(WeatherWarningTargets targets, CancellationToken cancellationToken = default);
}

public sealed class NotifyWeatherWarningsUseCase(
    IWeatherQueryRepository weatherQueryRepository,
    IWeatherWarningNotifier notifier) : INotifyWeatherWarningsUseCase
{
    public async Task<NotifyWeatherWarningsResult> ExecuteAsync(WeatherWarningTargets targets, CancellationToken cancellationToken = default)
    {
        var weathersByLocation = await FetchWeathersAsync(targets, cancellationToken);
        var notifications = weathersByLocation
            .SelectMany(pair => targets.Schedules.Groups[pair.Key].Targets
                .Select(target => ToNotification(pair.Key, target, pair.Value)))
            .OfType<WeatherWarningNotification>()
            .ToList();
        if (notifications.Count == 0)
        {
            return new NoWeatherWarnings();
        }

        await notifier.NotifyAsync(notifications, cancellationToken);
        return new WeatherWarningsNotified();
    }

    private async Task<IReadOnlyDictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>> FetchWeathersAsync(
        WeatherWarningTargets targets, CancellationToken cancellationToken)
    {
        var datesByLocation = targets.Schedules.WarningDatesByLocation.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlySet<DateOnly>)pair.Value.Select(date => date.Value).ToHashSet());
        var datesByCoordinate = CoordinateDatesResolver.ResolveByCoordinate(targets.Coordinates, datesByLocation);
        var weathersByCoordinate = await weatherQueryRepository.GetDailyForecastAsync(datesByCoordinate, cancellationToken);

        return LocationWeatherResolver.ResolveByLocation(targets.Coordinates, weathersByCoordinate);
    }

    // 警告条件に合致した日が無い予定は通知しないため、nullを返す
    private static WeatherWarningNotification? ToNotification(
        LocationName location, ScheduleWarningTarget target, IReadOnlyDictionary<DateOnly, WeatherCondition> weathersByDate)
        => target.WarningConditions.FindWarningReason(weathersByDate) is { } reason
            ? new WeatherWarningNotification(target.Title, target.Period, location, reason)
            : null;
}

// 警告条件に合致した予定を通知した
public sealed record WeatherWarningsNotified;

// 警告条件に合致した予定が無く、通知しなかった
public sealed record NoWeatherWarnings;

public union NotifyWeatherWarningsResult(WeatherWarningsNotified, NoWeatherWarnings);
