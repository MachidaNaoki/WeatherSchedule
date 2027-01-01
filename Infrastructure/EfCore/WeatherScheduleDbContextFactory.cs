using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure;

public sealed class WeatherScheduleDbContextFactory : IDesignTimeDbContextFactory<WeatherScheduleDbContext>
{
    // exeのフォルダはProgram Files配下だと書き込めず、更新・再インストールで消えることもあるため、ユーザーごとのLocalApplicationDataに置く。
    public static string DefaultDbPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WeatherSchedule",
        "weatherschedule.db");

    public static string DefaultConnectionString => $"DataSource={DefaultDbPath}";

    // SQLiteはファイルは作るがフォルダは作らないため、DBを開く前に呼ぶ。
    public static void EnsureDefaultDbDirectory() =>
        Directory.CreateDirectory(Path.GetDirectoryName(DefaultDbPath)!);

    public WeatherScheduleDbContext CreateDbContext(string[] args)
    {
        EnsureDefaultDbDirectory();
        var optionsBuilder = new DbContextOptionsBuilder<WeatherScheduleDbContext>();
        optionsBuilder.UseSqlite(DefaultConnectionString);
        return new WeatherScheduleDbContext(optionsBuilder.Options, TimeProvider.System);
    }
}
