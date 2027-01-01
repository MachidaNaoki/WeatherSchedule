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

    [Fact]
    public void 空のDictionaryを渡すと例外がスローされる()
    {
        Assert.Throws<ArgumentException>(() => new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>()));
    }

    [Fact]
    public void Createに空でない値を渡すと成功し値を保持する()
    {
        var conditions = new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
        };

        var result = WeatherWarningConditions.Create(conditions);

        Assert.True(result is WeatherWarningConditions);
        var warningConditions = result switch { WeatherWarningConditions value => value, _ => throw new InvalidOperationException() };
        Assert.Equal(conditions, warningConditions.Conditions);
    }

    [Fact]
    public void Createに空のDictionaryを渡すとEmptyで失敗する()
    {
        var result = WeatherWarningConditions.Create(new Dictionary<DayOffset, WarningConditionSet>());

        Assert.True(result is EmptyWeatherWarningConditions);
    }
}
