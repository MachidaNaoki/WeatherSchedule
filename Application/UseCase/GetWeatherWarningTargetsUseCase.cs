using Domain;

namespace Application;

public interface IGetWeatherWarningTargetsUseCase
{
    Task<GetWeatherWarningTargetsResult> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default);
}

public sealed class GetWeatherWarningTargetsUseCase(
    IScheduleWarningSourceQueryRepository scheduleWarningSourceQueryRepository,
    IRegisteredLocationCoordinatesQueryRepository registeredLocationCoordinatesQueryRepository) : IGetWeatherWarningTargetsUseCase
{
    public async Task<GetWeatherWarningTargetsResult> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var items = await scheduleWarningSourceQueryRepository.ListAsync(period, cancellationToken);
        var schedules = ScheduleWarningTargetAssembler.Assemble(items);
        if (schedules.Groups.Count == 0)
        {
            return new NoWeatherWarningTargetSchedules();
        }

        var locations = schedules.Groups.Keys.ToHashSet();
        var coordinates = await registeredLocationCoordinatesQueryRepository.GetRegisteredCoordinatesAsync(locations, cancellationToken);
        if (coordinates.Count == 0)
        {
            return new AllWeatherWarningLocationsUnregistered(locations);
        }

        var registeredSchedules = new LocationGroupedScheduleWarningTargets(schedules.Groups
            .Where(pair => coordinates.ContainsKey(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value));
        var unregisteredLocations = locations.Where(location => !coordinates.ContainsKey(location)).ToHashSet();

        return new WeatherWarningTargetsFound(new WeatherWarningTargets(registeredSchedules, coordinates), unregisteredLocations);
    }
}

// UnregisteredLocationsは、対象の予定のうち、場所が未登録のため判定できないものの場所名
public sealed record WeatherWarningTargetsFound(WeatherWarningTargets Targets, IReadOnlySet<LocationName> UnregisteredLocations);

// 場所と警告条件の両方がある予定が、期間内に無い
public sealed record NoWeatherWarningTargetSchedules;

// 対象の予定はあるが、その場所がすべて未登録のため天気を取得できない
public sealed record AllWeatherWarningLocationsUnregistered(IReadOnlySet<LocationName> Locations);

public union GetWeatherWarningTargetsResult(WeatherWarningTargetsFound, NoWeatherWarningTargetSchedules, AllWeatherWarningLocationsUnregistered);
