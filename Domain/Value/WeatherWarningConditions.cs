namespace Domain;

public sealed record WeatherWarningConditions
{
    public IReadOnlyDictionary<DayOffset, WarningConditionSet> Conditions { get; }

    public WeatherWarningConditions(IReadOnlyDictionary<DayOffset, WarningConditionSet> conditions)
    {
        Conditions = conditions.ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
