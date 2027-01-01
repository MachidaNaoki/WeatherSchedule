using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

// UseCaseの開始・終了・結果の種類を記録する。記録用のDecoratorが委譲して共有する
// 予定の内容を残さないよう、引数と結果の中身は記録しない。例外の詳細は一番外側で1回だけ記録するため、ここでは型名だけを残す
public static class UseCaseExecutionLogger
{
    public static async Task<TResult> ExecuteAsync<TResult>(ILogger logger, string useCaseName, Func<Task<TResult>> execute)
    {
        logger.LogInformation("{UseCaseName}を開始しました", useCaseName);
        try
        {
            var result = await execute();
            if (result is IUnion { Value: { } unionCase })
            {
                logger.LogInformation("{UseCaseName}を終了しました(結果: {ResultType})", useCaseName, unionCase.GetType().Name);
            }
            else
            {
                logger.LogInformation("{UseCaseName}を終了しました", useCaseName);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("{UseCaseName}が取り消されました", useCaseName);
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError("{UseCaseName}が例外で終了しました({ExceptionType})", useCaseName, exception.GetType().Name);
            throw;
        }
    }

    public static Task ExecuteAsync(ILogger logger, string useCaseName, Func<Task> execute)
        => ExecuteAsync(logger, useCaseName, async () =>
        {
            await execute();
            return NoResult.Instance;
        });

    // 戻り値の無いUseCaseを、戻り値のあるものと同じ処理で記録するための値
    private sealed class NoResult
    {
        public static readonly NoResult Instance = new();
    }
}
