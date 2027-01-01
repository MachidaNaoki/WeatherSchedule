using Domain;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

[Collection("Database")]
public class EfCoreScheduleRepositoryTests : IDisposable
{
    private static readonly WeatherWarningConditions RainWarning = new(
        new Dictionary<DayOffset, WarningConditionSet> { [new DayOffset(0)] = new([WeatherCondition.Rain]) });

    private static readonly WeatherWarningConditions SnowWarning = new(
        new Dictionary<DayOffset, WarningConditionSet> { [new DayOffset(-1)] = new([WeatherCondition.Snow, WeatherCondition.Thunderstorm]) });

    private readonly SqliteTestDatabaseFixture fixture;
    private readonly TestLocalDbContext repositoryDbContext;
    private readonly EfCoreScheduleRepository repository;

    public EfCoreScheduleRepositoryTests(SqliteTestDatabaseFixture fixture)
    {
        this.fixture = fixture;
        fixture.ResetData();
        repositoryDbContext = fixture.CreateDbContext();
        repository = new EfCoreScheduleRepository(repositoryDbContext);
    }

    [Fact]
    public async Task AddAsyncで時刻ありの予定の全項目がバージョン1で保存される()
    {
        await repository.AddAsync(new Schedule(
            new ScheduleTitle("花見"),
            TimedPeriod(new DateOnly(2027, 4, 1), new TimeOnly(9, 30), new DateOnly(2027, 4, 2), new TimeOnly(18, 0)),
            new LocationName("東京"),
            new ScheduleDescription("場所取りをする"),
            RainWarning));

        var record = Assert.Single(ReadRecords());
        Assert.Equal(1, record.Version);
        Assert.Equal("花見", record.Title);
        Assert.Equal(new DateOnly(2027, 4, 1), record.StartDate);
        Assert.Equal(new TimeOnly(9, 30), record.StartTime);
        Assert.Equal(new DateOnly(2027, 4, 2), record.EndDate);
        Assert.Equal(new TimeOnly(18, 0), record.EndTime);
        Assert.Equal("東京", record.Location);
        Assert.Equal("場所取りをする", record.Description);
        Assert.Equal(WeatherWarningConditionsJsonMapper.ToJson(RainWarning), record.WarningConditionsJson);
    }

    [Fact]
    public async Task AddAsyncで終日の予定は終了日がそのまま時刻なしで保存される()
    {
        await repository.AddAsync(new Schedule(
            new ScheduleTitle("旅行"),
            AllDayPeriod(new DateOnly(2027, 4, 1), new DateOnly(2027, 4, 3)),
            new LocationName("東京"),
            new ScheduleDescription(string.Empty),
            RainWarning));

        var record = Assert.Single(ReadRecords());
        Assert.Equal(new DateOnly(2027, 4, 1), record.StartDate);
        Assert.Equal(new DateOnly(2027, 4, 3), record.EndDate);
        Assert.Null(record.StartTime);
        Assert.Null(record.EndTime);
    }

    [Fact]
    public async Task AddAsyncでタイトルと場所と警告条件が無い予定はどれもnullで保存される()
    {
        await repository.AddAsync(new Schedule(
            null,
            AllDayPeriod(new DateOnly(2027, 4, 1), new DateOnly(2027, 4, 1)),
            null,
            new ScheduleDescription(string.Empty),
            null));

        var record = Assert.Single(ReadRecords());
        Assert.Null(record.Title);
        Assert.Null(record.Location);
        Assert.Null(record.WarningConditionsJson);
    }

    [Fact]
    public async Task AddAsyncで内容が同じ予定を2件追加すると異なるIdで両方保存される()
    {
        await repository.AddAsync(CreateNewSchedule());
        await repository.AddAsync(CreateNewSchedule());

        var records = ReadRecords();
        Assert.Equal(2, records.Count);
        Assert.NotEqual(records[0].Id, records[1].Id);
    }

    [Fact]
    public async Task LoadAsyncでバージョンが一致する場合保存済みの全項目を持つScheduleが返される()
    {
        fixture.AddRecord(CreateRecord("id-1", version: 3));

        var schedule = await LoadSucceededAsync("id-1", "3");

        Assert.Equal(new ScheduleIdentity(new ScheduleId("id-1"), "3"), schedule.Identity);
        Assert.Equal(new ScheduleTitle("花見"), schedule.Title);
        Assert.Equal(TimedPeriod(new DateOnly(2027, 4, 1), new TimeOnly(9, 30), new DateOnly(2027, 4, 2), new TimeOnly(18, 0)), schedule.Period);
        Assert.Equal(new LocationName("東京"), schedule.Location);
        Assert.Equal(new ScheduleDescription("場所取りをする"), schedule.Description);
        WarningConditionAssert.SameConditions(RainWarning.Conditions, schedule.WarningConditions!.Conditions);
        Assert.False(schedule.IsDeleted);
    }

