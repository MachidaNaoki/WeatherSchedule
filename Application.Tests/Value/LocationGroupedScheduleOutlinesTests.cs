using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class LocationGroupedScheduleOutlinesTests
{
    [Fact]
    public void 渡した値を保持する()
    {
        var tokyo = new LocationName("東京");
        var tokyoOutlines = new ScheduleOutlines(Array.Empty<ScheduleOutline>());
        var source = new Dictionary<LocationName, ScheduleOutlines> { [tokyo] = tokyoOutlines };

        var grouped = new LocationGroupedScheduleOutlines(source);

        Assert.Same(tokyoOutlines, grouped.Groups[tokyo]);
    }

    [Fact]
    public void コンストラクタに渡したDictionaryを後から変更しても影響を受けない()
    {
        var tokyo = new LocationName("東京");
        var source = new Dictionary<LocationName, ScheduleOutlines>
        {
            [tokyo] = new ScheduleOutlines(Array.Empty<ScheduleOutline>()),
        };
        var grouped = new LocationGroupedScheduleOutlines(source);

        source[new LocationName("大阪")] = new ScheduleOutlines(Array.Empty<ScheduleOutline>());

        Assert.Single(grouped.Groups);
    }
}
