using Application;
using Domain;
using Infrastructure;

namespace Infrastructure.Tests;

// 期間の判定のテストは、場所の有無に関わらないため、場所の無い予定で確かめる
[Collection("Database")]
public class EfCoreLocationGroupedScheduleQueryServiceTests : IDisposable
{
    private static readonly WeatherWarningConditions RainWarning = new(
        new Dictionary<DayOffset, WarningConditionSet> { [new DayOffset(0)] = new([WeatherCondition.Rain]) });

    // 4/10から4/16までの1週間。終わりは最終日の翌日の0時
    private static readonly ScheduleRetrievalPeriod Week = new(new DateTime(2027, 4, 10), new DateTime(2027, 4, 17));

    private readonly SqliteTestDatabaseFixture fixture;
    private readonly TestLocalDbContext queryServiceDbContext;
    private readonly EfCoreLocationGroupedScheduleQueryService queryService;

    public EfCoreLocationGroupedScheduleQueryServiceTests(SqliteTestDatabaseFixture fixture)
    {
        this.fixture = fixture;
        fixture.ResetData();
        queryServiceDbContext = fixture.CreateDbContext();
        queryService = new EfCoreLocationGroupedScheduleQueryService(queryServiceDbContext);
    }

    [Fact]
    public async Task 予定が場所無しと未登録の場所と登録済みの場所に分けられ登録済みの場所には座標が付く()
    {
        fixture.AddRecord(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m });
        // 予定の無い場所は、登録済みでも返さない
        fixture.AddRecord(new LocationMasterRecord { Name = "京都", Latitude = 34.985849m, Longitude = 135.758767m });
        fixture.AddRecord(CreateLocatedRecord("id-1", "東京"));
        fixture.AddRecord(CreateLocatedRecord("id-2", "大阪"));
        fixture.AddRecord(CreateLocatedRecord("id-3", null));
        fixture.AddRecord(CreateLocatedRecord("id-4", "東京"));
        fixture.AddRecord(CreateLocatedRecord("id-5", "大阪"));
        fixture.AddRecord(CreateLocatedRecord("id-6", null));

        var result = await queryService.GetAsync(Week);

        Assert.NotNull(result.NoLocation);
        Assert.Equal(["id-3", "id-6"], GetIds(result.NoLocation));
        var unregistered = Assert.Single(result.Unregistered.Groups);
        Assert.Equal(new LocationName("大阪"), unregistered.LocationName);
        Assert.Equal(["id-2", "id-5"], GetIds(unregistered.Schedules));
        var tokyo = new LocationName("東京");
        var registered = Assert.Single(result.Registered.Schedules.Groups);
        Assert.Equal(tokyo, registered.LocationName);
        Assert.Equal(["id-1", "id-4"], GetIds(registered.Schedules));
        Assert.Equal(
            new Dictionary<LocationName, GeoCoordinate> { [tokyo] = new(35.681236m, 139.767125m) },
            result.Registered.Coordinates);
    }

    [Fact]
    public async Task 予定がIdとタイトルと期間と警告条件と共に返される()
    {
        fixture.AddRecord(new ScheduleRecord
        {
            Id = "id-1",
            Version = 1,
            Title = "花見",
            StartDate = new DateOnly(2027, 4, 11),
            StartTime = new TimeOnly(9, 30),
            EndDate = new DateOnly(2027, 4, 11),
            EndTime = new TimeOnly(18, 0),
            WarningConditionsJson = WeatherWarningConditionsJsonMapper.ToJson(RainWarning),
        });

        var result = await queryService.GetAsync(Week);

        Assert.NotNull(result.NoLocation);
        var schedule = Assert.Single(result.NoLocation.Outlines);
        Assert.Equal(new ScheduleId("id-1"), schedule.ScheduleId);
        Assert.Equal(new ScheduleTitle("花見"), schedule.Title);
        var period = new SchedulePeriod(
            new ScheduleStartDate(new DateOnly(2027, 4, 11)),
            new DateOnly(2027, 4, 11),
            ScheduleTimeRange.Create(new TimeOnly(9, 30), new TimeOnly(18, 0)));
        Assert.Equal(period, schedule.Period);
        Assert.NotNull(schedule.WarningConditions);
        WarningConditionAssert.SameConditions(
            DateWarningConditions.Create(period, RainWarning).Conditions, schedule.WarningConditions.Conditions);
    }

    [Theory]
    [InlineData("2027-04-09", "2027-04-10")] // 境界値: 期間の開始日に終わる
    [InlineData("2027-04-16", "2027-04-17")] // 境界値: 期間の最終日に始まる
    [InlineData("2027-04-09", "2027-04-17")] // 期間全体をまたぐ
    public async Task 期間に一部でもかかる予定は返される(string startDate, string endDate)
    {
        fixture.AddRecord(CreateAllDayRecord("id-1", DateOnly.Parse(startDate), DateOnly.Parse(endDate)));

        var result = await queryService.GetAsync(Week);

        Assert.NotNull(result.NoLocation);
        Assert.Single(result.NoLocation.Outlines);
    }

    [Theory]
    [InlineData("2027-04-08", "2027-04-09")] // 境界値: 期間の開始日の前日に終わる
    [InlineData("2027-04-17", "2027-04-18")] // 境界値: 期間の最終日の翌日に始まる
    public async Task 期間にかからない予定は返されない(string startDate, string endDate)
    {
        fixture.AddRecord(CreateAllDayRecord("id-1", DateOnly.Parse(startDate), DateOnly.Parse(endDate)));

        var result = await queryService.GetAsync(Week);

        Assert.Null(result.NoLocation);
    }

    [Fact]
    public async Task 期間の開始日の0時ちょうどに終わる予定は前日までの予定として返されない()
    {
        fixture.AddRecord(CreateTimedRecord("id-1", new DateOnly(2027, 4, 9), new DateOnly(2027, 4, 10), endTime: new TimeOnly(0, 0)));

        var result = await queryService.GetAsync(Week);

        Assert.Null(result.NoLocation);
    }

    [Fact]
    public async Task 期間の開始日の0時を過ぎて終わる予定は返される()
    {
        fixture.AddRecord(CreateTimedRecord("id-1", new DateOnly(2027, 4, 9), new DateOnly(2027, 4, 10), endTime: new TimeOnly(0, 1)));

        var result = await queryService.GetAsync(Week);

        Assert.NotNull(result.NoLocation);
        Assert.Single(result.NoLocation.Outlines);
    }

    private static ScheduleRecord CreateLocatedRecord(string id, string? location)
    {
        var record = CreateAllDayRecord(id, new DateOnly(2027, 4, 11), new DateOnly(2027, 4, 11));
        record.Location = location;
        return record;
    }

    private static ScheduleRecord CreateAllDayRecord(string id, DateOnly startDate, DateOnly endDate)
        => new() { Id = id, Version = 1, StartDate = startDate, EndDate = endDate };

    private static ScheduleRecord CreateTimedRecord(string id, DateOnly startDate, DateOnly endDate, TimeOnly endTime)
        => new() { Id = id, Version = 1, StartDate = startDate, StartTime = new TimeOnly(21, 0), EndDate = endDate, EndTime = endTime };

    private static IEnumerable<string> GetIds(ScheduleOutlines schedules)
        => schedules.Outlines.Select(outline => outline.ScheduleId.Value);

    public void Dispose() => queryServiceDbContext.Dispose();
}