    [Fact]
    public async Task LoadAsyncで時刻なしの予定は終日になりタイトルと場所と警告条件が無ければnullになる()
    {
        fixture.AddRecord(new ScheduleRecord
        {
            Id = "id-1",
            Version = 1,
            StartDate = new DateOnly(2027, 4, 1),
            EndDate = new DateOnly(2027, 4, 3),
        });

        var schedule = await LoadSucceededAsync("id-1", "1");

        Assert.Equal(AllDayPeriod(new DateOnly(2027, 4, 1), new DateOnly(2027, 4, 3)), schedule.Period);
        Assert.Null(schedule.Title);
        Assert.Null(schedule.Location);
        Assert.Null(schedule.WarningConditions);
    }

    [Fact]
    public async Task LoadAsyncでバージョンが異なる場合ChangedByOthersで失敗する()
    {
        fixture.AddRecord(CreateRecord("id-1", version: 2));

        var result = await repository.LoadAsync(new ScheduleIdentity(new ScheduleId("id-1"), "1"));

        Assert.True(result is ScheduleLoadChangedByOthers);
    }

    [Fact]
    public async Task LoadAsyncで予定が既に無い場合ChangedByOthersで失敗する()
    {
        var result = await repository.LoadAsync(new ScheduleIdentity(new ScheduleId("id-1"), "1"));

        Assert.True(result is ScheduleLoadChangedByOthers);
    }

