namespace Domain;

public sealed record ScheduleTimeRange
{
    public TimeOnly? StartTime { get; }
    public TimeOnly? EndTime { get; }
    public bool IsAllDay => StartTime is null;

    public ScheduleTimeRange(TimeOnly? startTime, TimeOnly? endTime)
    {
        if (startTime is null != endTime is null)
        {
            throw new ArgumentException("開始時刻と終了時刻は両方指定するか両方省略する必要があります。");
        }

        StartTime = startTime;
        EndTime = endTime;
    }

    public static ScheduleTimeRange Create(TimeOnly startTime, TimeOnly endTime)
        => new(startTime, endTime);

    public static ScheduleTimeRange CreateAllDay()
        => new(null, null);
}
