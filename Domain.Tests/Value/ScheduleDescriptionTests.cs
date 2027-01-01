using Domain;
using Xunit;

namespace Domain.Tests;

public class ScheduleDescriptionTests
{
    [Theory]
    [InlineData("会議の詳細")]
    [InlineData("")] // 境界値: 空文字
    public void 渡した値を保持する(string value)
    {
        var description = new ScheduleDescription(value);

        Assert.Equal(value, description.Value);
    }
}
