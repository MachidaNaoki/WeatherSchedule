using Domain;
using Infrastructure;
using Xunit;

namespace Infrastructure.Tests;

public class WeatherWarningConditionsExtendedPropertyMapperTests
{
    [Fact]
    public void 警告条件がnullの場合ToJsonはnullを返す()
    {
        WeatherWarningConditions? warningConditions = null;

        var result = WeatherWarningConditionsExtendedPropertyMapper.ToJson(warningConditions);

        Assert.Null(result);
    }

    [Fact]
    public void 単一日単一天候の警告条件はToJsonでオフセットをキーとした天候の文字列のJSON文字列になる()
    {
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
        });

        var result = WeatherWarningConditionsExtendedPropertyMapper.ToJson(warningConditions);

        Assert.Equal("""{"-1":["rain"]}""", result);
    }

    [Theory]
    [InlineData(WeatherCondition.Clear, "clear")]
    [InlineData(WeatherCondition.PartlyCloudy, "partlyCloudy")]
    [InlineData(WeatherCondition.Cloudy, "cloudy")]
    [InlineData(WeatherCondition.Fog, "fog")]
    [InlineData(WeatherCondition.Rain, "rain")]
    [InlineData(WeatherCondition.Snow, "snow")]
    [InlineData(WeatherCondition.Thunderstorm, "thunderstorm")]
    public void 天候はToJsonで固定の文字列になる(WeatherCondition weather, string expected)
    {
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { weather }),
        });

        var result = WeatherWarningConditionsExtendedPropertyMapper.ToJson(warningConditions);

        Assert.Equal($$"""{"0":["{{expected}}"]}""", result);
    }

    [Theory]
    [InlineData("clear", WeatherCondition.Clear)]
    [InlineData("partlyCloudy", WeatherCondition.PartlyCloudy)]
    [InlineData("cloudy", WeatherCondition.Cloudy)]
    [InlineData("fog", WeatherCondition.Fog)]
    [InlineData("rain", WeatherCondition.Rain)]
    [InlineData("snow", WeatherCondition.Snow)]
    [InlineData("thunderstorm", WeatherCondition.Thunderstorm)]
    public void 固定の文字列はFromJsonで天候に戻る(string json, WeatherCondition expected)
    {
        var result = WeatherWarningConditionsExtendedPropertyMapper.FromJson($$"""{"0":["{{json}}"]}""");
        Assert.NotNull(result);

        WarningConditionAssert.SameConditions(
            new Dictionary<DayOffset, WarningConditionSet>
            {
                [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { expected }),
            },
            result.Conditions);
    }

    [Fact]
    public void 未知の文字列をFromJsonするとArgumentOutOfRangeExceptionがスローされる()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => WeatherWarningConditionsExtendedPropertyMapper.FromJson("""{"0":["hail"]}"""));
    }

    [Fact]
    public void 複数日複数天候の警告条件はToJsonしFromJsonすると同じConditionsに戻る()
    {
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain, WeatherCondition.Thunderstorm }),
            [new DayOffset(0)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Snow }),
        });

        var json = WeatherWarningConditionsExtendedPropertyMapper.ToJson(warningConditions);
        var result = WeatherWarningConditionsExtendedPropertyMapper.FromJson(json);
        Assert.NotNull(result);

        WarningConditionAssert.SameConditions(warningConditions.Conditions, result.Conditions);
    }

    [Fact]
    public void nullをFromJsonするとnullになる()
    {
        var result = WeatherWarningConditionsExtendedPropertyMapper.FromJson(null);

        Assert.Null(result);
    }
}
