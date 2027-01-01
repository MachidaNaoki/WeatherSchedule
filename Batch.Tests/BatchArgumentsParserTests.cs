using Application;
using Batch;

namespace Batch.Tests;

public class BatchArgumentsParserTests
{
    [Fact]
    public void 開始日と最終日を渡すと最終日を含む期間になる()
    {
        var result = BatchArgumentsParser.Parse(new[] { "2026-12-28", "2027-01-03" });

        Assert.True(result is ScheduleRetrievalPeriod);
        var period = result switch { ScheduleRetrievalPeriod value => value, _ => throw new InvalidOperationException() };
        Assert.Equal(new ScheduleRetrievalPeriod(new DateTime(2026, 12, 28), new DateTime(2027, 1, 4)), period);
    }

    [Theory]
    [InlineData] // 引数なし
    [InlineData("2026-12-28")] // 1つ足りない
    [InlineData("2026-12-28", "2027-01-03", "2027-01-04")] // 1つ多い
    [InlineData("2026/12/28", "2027-01-03")] // 開始日の形式が違う
    [InlineData("2026-12-28", "2027/01/03")] // 最終日の形式が違う
    [InlineData("2026-12-28", "2027-02-30")] // 存在しない日付
    [InlineData("2026-12-29", "2026-12-28")] // 開始日が最終日より後
    public void 期間として読み取れない引数を渡すと失敗する(params string[] args)
    {
        var result = BatchArgumentsParser.Parse(args);

        Assert.True(result is InvalidBatchArguments);
    }
}
