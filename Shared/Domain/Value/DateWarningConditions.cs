namespace Domain;

public sealed record DateWarningConditions
{
    public IReadOnlyDictionary<WarningJudgmentDate, WarningConditionSet> Conditions { get; }
    public IReadOnlySet<WarningJudgmentDate> WarningDates { get; }

    private DateWarningConditions(IReadOnlyDictionary<WarningJudgmentDate, WarningConditionSet> conditions)
    {
        Conditions = conditions;
        WarningDates = conditions.Keys.ToHashSet();
    }

    public static DateWarningConditions Create(SchedulePeriod period, WeatherWarningConditions warningConditions)
    {
        var conditions = warningConditions.Conditions.ToDictionary(
            pair => WarningJudgmentDate.Create(pair.Key, period.StartDate),
            pair => pair.Value);
        return new DateWarningConditions(conditions);
    }

    public WeatherWarningReason? FindWarningReason(IReadOnlyDictionary<DateOnly, WeatherCondition> weathersByDate)
    {
        var triggered = Conditions
            .Where(pair => weathersByDate.TryGetValue(pair.Key.Value, out var weather) && pair.Value.IsTriggered(weather))
            .ToDictionary(pair => pair.Key, pair => weathersByDate[pair.Key.Value]);
        return triggered.Count > 0 ? new WeatherWarningReason(triggered) : null;
    }

    public bool IsTriggered(IReadOnlyDictionary<DateOnly, WeatherCondition> weathersByDate)
        => FindWarningReason(weathersByDate) is not null;
}
