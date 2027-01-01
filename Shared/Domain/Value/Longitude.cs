namespace Domain;

public sealed record Longitude
{
    public const decimal MinimumValue = -180m;
    public const decimal MaximumValue = 180m;
    private const int RoundDecimalPlaces = 6;

    public decimal Value { get; }

    public Longitude(decimal value)
    {
        Value = Validate(Round(value)) switch
        {
            decimal validated => validated,
            LongitudeOutOfRange => throw new ArgumentException("経度は-180から180の範囲で指定してください。", nameof(value)),
        };
    }

    public static LongitudeResult Create(decimal value)
        => Validate(Round(value)) switch
        {
            decimal validated => new Longitude(validated),
            LongitudeOutOfRange error => error,
        };

    private static decimal Round(decimal value) => Math.Round(value, RoundDecimalPlaces, MidpointRounding.AwayFromZero);

    private static ValidationResult Validate(decimal rounded)
        => rounded is >= MinimumValue and <= MaximumValue ? rounded : new LongitudeOutOfRange();

    private union ValidationResult(decimal, LongitudeOutOfRange);
}

public sealed record LongitudeOutOfRange;

public union LongitudeResult(Longitude, LongitudeOutOfRange);
