using System.Globalization;
using Application;

namespace Batch;

public static class BatchArgumentsParser
{
    private const string DateFormat = "yyyy-MM-dd";

    public static BatchArgumentsParseResult Parse(IReadOnlyList<string> args)
    {
        if (args.Count != 2
            || !TryParseDate(args[0], out var startDate)
            || !TryParseDate(args[1], out var lastDate))
        {
            return new InvalidBatchArguments();
        }

        return ScheduleRetrievalPeriod.CreateFromDates(startDate, lastDate) switch
        {
            ScheduleRetrievalPeriod period => period,
            ScheduleRetrievalPeriodStartAfterEnd => new InvalidBatchArguments(),
        };
    }

    private static bool TryParseDate(string value, out DateOnly date)
        => DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}

public sealed record InvalidBatchArguments;

public union BatchArgumentsParseResult(ScheduleRetrievalPeriod, InvalidBatchArguments);
