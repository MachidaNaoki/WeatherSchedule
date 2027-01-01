namespace Application;

public sealed record ScheduleRetrievalPeriod
{
    public DateTime Start { get; }
    public DateTime End { get; }

    public DateOnly StartDate => DateOnly.FromDateTime(Start);

    public DateOnly LastDate
    {
        get
        {
            var endDate = DateOnly.FromDateTime(End);
            var endTime = TimeOnly.FromDateTime(End);
            return endTime == TimeOnly.MinValue && endDate != StartDate ? endDate.AddDays(-1) : endDate;
        }
    }

    public ScheduleRetrievalPeriod(DateTime start, DateTime end)
    {
        if (start > end)
        {
            throw new ArgumentException("開始日時は終了日時以前である必要があります。", nameof(start));
        }

        Start = start;
        End = end;
    }
}
