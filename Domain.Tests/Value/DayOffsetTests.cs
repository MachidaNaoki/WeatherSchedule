using Domain;
using Xunit;

namespace Domain.Tests;

public class DayOffsetTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var offset = new DayOffset(-2);

        Assert.Equal(-2, offset.Value);
    }
}
