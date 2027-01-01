using Domain;

namespace Application;

public sealed record ScheduleReadModel(ScheduleId Id, ScheduleTitle? Title, SchedulePeriod Period, LocationName? Location, WeatherWarningConditions? WarningConditions);
