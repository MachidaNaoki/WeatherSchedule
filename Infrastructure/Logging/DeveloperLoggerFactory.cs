using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace Infrastructure;

// 開発者用のログをファイルに残すILoggerFactoryを作る
// コンテナを作る前の例外も記録できるよう、コンテナには作らせず、画面とバッチがそれぞれ最初に作って渡す
public static class DeveloperLoggerFactory
{
    private static readonly TimeSpan RetentionPeriod = TimeSpan.FromDays(14);

    public static string DefaultLogDirectory => Path.Combine(
        Path.GetDirectoryName(WeatherScheduleDbContextFactory.DefaultDbPath)!,
        "logs");

    // applicationNameはファイル名に使う。画面とバッチは同時に動き得るため、別のファイルに分ける
    public static ILoggerFactory Create(string logDirectory, string applicationName)
    {
        var logger = new LoggerConfiguration()
            // EF Coreは、SQLや、一番外側で記録するものと同じ例外を自分でも記録するため、出さない
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LevelAlias.Off)
            .WriteTo.File(
                Path.Combine(logDirectory, $"{applicationName}-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: null,
                retainedFileTimeLimit: RetentionPeriod)
            .CreateLogger();
        return new SerilogLoggerFactory(logger, dispose: true);
    }
}
