namespace Domain;

public sealed record LocationName
{
    public string Value { get; }

    public LocationName(string value)
    {
        Value = Validate(value) switch
        {
            string validated => validated,
            EmptyLocationName => throw new ArgumentException("場所名は空にできません。", nameof(value)),
        };
    }

    public static LocationNameResult Create(string value)
        => Validate(value) switch
        {
            string validated => new LocationName(validated),
            EmptyLocationName error => error,
        };

    private static ValidationResult Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new EmptyLocationName();
        }

        return value;
    }

    private union ValidationResult(string, EmptyLocationName);
}

public sealed record EmptyLocationName;

public union LocationNameResult(LocationName, EmptyLocationName);