    [Fact]
    public async Task LoadAsyncした予定をUpdateしてSaveAsyncすると成功し全項目が更新されバージョンが上がる()
    {
        fixture.AddRecord(CreateRecord("id-1", version: 1));
        var schedule = await LoadSucceededAsync("id-1", "1");
        schedule.Update(
            new ScheduleTitle("雪まつり"),
            TimedPeriod(new DateOnly(2027, 2, 4), new TimeOnly(10, 0), new DateOnly(2027, 2, 5), new TimeOnly(17, 0)),
            new LocationName("札幌"),
            new ScheduleDescription("防寒着を持つ"),
            SnowWarning);

        var result = await repository.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveSucceeded);
        var record = Assert.Single(ReadRecords());
        Assert.Equal("id-1", record.Id);
        Assert.Equal(2, record.Version);
        Assert.Equal("雪まつり", record.Title);
        Assert.Equal(new DateOnly(2027, 2, 4), record.StartDate);
        Assert.Equal(new TimeOnly(10, 0), record.StartTime);
        Assert.Equal(new DateOnly(2027, 2, 5), record.EndDate);
        Assert.Equal(new TimeOnly(17, 0), record.EndTime);
        Assert.Equal("札幌", record.Location);
        Assert.Equal("防寒着を持つ", record.Description);
        Assert.Equal(WeatherWarningConditionsJsonMapper.ToJson(SnowWarning), record.WarningConditionsJson);
    }

    [Fact]
    public async Task SaveAsyncでの更新で終日に変えタイトルと場所と警告条件を外すと保存済みの値が消える()
    {
        fixture.AddRecord(CreateRecord("id-1", version: 1));
        var schedule = await LoadSucceededAsync("id-1", "1");
        schedule.Update(
            null,
            AllDayPeriod(new DateOnly(2027, 4, 1), new DateOnly(2027, 4, 2)),
            null,
            new ScheduleDescription(string.Empty),
            null);

        var result = await repository.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveSucceeded);
        var record = Assert.Single(ReadRecords());
        Assert.Null(record.Title);
        Assert.Null(record.StartTime);
        Assert.Null(record.EndTime);
        Assert.Null(record.Location);
        Assert.Equal(string.Empty, record.Description);
        Assert.Null(record.WarningConditionsJson);
    }

    [Fact]
    public async Task SaveAsyncでの更新でバージョンが異なる場合ChangedByOthersで失敗し更新されない()
    {
        fixture.AddRecord(CreateRecord("id-1", version: 2));
        var schedule = CreateLoadedSchedule("id-1", "1");
        schedule.Update(new ScheduleTitle("雪まつり"), schedule.Period, schedule.Location, schedule.Description, schedule.WarningConditions);

        var result = await repository.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveChangedByOthers);
        var record = Assert.Single(ReadRecords());
        Assert.Equal("花見", record.Title);
        Assert.Equal(2, record.Version);
    }

    [Fact]
    public async Task SaveAsyncでの更新で予定が既に無い場合ChangedByOthersで失敗し追加もされない()
    {
        var schedule = CreateLoadedSchedule("id-1", "1");
        schedule.Update(new ScheduleTitle("雪まつり"), schedule.Period, schedule.Location, schedule.Description, schedule.WarningConditions);

        var result = await repository.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveChangedByOthers);
        Assert.Empty(ReadRecords());
    }

    [Fact]
    public async Task LoadAsyncした予定をDeleteしてSaveAsyncすると成功しその予定だけが削除される()
    {
        fixture.AddRecord(CreateRecord("id-1", version: 1));
        fixture.AddRecord(CreateRecord("id-2", version: 1));
        var schedule = await LoadSucceededAsync("id-1", "1");
        schedule.Delete();

        var result = await repository.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveSucceeded);
        var record = Assert.Single(ReadRecords());
        Assert.Equal("id-2", record.Id);
    }

    [Fact]
    public async Task SaveAsyncでの削除でバージョンが異なる場合ChangedByOthersで失敗し削除されない()
    {
        fixture.AddRecord(CreateRecord("id-1", version: 2));
        var schedule = CreateLoadedSchedule("id-1", "1");
        schedule.Delete();

        var result = await repository.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveChangedByOthers);
        Assert.Single(ReadRecords());
    }

    [Fact]
    public async Task SaveAsyncでの削除で予定が既に無い場合ChangedByOthersで失敗する()
    {
        var schedule = CreateLoadedSchedule("id-1", "1");
        schedule.Delete();

        var result = await repository.SaveAsync(schedule);

        Assert.True(result is ScheduleSaveChangedByOthers);
    }

    private static SchedulePeriod TimedPeriod(DateOnly startDate, TimeOnly startTime, DateOnly endDate, TimeOnly endTime)
        => new(new ScheduleStartDate(startDate), endDate, ScheduleTimeRange.Create(startTime, endTime));

    private static SchedulePeriod AllDayPeriod(DateOnly startDate, DateOnly endDate)
        => new(new ScheduleStartDate(startDate), endDate, ScheduleTimeRange.CreateAllDay());

    private static Schedule CreateNewSchedule()
        => new(
            new ScheduleTitle("花見"),
            AllDayPeriod(new DateOnly(2027, 4, 1), new DateOnly(2027, 4, 1)),
            new LocationName("東京"),
            new ScheduleDescription(string.Empty),
            null);

    private static Schedule CreateLoadedSchedule(string id, string version)
        => new(
            new ScheduleIdentity(new ScheduleId(id), version),
            new ScheduleTitle("花見"),
            AllDayPeriod(new DateOnly(2027, 4, 1), new DateOnly(2027, 4, 1)),
            new LocationName("東京"),
            new ScheduleDescription(string.Empty),
            null);

    private static ScheduleRecord CreateRecord(string id, int version)
        => new()
        {
            Id = id,
            Version = version,
            Title = "花見",
            StartDate = new DateOnly(2027, 4, 1),
            StartTime = new TimeOnly(9, 30),
            EndDate = new DateOnly(2027, 4, 2),
            EndTime = new TimeOnly(18, 0),
            Location = "東京",
            Description = "場所取りをする",
            WarningConditionsJson = WeatherWarningConditionsJsonMapper.ToJson(RainWarning),
        };

    private async Task<Schedule> LoadSucceededAsync(string id, string version)
        => (await repository.LoadAsync(new ScheduleIdentity(new ScheduleId(id), version))) switch
        {
            Schedule value => value,
            _ => throw new Xunit.Sdk.XunitException("Expected Schedule result."),
        };

    // Repositoryとは別のDbContextで読み、DBに保存された値を確かめる
    private List<ScheduleRecord> ReadRecords()
    {
        using var dbContext = fixture.CreateDbContext();
        return dbContext.ScheduleRecords.AsNoTracking().ToList();
    }

    public void Dispose() => repositoryDbContext.Dispose();
}
