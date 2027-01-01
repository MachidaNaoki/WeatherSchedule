using Composition;
using Infrastructure;

namespace Batch;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (WindowsAppNotificationRegistration.IsLaunchedByClick(args))
        {
            WindowsAppNotificationRegistration.ReceiveClick();
            return 0;
        }

        return await BatchRunner.RunAsync(
            args,
            DeveloperLoggerFactory.GetLogDirectory(WeatherScheduleDbContextFactory.DefaultDbPath),
            GoogleCalendarBatch.RunAsync,
            GoogleCalendarUnexpectedErrorFormatter.Format);
    }
}
