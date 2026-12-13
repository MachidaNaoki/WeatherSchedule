namespace Domain;

public sealed record SchedulePeriod
{
    public DateOnly StartDate { get; }
    public DateOnly EndDate { get; }
    public ScheduleTimeRange TimeRange { get; }

    public DateOnly LastDate => TimeRange.EndTime == TimeOnly.MinValue && EndDate != StartDate ? EndDate.AddDays(-1) : EndDate;

    public SchedulePeriod(DateOnly startDate, DateOnly endDate, ScheduleTimeRange timeRange)
    {
        var validated = Validate(startDate, endDate, timeRange) switch
        {
            ValidatedPeriod value => value,
            SchedulePeriodStartAfterEnd => throw new ArgumentException("開始日時は終了日時以前である必要があります。", nameof(startDate)),
        };

        StartDate = validated.StartDate;
        EndDate = validated.EndDate;
        TimeRange = validated.TimeRange;
    }

    public static SchedulePeriodResult Create(DateOnly startDate, DateOnly endDate, ScheduleTimeRange timeRange)
        => Validate(startDate, endDate, timeRange) switch
        {
            ValidatedPeriod value => new SchedulePeriod(value.StartDate, value.EndDate, value.TimeRange),
            SchedulePeriodStartAfterEnd error => error,
        };

    private static ValidationResult Validate(DateOnly startDate, DateOnly endDate, ScheduleTimeRange timeRange)
    {
        var start = timeRange.IsAllDay ? startDate.ToDateTime(TimeOnly.MinValue) : startDate.ToDateTime(timeRange.StartTime!.Value);
        var end = timeRange.IsAllDay ? endDate.ToDateTime(TimeOnly.MinValue) : endDate.ToDateTime(timeRange.EndTime!.Value);
        return start > end ? new SchedulePeriodStartAfterEnd() : new ValidatedPeriod(startDate, endDate, timeRange);
    }

    private sealed record ValidatedPeriod(DateOnly StartDate, DateOnly EndDate, ScheduleTimeRange TimeRange);

    private union ValidationResult(ValidatedPeriod, SchedulePeriodStartAfterEnd);
}

public sealed record SchedulePeriodStartAfterEnd;

public union SchedulePeriodResult(SchedulePeriod, SchedulePeriodStartAfterEnd);
