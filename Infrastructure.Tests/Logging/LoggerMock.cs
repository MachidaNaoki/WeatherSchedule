using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests;

internal sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);

internal static class LoggerMock
{
    // ILogger.Logは型引数が非公開の型になり、Verifyで文面を確かめにくいため、記録された内容をentriesに集める
    public static Mock<TLogger> Create<TLogger>(List<LogEntry> entries)
        where TLogger : class, ILogger
    {
        var loggerMock = new Mock<TLogger>();
        loggerMock.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        loggerMock
            .Setup(l => l.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                (Func<It.IsAnyType, Exception?, string>)It.IsAny<object>()))
            .Callback(new InvocationAction(invocation => entries.Add(new LogEntry(
                (LogLevel)invocation.Arguments[0]!,
                invocation.Arguments[2]!.ToString()!,
                (Exception?)invocation.Arguments[3]))));
        return loggerMock;
    }
}
