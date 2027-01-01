namespace Domain;

public sealed record WarningJudgmentDate
{
    public DateOnly Value { get; }

    public WarningJudgmentDate(DateOnly value)
    {
        Value = value;
    }

    public static WarningJudgmentDate Create(DayOffset offset, ScheduleStartDate startDate)
        => new(startDate.Value.AddDays(offset.Value));
}
