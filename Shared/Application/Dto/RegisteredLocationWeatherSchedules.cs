using Domain;

namespace Application;

public sealed record RegisteredLocationWeatherSchedules(LocationName LocationName, IReadOnlyList<ScheduleSummary> Schedules, IReadOnlyDictionary<DateOnly, WeatherCondition> Weathers);
