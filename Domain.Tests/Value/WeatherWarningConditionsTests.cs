using Domain;
using Xunit;

namespace Domain.Tests;

public class WeatherWarningConditionsTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var conditions = new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain, WeatherCondition.Thunderstorm }),
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
        };

        var warningConditions = new WeatherWarningConditions(conditions);

        Assert.Equal(conditions, warningConditions.Conditions);
    }

    [Fact]
    public void コンストラクタに渡した警告条件のDictionaryを後から変更しても影響を受けない()
    {
        var conditions = new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
        };
        var warningConditions = new WeatherWarningConditions(conditions);

        conditions.Add(new DayOffset(1), new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }));

        Assert.False(warningConditions.Conditions.ContainsKey(new DayOffset(1)));
    }
}
