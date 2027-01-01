namespace Domain;

public sealed record Latitude
{
    public const decimal MinimumValue = -90m;
    public const decimal MaximumValue = 90m;
    private const int RoundDecimalPlaces = 6;

    public decimal Value { get; }

    public Latitude(decimal value)
    {
        Value = Validate(Round(value)) switch
        {
            decimal validated => validated,
            LatitudeOutOfRange => throw new ArgumentException("緯度は-90から90の範囲で指定してください。", nameof(value)),
        };
    }

    public static LatitudeResult Create(decimal value)
        => Validate(Round(value)) switch
        {
            decimal validated => new Latitude(validated),
            LatitudeOutOfRange error => error,
        };

    private static decimal Round(decimal value) => Math.Round(value, RoundDecimalPlaces, MidpointRounding.AwayFromZero);

    private static ValidationResult Validate(decimal rounded)
        => rounded is >= MinimumValue and <= MaximumValue ? rounded : new LatitudeOutOfRange();

    private union ValidationResult(decimal, LatitudeOutOfRange);
}

public sealed record LatitudeOutOfRange;

public union LatitudeResult(Latitude, LatitudeOutOfRange);
