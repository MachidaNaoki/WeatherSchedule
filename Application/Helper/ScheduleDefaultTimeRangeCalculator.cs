using Domain;

namespace Application;

public static class ScheduleDefaultTimeRangeCalculator
{
    public static (DateTime Start, DateTime End) CalculateDefaultRange(DateTime now)
    {
        var start = RoundUpToNearestHalfHour(now);
        return (start, start.AddHours(1));
    }

    private static DateTime RoundUpToNearestHalfHour(DateTime value)
    {
        var halfHourTicks = TimeSpan.FromMinutes(30).Ticks;
        var ticksSinceMidnight = value.TimeOfDay.Ticks;
        var remainder = ticksSinceMidnight % halfHourTicks;
        var roundedTicksSinceMidnight = remainder == 0 ? ticksSinceMidnight : ticksSinceMidnight - remainder + halfHourTicks;
        return value.Date.AddTicks(roundedTicksSinceMidnight);
    }
}
