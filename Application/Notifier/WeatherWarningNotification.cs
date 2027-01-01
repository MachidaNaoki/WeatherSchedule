using Domain;

namespace Application;

public sealed record WeatherWarningNotification(ScheduleTitle? Title, SchedulePeriod Period, LocationName Location, WeatherWarningReason Reason);
