using Domain;
using Xunit;

namespace Domain.Tests;

public class LongitudeTests
{
    [Theory]
    [InlineData("139.767125")]
    [InlineData("180")] // 境界値: 上限
    [InlineData("-180")] // 境界値: 下限
    public void 範囲内の値を渡すと値を保持する(string value)
    {
        var longitude = new Longitude(decimal.Parse(value));

        Assert.Equal(decimal.Parse(value), longitude.Value);
    }

    [Theory]
    [InlineData("139.1234565", "139.123457")]
    [InlineData("-139.1234565", "-139.123457")] // 境界値: 負の値は0から離れる方向に四捨五入される
    public void 小数点以下7桁目が四捨五入される(string value, string expected)
    {
        var longitude = new Longitude(decimal.Parse(value));

        Assert.Equal(decimal.Parse(expected), longitude.Value);
    }

    [Theory]
    [InlineData("180.0000004", "180")]
    [InlineData("-180.0000004", "-180")]
    public void 丸めた結果が範囲内なら範囲外とみなさない(string value, string expected)
    {
        var longitude = new Longitude(decimal.Parse(value));

        Assert.Equal(decimal.Parse(expected), longitude.Value);
    }

    [Theory]
    [InlineData("180.000001")]
    [InlineData("-180.000001")]
    public void 範囲外の値を渡すと例外がスローされる(string value)
    {
        Assert.Throws<ArgumentException>(() => new Longitude(decimal.Parse(value)));
    }

    [Fact]
    public void Createに範囲内の値を渡すと成功し丸めた値を保持する()
    {
        var result = Longitude.Create(139.1234565m);

        Assert.True(result is Longitude);
        var longitude = result switch { Longitude value => value, _ => throw new InvalidOperationException() };
        Assert.Equal(139.123457m, longitude.Value);
    }

    [Theory]
    [InlineData("180.000001")]
    [InlineData("-180.000001")]
    public void Createに範囲外の値を渡すとOutOfRangeで失敗する(string value)
    {
        var result = Longitude.Create(decimal.Parse(value));

        Assert.True(result is LongitudeOutOfRange);
    }
}
