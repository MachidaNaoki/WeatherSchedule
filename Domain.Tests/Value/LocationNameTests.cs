using Domain;
using Xunit;

namespace Domain.Tests;

public class LocationNameTests
{
    [Fact]
    public void 正常な値を渡すと値を保持する()
    {
        var locationName = new LocationName("東京");

        Assert.Equal("東京", locationName.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void 空や空白のみを渡すと例外がスローされる(string value)
    {
        Assert.Throws<ArgumentException>(() => new LocationName(value));
    }

    [Fact]
    public void Createに正常な値を渡すと成功し値を保持する()
    {
        var result = LocationName.Create("東京");

        Assert.True(result is LocationName { Value: "東京" });
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Createに空や空白のみを渡すとEmptyで失敗する(string value)
    {
        var result = LocationName.Create(value);

        Assert.True(result is EmptyLocationName);
    }
}
