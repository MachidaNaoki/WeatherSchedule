using Domain;

namespace Application;

// カレンダーに表示する予定を取得する。予定と場所の座標をまとめて取得できるかは版によって違うため、版ごとに実装する
public interface ILocationGroupedScheduleQueryService
{
    Task<LocationGroupedSchedules> GetAsync(ScheduleRetrievalPeriod period, CancellationToken cancellationToken = default);
}

// 期間内のすべての予定。場所の有無と、場所が登録済みかどうかで分け、場所のある予定は場所ごとにまとめる
// 場所の無い予定が1件も無ければ、NoLocationはnull
// 場所と予定の並び順は、LocationGroupedScheduleOutlinesとScheduleOutlinesが保証する
public sealed record LocationGroupedSchedules(
    ScheduleOutlines? NoLocation,
    LocationGroupedScheduleOutlines Unregistered,
    RegisteredLocationScheduleOutlines Registered);

// 場所が登録済みの予定と、その座標
public sealed record RegisteredLocationScheduleOutlines(
    LocationGroupedScheduleOutlines Schedules,
    IReadOnlyDictionary<LocationName, GeoCoordinate> Coordinates);
