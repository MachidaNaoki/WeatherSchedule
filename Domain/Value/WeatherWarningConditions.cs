namespace Domain;

public sealed record WeatherWarningConditions
{
    public IReadOnlyDictionary<DayOffset, WarningConditionSet> Conditions { get; }

    public WeatherWarningConditions(IReadOnlyDictionary<DayOffset, WarningConditionSet> conditions)
    {
        Conditions = Validate(conditions) switch
        {
            ValidatedConditions value => value.Conditions,
            EmptyWeatherWarningConditions => throw new ArgumentException("警告条件は1つ以上必要です。", nameof(conditions)),
        };
    }

    public static WeatherWarningConditionsResult Create(IReadOnlyDictionary<DayOffset, WarningConditionSet> conditions)
        => Validate(conditions) switch
        {
            ValidatedConditions value => new WeatherWarningConditions(value.Conditions),
            EmptyWeatherWarningConditions error => error,
        };

    private static ValidationResult Validate(IReadOnlyDictionary<DayOffset, WarningConditionSet> conditions)
    {
        if (conditions.Count == 0)
        {
            return new EmptyWeatherWarningConditions();
        }

        return new ValidatedConditions(conditions.ToDictionary(pair => pair.Key, pair => pair.Value));
    }

    private sealed record ValidatedConditions(IReadOnlyDictionary<DayOffset, WarningConditionSet> Conditions);

    private union ValidationResult(ValidatedConditions, EmptyWeatherWarningConditions);
}

public sealed record EmptyWeatherWarningConditions;

public union WeatherWarningConditionsResult(WeatherWarningConditions, EmptyWeatherWarningConditions);
