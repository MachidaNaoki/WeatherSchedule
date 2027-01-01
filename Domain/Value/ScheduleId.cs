namespace Domain;

public sealed record ScheduleId
{
    public string Value { get; }

    public ScheduleId(string value)
    {
        Value = value;
    }
}
