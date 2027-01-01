using Domain;

namespace Application;

// 警告判定の対象。Schedulesには場所が登録済みの予定だけが入り、Coordinatesはその場所の座標を持つ
public sealed record WeatherWarningTargets(
    LocationGroupedScheduleWarningTargets Schedules,
    IReadOnlyDictionary<LocationName, GeoCoordinate> Coordinates);
