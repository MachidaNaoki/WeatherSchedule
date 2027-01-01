namespace Application;

public sealed record GroupedSchedules(
    IReadOnlyList<RegisteredLocationWeatherSchedules> RegisteredLocationGroups,
    IReadOnlyList<UnregisteredLocationSchedules> UnregisteredLocationGroups);
