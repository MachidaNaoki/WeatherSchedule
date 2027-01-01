using Microsoft.Extensions.Logging;

namespace Infrastructure.Tests;

public sealed class DeveloperLoggerFactoryTests : IDisposable
{
    private readonly string logDirectory = Path.Combine(Path.GetTempPath(), $"weatherschedule-logs-{Guid.NewGuid()}");

    public void Dispose()
    {
        if (Directory.Exists(logDirectory))
        {
            Directory.Delete(logDirectory, recursive: true);
        }
    }

    // ファイルは、ILoggerFactoryを破棄して閉じてから読む
    private string ReadLog(string applicationName)
        => File.ReadAllText(Assert.Single(Directory.GetFiles(logDirectory, $"{applicationName}-*.log")));

    [Fact]
    public void 例外を記録するとアプリケーション名のファイルに文面と内側を含む例外の型名とメッセージが残る()
    {
        var exception = new InvalidOperationException("外側のメッセージ", new FormatException("内側のメッセージ"));

        using (var loggerFactory = DeveloperLoggerFactory.Create(logDirectory, "Test"))
        {
            loggerFactory.CreateLogger("Wpf.App").LogError(exception, "想定外の例外が起きました");
        }

        var log = ReadLog("Test");
        Assert.Contains("想定外の例外が起きました", log);
        Assert.Contains("System.InvalidOperationException: 外側のメッセージ", log);
        Assert.Contains("System.FormatException: 内側のメッセージ", log);
    }

    [Fact]
    public void EFCoreのログは残らず自分たちのログだけが残る()
    {
        using (var loggerFactory = DeveloperLoggerFactory.Create(logDirectory, "Test"))
        {
            loggerFactory.CreateLogger("Microsoft.EntityFrameworkCore.Database.Command").LogCritical("EF Coreのログ");
            loggerFactory.CreateLogger<UseCaseExecutionLoggerTests>().LogInformation("自分たちのログ");
        }

        var log = ReadLog("Test");
        Assert.DoesNotContain("EF Coreのログ", log);
        Assert.Contains("自分たちのログ", log);
    }
}
