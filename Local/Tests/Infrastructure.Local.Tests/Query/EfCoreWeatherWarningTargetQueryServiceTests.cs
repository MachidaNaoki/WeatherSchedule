using Application;
using Domain;
using Infrastructure;

namespace Infrastructure.Tests;

// 期間にかかるかの判定はEfCoreLocationGroupedScheduleQueryServiceTestsで網羅し、ここではその判定を使っていることだけを確かめる
[Collection("Database")]
public class EfCoreWeatherWarningTargetQueryServiceTests : IDisposable
{
    private static readonly WeatherWarningConditions RainWarning = new(
        new Dictionary<DayOffset, WarningConditionSet> { [new DayOffset(0)] = new([WeatherCondition.Rain]) });

    // 4/10から4/16までの1週間。終わりは最終日の翌日の0時
    private static readonly ScheduleRetrievalPeriod Week = new(new DateTime(2027, 4, 10), new DateTime(2027, 4, 17));

    private readonly SqliteTestDatabaseFixture fixture;
    private readonly TestLocalDbContext queryServiceDbContext;
    private readonly EfCoreWeatherWarningTargetQueryService queryService;

    public EfCoreWeatherWarningTargetQueryServiceTests(SqliteTestDatabaseFixture fixture)
    {
        this.fixture = fixture;
        fixture.ResetData();
        queryServiceDbContext = fixture.CreateDbContext();
        queryService = new EfCoreWeatherWarningTargetQueryService(queryServiceDbContext);
    }

    [Fact]
    public async Task 場所と警告条件の両方がある予定だけが登録済みの場所は座標付きで未登録の場所は座標無しで場所ごとにまとめられる()
    {
        fixture.AddRecord(new LocationMasterRecord { Name = "東京", Latitude = 35.681236m, Longitude = 139.767125m });
        fixture.AddRecord(new LocationMasterRecord { Name = "京都", Latitude = 34.985849m, Longitude = 135.758767m });
        fixture.AddRecord(CreateRecord("会議A", "東京", RainWarning));
        fixture.AddRecord(CreateRecord("会議B", "大阪", RainWarning));
        fixture.AddRecord(CreateRecord("会議C", "東京", RainWarning));
        fixture.AddRecord(CreateRecord("会議D", "大阪", RainWarning));
        // 警告条件が無い予定は、場所が登録済みでも未登録でも対象にならない
        fixture.AddRecord(CreateRecord("会議E", "京都", null));
        fixture.AddRecord(CreateRecord("会議F", "名古屋", null));
        fixture.AddRecord(CreateRecord("会議G", null, RainWarning));

        var result = await queryService.GetAsync(Week);

        var tokyo = new LocationName("東京");
        var registered = Assert.Single(result.Registered.Schedules.Groups);
        Assert.Equal(tokyo, registered.Key);
        Assert.Equal(["会議A", "会議C"], GetSortedTitles(registered.Value));
        Assert.Equal(
            new Dictionary<LocationName, GeoCoordinate> { [tokyo] = new(35.681236m, 139.767125m) },
            result.Registered.Coordinates);
        var unregistered = Assert.Single(result.Unregistered.Groups);
        Assert.Equal(new LocationName("大阪"), unregistered.Key);
        Assert.Equal(["会議B", "会議D"], GetSortedTitles(unregistered.Value));
    }

    [Fact]
    public async Task 対象の予定がタイトルと期間と警告条件と共に返される()
    {
        fixture.AddRecord(CreateRecord("花見", "東京", RainWarning));

        var result = await queryService.GetAsync(Week);

        var target = Assert.Single(Assert.Single(result.Unregistered.Groups).Value.Targets);
        Assert.Equal(new ScheduleTitle("花見"), target.Title);
        var period = new SchedulePeriod(
            new ScheduleStartDate(new DateOnly(2027, 4, 11)),
            new DateOnly(2027, 4, 11),
            ScheduleTimeRange.Create(new TimeOnly(9, 30), new TimeOnly(18, 0)));
        Assert.Equal(period, target.Period);
        WarningConditionAssert.SameConditions(
            DateWarningConditions.Create(period, RainWarning).Conditions, target.WarningConditions.Conditions);
    }

    [Fact]
    public async Task 期間の開始日の0時ちょうどに終わる予定は前日までの予定として返されない()
    {
        var record = CreateRecord("夜桜", "東京", RainWarning);
        record.StartDate = new DateOnly(2027, 4, 9);
        record.StartTime = new TimeOnly(21, 0);
        record.EndDate = new DateOnly(2027, 4, 10);
        record.EndTime = new TimeOnly(0, 0);
        fixture.AddRecord(record);

        var result = await queryService.GetAsync(Week);

        Assert.Empty(result.Registered.Schedules.Groups);
        Assert.Empty(result.Unregistered.Groups);
    }

    private static ScheduleRecord CreateRecord(string title, string? location, WeatherWarningConditions? warningConditions) => new()
    {
        Id = title,
        Version = 1,
        Title = title,
        StartDate = new DateOnly(2027, 4, 11),
        StartTime = new TimeOnly(9, 30),
        EndDate = new DateOnly(2027, 4, 11),
        EndTime = new TimeOnly(18, 0),
        Location = location,
        WarningConditionsJson = warningConditions is null ? null : WeatherWarningConditionsJsonMapper.ToJson(warningConditions),
    };

    // 予定の並び順は決まっていないため、並べ替えて比べる
    private static IEnumerable<string?> GetSortedTitles(ScheduleWarningTargets targets)
        => targets.Targets.Select(target => target.Title?.Value).Order(StringComparer.Ordinal);

    public void Dispose() => queryServiceDbContext.Dispose();
}
