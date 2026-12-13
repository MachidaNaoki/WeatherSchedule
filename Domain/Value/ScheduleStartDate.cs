namespace Domain;

public sealed record ScheduleStartDate
{
    public DateOnly Value { get; }

    public ScheduleStartDate(DateOnly value)
    {
        Value = value;
    }
}
