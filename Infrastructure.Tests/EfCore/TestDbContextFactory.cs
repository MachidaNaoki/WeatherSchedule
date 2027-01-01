using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

public sealed class TestDbContextFactory(DbContextOptions<WeatherScheduleDbContext> options) : IDbContextFactory<WeatherScheduleDbContext>
{
    public WeatherScheduleDbContext CreateDbContext() => new(options, TimeProvider.System);
}
