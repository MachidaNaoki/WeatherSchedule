using Domain;

namespace Application;

public interface IGetWeatherWarningTargetsUseCase
{
    Task<GetWeatherWarningTargetsResult> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default);
}

public sealed class GetWeatherWarningTargetsUseCase(
    IWeatherWarningTargetQueryService weatherWarningTargetQueryService) : IGetWeatherWarningTargetsUseCase
{
    public async Task<GetWeatherWarningTargetsResult> ExecuteAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default)
    {
        var schedules = await weatherWarningTargetQueryService.GetAsync(period, cancellationToken);
        var unregisteredLocations = schedules.Unregistered.Groups.Keys.ToHashSet();

        if (schedules.Registered.Schedules.Groups.Count > 0)
        {
            return new WeatherWarningTargetsFound(schedules.Registered, unregisteredLocations);
        }

        if (unregisteredLocations.Count > 0)
        {
            return new AllWeatherWarningLocationsUnregistered(unregisteredLocations);
        }

        return new NoWeatherWarningTargetSchedules();
    }
}

// UnregisteredLocationsは、対象の予定のうち、場所が未登録のため判定できないものの場所名
public sealed record WeatherWarningTargetsFound(WeatherWarningTargets Targets, IReadOnlySet<LocationName> UnregisteredLocations);

// 場所と警告条件の両方がある予定が、期間内に無い
public sealed record NoWeatherWarningTargetSchedules;

// 対象の予定はあるが、その場所がすべて未登録のため天気を取得できない
public sealed record AllWeatherWarningLocationsUnregistered(IReadOnlySet<LocationName> Locations);

public union GetWeatherWarningTargetsResult(WeatherWarningTargetsFound, NoWeatherWarningTargetSchedules, AllWeatherWarningLocationsUnregistered);
