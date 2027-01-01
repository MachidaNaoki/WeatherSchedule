using Domain;

namespace Application;

// 警告判定の対象を選ぶ元になる予定。場所か警告条件が無い予定も含む
public sealed record ScheduleWarningSource(ScheduleTitle? Title, SchedulePeriod Period, LocationName? Location, WeatherWarningConditions? WarningConditions);
