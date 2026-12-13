namespace Domain;

public sealed record ScheduleTitle
{
    public string Value { get; }

    public ScheduleTitle(string value)
    {
        Value = Validate(value) switch
        {
            string validated => validated,
            EmptyScheduleTitle => throw new ArgumentException("予定のタイトルは空にできません。", nameof(value)),
        };
    }

    public static ScheduleTitleResult Create(string value)
        => Validate(value) switch
        {
            string validated => new ScheduleTitle(validated),
            EmptyScheduleTitle error => error,
        };

    private static ValidationResult Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new EmptyScheduleTitle();
        }

        return value;
    }

    private union ValidationResult(string, EmptyScheduleTitle);
}

public sealed record EmptyScheduleTitle;

public union ScheduleTitleResult(ScheduleTitle, EmptyScheduleTitle);
