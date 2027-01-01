using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

public sealed class TestDbContextFactory(DbContextOptions<GoogleCalendarDbContext> options) : IDbContextFactory<GoogleCalendarDbContext>
{
    public GoogleCalendarDbContext CreateDbContext() => new(options);
}
