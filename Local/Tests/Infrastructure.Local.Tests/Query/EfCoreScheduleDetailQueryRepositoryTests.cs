using Application;
using Domain;
using Infrastructure;

namespace Infrastructure.Tests;

[Collection("Database")]
public class EfCoreScheduleDetailQueryRepositoryTests : IDisposable
{
    private static readonly WeatherWarningConditions RainWarning = new(
        new Dictionary<DayOffset, WarningConditionSet> { [new DayOffset(0)] = new([WeatherCondition.Rain]) });

    private readonly SqliteTestDatabaseFixture fixture;
    private readonly TestLocalDbContext repositoryDbContext;
    private readonly EfCoreScheduleDetailQueryRepository repository;

    public EfCoreScheduleDetailQueryRepositoryTests(SqliteTestDatabaseFixture fixture)
    {
        this.fixture = fixture;
        fixture.ResetData();
        repositoryDbContext = fixture.CreateDbContext();
        repository = new EfCoreScheduleDetailQueryRepository(repositoryDbContext);
    }

    [Fact]
    public async Task 指定したIdの予定がバージョンを含む全項目と共に返される()
    {
        fixture.AddRecord(new ScheduleRecord
        {
            Id = "id-1",
            Version = 3,
            Title = "花見",
            StartDate = new DateOnly(2027, 4, 1),
            StartTime = new TimeOnly(9, 30),
            EndDate = new DateOnly(2027, 4, 2),
            EndTime = new TimeOnly(18, 0),
            Location = "東京",
            Description = "場所取りをする",
            WarningConditionsJson = WeatherWarningConditionsJsonMapper.ToJson(RainWarning),
        });
        fixture.AddRecord(new ScheduleRecord
        {
            Id = "id-2",
            Version = 1,
            StartDate = new DateOnly(2027, 5, 1),
            EndDate = new DateOnly(2027, 5, 1),
        });

        var detail = (await repository.GetAsync(new ScheduleId("id-1"))) switch
        {
            ScheduleDetailDto value => value,
            _ => throw new Xunit.Sdk.XunitException("Expected ScheduleDetailDto result."),
        };

        Assert.Equal(new ScheduleIdentity(new ScheduleId("id-1"), "3"), detail.Identity);
        Assert.Equal(new ScheduleTitle("花見"), detail.Title);
        Assert.Equal(
            new SchedulePeriod(
                new ScheduleStartDate(new DateOnly(2027, 4, 1)),
                new DateOnly(2027, 4, 2),
                ScheduleTimeRange.Create(new TimeOnly(9, 30), new TimeOnly(18, 0))),
            detail.Period);
        Assert.Equal(new LocationName("東京"), detail.Location);
        Assert.Equal(new ScheduleDescription("場所取りをする"), detail.Description);
        WarningConditionAssert.SameConditions(RainWarning.Conditions, detail.WarningConditions!.Conditions);
    }

    [Fact]
    public async Task 指定したIdの予定が無い場合NotFoundで失敗する()
    {
        var result = await repository.GetAsync(new ScheduleId("id-1"));

        Assert.True(result is ScheduleDetailQueryNotFound);
    }

    public void Dispose() => repositoryDbContext.Dispose();
}
