using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Composition;

public sealed class LocalWeatherScheduleDbContextFactory : IDesignTimeDbContextFactory<LocalWeatherScheduleDbContext>
{
    // GoogleCalendar版とは別のDBにするため、フォルダを分ける
    public static string DefaultDbPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WeatherSchedule.Local",
        "weatherschedule.db");

    public static string DefaultConnectionString => $"DataSource={DefaultDbPath}";

    // SQLiteはファイルは作るがフォルダは作らないため、DBを開く前に呼ぶ
    public static void EnsureDefaultDbDirectory() =>
        Directory.CreateDirectory(Path.GetDirectoryName(DefaultDbPath)!);

    public LocalWeatherScheduleDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<LocalWeatherScheduleDbContext>().UseSqlite(DefaultConnectionString).Options, TimeProvider.System);
}
