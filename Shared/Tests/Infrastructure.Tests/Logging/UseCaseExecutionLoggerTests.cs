using Application;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Tests;

public class UseCaseExecutionLoggerTests
{
    private const string UseCaseName = "UpdateScheduleUseCase";

    private readonly List<LogEntry> entries = [];
    private readonly ILogger logger;

    public UseCaseExecutionLoggerTests()
    {
        logger = LoggerMock.Create<ILogger>(entries).Object;
    }

    [Fact]
    public async Task 結果が共用体の場合開始と終了がケースの型名とともに記録され結果がそのまま返る()
    {
        var result = await UseCaseExecutionLogger.ExecuteAsync(
            logger, UseCaseName, () => Task.FromResult<UpdateScheduleResult>(new UpdateScheduleChangedByOthers()));

        Assert.True(result is UpdateScheduleChangedByOthers);
        Assert.Equal(
            [
                new LogEntry(LogLevel.Information, "UpdateScheduleUseCaseを開始しました", null),
                new LogEntry(LogLevel.Information, "UpdateScheduleUseCaseを終了しました(結果: UpdateScheduleChangedByOthers)", null),
            ],
            entries);
    }

    [Fact]
    public async Task 結果が共用体でない場合開始と終了だけが記録され結果がそのまま返る()
    {
        IReadOnlyList<string> locations = ["東京"];

        var result = await UseCaseExecutionLogger.ExecuteAsync(logger, UseCaseName, () => Task.FromResult(locations));

        Assert.Equal(locations, result);
        Assert.Equal(
            [
                new LogEntry(LogLevel.Information, "UpdateScheduleUseCaseを開始しました", null),
                new LogEntry(LogLevel.Information, "UpdateScheduleUseCaseを終了しました", null),
            ],
            entries);
    }

    [Fact]
    public async Task 結果が無い場合開始と終了だけが記録される()
    {
        var executed = false;

        await UseCaseExecutionLogger.ExecuteAsync(logger, UseCaseName, () =>
        {
            executed = true;
            return Task.CompletedTask;
        });

        Assert.True(executed);
        Assert.Equal(
            [
                new LogEntry(LogLevel.Information, "UpdateScheduleUseCaseを開始しました", null),
                new LogEntry(LogLevel.Information, "UpdateScheduleUseCaseを終了しました", null),
            ],
            entries);
    }

    // 例外の詳細は一番外側で記録するため、二重に出ないよう例外そのものは記録に渡さない
    [Fact]
    public async Task 例外が起きた場合開始と例外の型名だけが記録され例外がそのままスローされる()
    {
        var exception = new FormatException("日付の形式が不正");

        var thrown = await Assert.ThrowsAsync<FormatException>(() => UseCaseExecutionLogger.ExecuteAsync(
            logger, UseCaseName, () => Task.FromException<UpdateScheduleResult>(exception)));

        Assert.Same(exception, thrown);
        Assert.Equal(
            [
                new LogEntry(LogLevel.Information, "UpdateScheduleUseCaseを開始しました", null),
                new LogEntry(LogLevel.Error, "UpdateScheduleUseCaseが例外で終了しました(FormatException)", null),
            ],
            entries);
    }

    [Fact]
    public async Task 取り消された場合エラーではなく取り消しとして記録され例外がそのままスローされる()
    {
        await Assert.ThrowsAsync<TaskCanceledException>(() => UseCaseExecutionLogger.ExecuteAsync(
            logger, UseCaseName, () => Task.FromException<UpdateScheduleResult>(new TaskCanceledException())));

        Assert.Equal(
            [
                new LogEntry(LogLevel.Information, "UpdateScheduleUseCaseを開始しました", null),
                new LogEntry(LogLevel.Information, "UpdateScheduleUseCaseが取り消されました", null),
            ],
            entries);
    }
}
