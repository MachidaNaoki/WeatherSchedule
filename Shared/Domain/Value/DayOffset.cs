namespace Domain;

public sealed record DayOffset
{
    public int Value { get; }

    public DayOffset(int value)
    {
        Value = value;
    }
}
