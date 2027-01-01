namespace Application;

// バッチの警告判定の対象を取得する。予定と場所の座標をまとめて取得できるかは版によって違うため、版ごとに実装する
public interface IWeatherWarningTargetQueryService
{
    Task<WeatherWarningTargetSchedules> GetAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default);
}

// 期間内の、場所と警告条件の両方がある予定。場所が登録済みかどうかで分け、それぞれ場所ごとにまとめる
public sealed record WeatherWarningTargetSchedules(
    WeatherWarningTargets Registered,
    LocationGroupedScheduleWarningTargets Unregistered);
