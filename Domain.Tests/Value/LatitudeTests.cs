using Domain;
using Xunit;

namespace Domain.Tests;

public class LatitudeTests
{
    [Theory]
    [InlineData("35.681236")]
    [InlineData("90")] // 境界値: 上限
    [InlineData("-90")] // 境界値: 下限
    public void 範囲内の値を渡すと値を保持する(string value)
    {
        var latitude = new Latitude(decimal.Parse(value));

        Assert.Equal(decimal.Parse(value), latitude.Value);
    }

    [Theory]
    [InlineData("35.1234565", "35.123457")]
    [InlineData("-35.1234565", "-35.123457")] // 境界値: 負の値は0から離れる方向に四捨五入される
    public void 小数点以下7桁目が四捨五入される(string value, string expected)
    {
        var latitude = new Latitude(decimal.Parse(value));

        Assert.Equal(decimal.Parse(expected), latitude.Value);
    }

    [Theory]
    [InlineData("90.0000004", "90")]
    [InlineData("-90.0000004", "-90")]
    public void 丸めた結果が範囲内なら範囲外とみなさない(string value, string expected)
    {
        var latitude = new Latitude(decimal.Parse(value));

        Assert.Equal(decimal.Parse(expected), latitude.Value);
    }

    [Theory]
    [InlineData("90.000001")]
    [InlineData("-90.000001")]
    public void 範囲外の値を渡すと例外がスローされる(string value)
    {
        Assert.Throws<ArgumentException>(() => new Latitude(decimal.Parse(value)));
    }

    [Fact]
    public void Createに範囲内の値を渡すと成功し丸めた値を保持する()
    {
        var result = Latitude.Create(35.1234565m);

        Assert.True(result is Latitude);
        var latitude = result switch { Latitude value => value, _ => throw new InvalidOperationException() };
        Assert.Equal(35.123457m, latitude.Value);
    }

    [Theory]
    [InlineData("90.000001")]
    [InlineData("-90.000001")]
    public void Createに範囲外の値を渡すとOutOfRangeで失敗する(string value)
    {
        var result = Latitude.Create(decimal.Parse(value));

        Assert.True(result is LatitudeOutOfRange);
    }
}
