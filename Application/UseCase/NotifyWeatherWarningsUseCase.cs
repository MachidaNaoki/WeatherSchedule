using Domain;

namespace Application;

public sealed class NotifyWeatherWarningsUseCase(
    IScheduleWarningSourceQueryRepository scheduleWarningSourceQueryRepository,
    IRegisteredLocationCoordinatesQueryRepository registeredLocationCoordinatesQueryRepository,
    IWeatherQueryRepository weatherQueryRepository,
    IWeatherWarningNotifier notifier)
{
    public async Task ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var items = await scheduleWarningSourceQueryRepository.ListAsync(period, cancellationToken);
        var targets = ScheduleWarningTargetAssembler.Assemble(items);
        if (targets.Groups.Count == 0)
        {
            return;
        }

        // 未登録の場所は天気が取れないため、ここで対象から外れる
        var registeredLocations = await registeredLocationCoordinatesQueryRepository.GetRegisteredCoordinatesAsync(
            targets.Groups.Keys.ToHashSet(), cancellationToken);
        if (registeredLocations.Count == 0)
        {
            return;
        }

        var weathersByLocation = await FetchWeathersAsync(targets, registeredLocations, cancellationToken);
        var notifications = weathersByLocation
            .SelectMany(pair => targets.Groups[pair.Key].Targets
                .Select(target => ToNotification(pair.Key, target, pair.Value)))
            .OfType<WeatherWarningNotification>()
            .ToList();
        if (notifications.Count == 0)
        {
            return;
        }

        await notifier.NotifyAsync(notifications, cancellationToken);
    }

    private async Task<IReadOnlyDictionary<LocationName, IReadOnlyDictionary<DateOnly, WeatherCondition>>> FetchWeathersAsync(
        LocationGroupedScheduleWarningTargets targets,
        IReadOnlyDictionary<LocationName, GeoCoordinate> registeredLocations,
        CancellationToken cancellationToken)
    {
        var datesByLocation = targets.WarningDatesByLocation.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlySet<DateOnly>)pair.Value.Select(date => date.Value).ToHashSet());
        var datesByCoordinate = CoordinateDatesResolver.ResolveByCoordinate(registeredLocations, datesByLocation);
        var weathersByCoordinate = await weatherQueryRepository.GetDailyForecastAsync(datesByCoordinate, cancellationToken);

        return LocationWeatherResolver.ResolveByLocation(registeredLocations, weathersByCoordinate);
    }

    // 警告条件に合致した日が無い予定は通知しないため、nullを返す
    private static WeatherWarningNotification? ToNotification(
        LocationName location, ScheduleWarningTarget target, IReadOnlyDictionary<DateOnly, WeatherCondition> weathersByDate)
        => target.WarningConditions.FindWarningReason(weathersByDate) is { } reason
            ? new WeatherWarningNotification(target.Title, target.Period, location, reason)
            : null;
}
