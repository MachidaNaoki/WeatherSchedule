using Domain;

namespace Application;

public sealed record ScheduleDetailDto(
    ScheduleIdentity Identity,
    ScheduleTitle? Title,
    SchedulePeriod Period,
    LocationName? Location,
    ScheduleDescription Description,
    WeatherWarningConditions? WarningConditions);
