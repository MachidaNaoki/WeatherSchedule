using Domain;
using Xunit;

namespace Domain.Tests;

public class ScheduleTitleTests
{
    [Fact]
    public void 正常な値を渡すと値を保持する()
    {
        var title = new ScheduleTitle("会議");

        Assert.Equal("会議", title.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void 空や空白のみを渡すと例外がスローされる(string value)
    {
        Assert.Throws<ArgumentException>(() => new ScheduleTitle(value));
    }

    [Fact]
    public void Createに正常な値を渡すと成功し値を保持する()
    {
        var result = ScheduleTitle.Create("会議");

        Assert.True(result is ScheduleTitle { Value: "会議" });
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Createに空や空白のみを渡すとEmptyで失敗する(string value)
    {
        var result = ScheduleTitle.Create(value);

        Assert.True(result is EmptyScheduleTitle);
    }
}
