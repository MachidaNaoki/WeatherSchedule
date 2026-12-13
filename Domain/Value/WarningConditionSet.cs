namespace Domain;

public sealed record WarningConditionSet
{
    public IReadOnlySet<WeatherCondition> Value { get; }

    public WarningConditionSet(IEnumerable<WeatherCondition> value)
    {
        Value = value.ToHashSet();
    }

    public bool IsTriggered(WeatherCondition weather) => Value.Contains(weather);
}
