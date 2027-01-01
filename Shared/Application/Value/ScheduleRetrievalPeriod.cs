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

    public IReadOnlyCollection<DateOnly> Dates => EnumerateDates(StartDate, LastDate).ToList();

    public ScheduleRetrievalPeriod(DateTime start, DateTime end)
    {
        if (start > end)
        {
            throw new ArgumentException("開始日時は終了日時以前である必要があります。", nameof(start));
        }

        Start = start;
        End = end;
    }

    // 最終日を含む期間を作る。日時に直してから比べると、最終日が開始日の前日のときに開始と終了が同じになって見逃すため、日付のまま比べる
    public static ScheduleRetrievalPeriodResult CreateFromDates(DateOnly startDate, DateOnly lastDate)
        => startDate > lastDate
            ? new ScheduleRetrievalPeriodStartAfterEnd()
            : new ScheduleRetrievalPeriod(
                startDate.ToDateTime(TimeOnly.MinValue),
                lastDate.AddDays(1).ToDateTime(TimeOnly.MinValue));

    private static IEnumerable<DateOnly> EnumerateDates(DateOnly startDate, DateOnly endDate)
    {
        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            yield return date;
        }
    }
}

public sealed record ScheduleRetrievalPeriodStartAfterEnd;

public union ScheduleRetrievalPeriodResult(ScheduleRetrievalPeriod, ScheduleRetrievalPeriodStartAfterEnd);
