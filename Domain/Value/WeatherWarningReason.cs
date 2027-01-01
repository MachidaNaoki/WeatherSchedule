namespace Domain;

public sealed record WeatherWarningReason
{
    public IReadOnlyDictionary<WarningJudgmentDate, WeatherCondition> TriggeredWeathers { get; }

    // DateWarningConditions.FindWarningReasonが、合致した日が1日以上あるときにだけ作る
    internal WeatherWarningReason(IReadOnlyDictionary<WarningJudgmentDate, WeatherCondition> triggeredWeathers)
    {
        TriggeredWeathers = triggeredWeathers;
    }
}
