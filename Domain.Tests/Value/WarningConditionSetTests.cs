using Domain;
using Xunit;

namespace Domain.Tests;

public class WarningConditionSetTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var conditionSet = new WarningConditionSet(new[] { WeatherCondition.Rain, WeatherCondition.Snow });

        Assert.True(conditionSet.Value.SetEquals(new[] { WeatherCondition.Rain, WeatherCondition.Snow }));
    }

    [Fact]
    public void IsTriggeredは集合に含まれる天気を渡すとtrueを返す()
    {
        var conditionSet = new WarningConditionSet(new[] { WeatherCondition.Rain, WeatherCondition.Snow });

        var result = conditionSet.IsTriggered(WeatherCondition.Rain);

        Assert.True(result);
    }

    [Fact]
    public void IsTriggeredは集合に含まれない天気を渡すとfalseを返す()
    {
        var conditionSet = new WarningConditionSet(new[] { WeatherCondition.Rain, WeatherCondition.Snow });

        var result = conditionSet.IsTriggered(WeatherCondition.Clear);

        Assert.False(result);
    }

    [Fact]
    public void コンストラクタに渡した天気の集合を後から変更しても影響を受けない()
    {
        var source = new HashSet<WeatherCondition> { WeatherCondition.Rain };
        var conditionSet = new WarningConditionSet(source);

        source.Add(WeatherCondition.Snow);

        Assert.False(conditionSet.IsTriggered(WeatherCondition.Snow));
    }
}
