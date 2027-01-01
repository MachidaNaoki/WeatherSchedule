using Application;
using Domain;
using Xunit;

namespace Application.Tests;

public class LocationWeatherDatesResolverTests
{
    [Fact]
    public void Resolveは場所ごとに期間の日付と警告判定日の和集合を返す()
    {
        var tokyo = new LocationName("東京");
        var osaka = new LocationName("大阪");
        var warningDatesByLocation = new Dictionary<LocationName, IReadOnlySet<WarningJudgmentDate>>
        {
            [tokyo] = new HashSet<WarningJudgmentDate> { new(new DateOnly(2026, 12, 8)) },
            [osaka] = new HashSet<WarningJudgmentDate>(),
        };
        var period = new ScheduleRetrievalPeriod(new DateTime(2026, 12, 1, 0, 0, 0), new DateTime(2026, 12, 3, 0, 0, 0));

        var result = LocationWeatherDatesResolver.Resolve(warningDatesByLocation, period);

        Assert.Equal(
            new HashSet<DateOnly> { new(2026, 12, 1), new(2026, 12, 2), new(2026, 12, 8) },
            result[tokyo]);
        Assert.Equal(new HashSet<DateOnly> { new(2026, 12, 1), new(2026, 12, 2) }, result[osaka]);
    }
}
