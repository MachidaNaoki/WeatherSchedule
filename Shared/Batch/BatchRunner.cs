using System.Diagnostics;
using Application;
using Infrastructure;
using Microsoft.Extensions.Logging;

namespace Batch;

// どの版のバッチにも共通の、一番外側の流れ。バッチの組み立てと実行は、版ごとのコンポジションルートから受け取る
// 想定外の例外は一番外側のRunToExitCodeAsyncだけで受け止める
public static class BatchRunner
{
    // 0は正常終了。3以降は、版ごとの想定内の失敗に使う
    private enum FailureExitCode
    {
        // 1は一般的な失敗を表す値として使われることが多いため、想定外のエラーに使い、想定内の失敗には使わない
        UnexpectedError = 1,
        InvalidArguments = 2,
    }

    // runBatchは、対象期間のバッチを組み立てて実行し、終了コードを返す
    // formatUnexpectedErrorは、想定外の例外を利用者に見せる文にする
    public static async Task<int> RunAsync(
        IReadOnlyList<string> args,
        string logDirectory,
        Func<ScheduleRetrievalPeriod, ILoggerFactory, Task<int>> runBatch,
        Func<Exception, string> formatUnexpectedError)
    {
        using var loggerFactory = DeveloperLoggerFactory.Create(logDirectory, "WeatherSchedule.Batch");
        var logger = loggerFactory.CreateLogger(typeof(BatchRunner));

        logger.LogInformation("バッチを開始しました");
        var exitCode = await RunToExitCodeAsync(args, runBatch, formatUnexpectedError, loggerFactory, logger);
        logger.LogInformation("バッチを終了しました(終了コード: {ExitCode})", exitCode);
        return exitCode;
    }

    private static async Task<int> RunToExitCodeAsync(
        IReadOnlyList<string> args,
        Func<ScheduleRetrievalPeriod, ILoggerFactory, Task<int>> runBatch,
        Func<Exception, string> formatUnexpectedError,
        ILoggerFactory loggerFactory,
        ILogger logger)
    {
        try
        {
            ScheduleRetrievalPeriod? period = null;
            switch (BatchArgumentsParser.Parse(args))
            {
                case ScheduleRetrievalPeriod parsed:
                    period = parsed;
                    break;
                case InvalidBatchArguments:
                    Console.Error.WriteLine("引数が正しくありません。開始日と最終日をyyyy-MM-ddの形式で指定してください");
                    Console.Error.WriteLine("使い方: WeatherSchedule.Batch.exe 開始日 最終日");
                    return (int)FailureExitCode.InvalidArguments;
            }
            period = period ?? throw new UnreachableException();

            Console.Out.WriteLine(BatchOutputFormatter.FormatPeriod(period));
            return await runBatch(period, loggerFactory);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "想定外の例外が起きました");
            Console.Error.WriteLine(formatUnexpectedError(exception));
            return (int)FailureExitCode.UnexpectedError;
        }
    }
}
