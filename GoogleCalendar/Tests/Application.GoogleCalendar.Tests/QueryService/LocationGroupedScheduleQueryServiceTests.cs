using Application;
using Domain;
using Moq;

namespace Application.Tests;

// 予定の場所ごとのまとめ方はScheduleOutlineAssemblerTestsで網羅し、ここでは登録の有無で分けることと座標の取得を確かめる
public class LocationGroupedScheduleQueryServiceTests
{
    private static readonly GeoCoordinate TokyoCoordinate = new(35.681236m, 139.767125m);
    private static readonly ScheduleRetrievalPeriod Period = new(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));

    private static ScheduleReadModel CreateSchedule(string id, string? location)
    {
        var date = new DateOnly(2026, 12, 8);
        return new(
            new ScheduleId(id),
            new ScheduleTitle("会議"),
            new SchedulePeriod(new ScheduleStartDate(date), date, new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))),
            location is null ? null : new LocationName(location),
            null);
    }

    private static Mock<IScheduleListQueryRepository> CreateScheduleListMock(params ScheduleReadModel[] items)
    {
        var mock = new Mock<IScheduleListQueryRepository>();
        mock.Setup(l => l.ListAsync(It.IsAny<ScheduleRetrievalPeriod>(), It.IsAny<CancellationToken>())).ReturnsAsync(items);
        return mock;
    }

    // 東京だけが登録済みの状態にし、問い合わせられた場所名のうち登録済みのものだけを返すようにする
    private static Mock<IRegisteredLocationCoordinatesQueryRepository> CreateCoordinatesMock()
    {
        var mock = new Mock<IRegisteredLocationCoordinatesQueryRepository>();
        mock.Setup(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlySet<LocationName> names, CancellationToken _) => names
                .Where(name => name == new LocationName("東京"))
                .ToDictionary(name => name, _ => TokyoCoordinate));
        return mock;
    }

    [Fact]
    public async Task 予定が場所無しと未登録の場所と登録済みの場所に分けられ登録済みの場所には座標が付く()
    {
        var scheduleListMock = CreateScheduleListMock(
            CreateSchedule("id-1", "東京"),
            CreateSchedule("id-2", "大阪"),
            CreateSchedule("id-3", null),
            CreateSchedule("id-4", "東京"),
            CreateSchedule("id-5", "大阪"));
        var queryService = new LocationGroupedScheduleQueryService(scheduleListMock.Object, CreateCoordinatesMock().Object);

        var result = await queryService.GetAsync(Period);

        Assert.NotNull(result.NoLocation);
        Assert.Equal([new ScheduleId("id-3")], GetIds(result.NoLocation));
        var unregistered = Assert.Single(result.Unregistered.Groups);
        Assert.Equal(new LocationName("大阪"), unregistered.LocationName);
        Assert.Equal([new ScheduleId("id-2"), new ScheduleId("id-5")], GetIds(unregistered.Schedules));
        var registered = Assert.Single(result.Registered.Schedules.Groups);
        Assert.Equal(new LocationName("東京"), registered.LocationName);
        Assert.Equal([new ScheduleId("id-1"), new ScheduleId("id-4")], GetIds(registered.Schedules));
        Assert.Equal(new Dictionary<LocationName, GeoCoordinate> { [new LocationName("東京")] = TokyoCoordinate }, result.Registered.Coordinates);
    }

    [Fact]
    public async Task 場所のある予定が無い場合は座標を取得せず場所無しの予定だけを返す()
    {
        var coordinatesMock = CreateCoordinatesMock();
        var queryService = new LocationGroupedScheduleQueryService(
            CreateScheduleListMock(CreateSchedule("id-1", null)).Object, coordinatesMock.Object);

        var result = await queryService.GetAsync(Period);

        Assert.NotNull(result.NoLocation);
        Assert.Equal([new ScheduleId("id-1")], GetIds(result.NoLocation));
        Assert.Empty(result.Unregistered.Groups);
        Assert.Empty(result.Registered.Schedules.Groups);
        Assert.Empty(result.Registered.Coordinates);
        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task 指定した期間が予定の取得に渡されCancellationTokenが予定と座標の両方の取得に渡される()
    {
        var scheduleListMock = CreateScheduleListMock(CreateSchedule("id-1", "東京"));
        var coordinatesMock = CreateCoordinatesMock();
        var queryService = new LocationGroupedScheduleQueryService(scheduleListMock.Object, coordinatesMock.Object);
        using var cancellationTokenSource = new CancellationTokenSource();

        await queryService.GetAsync(Period, cancellationTokenSource.Token);

        scheduleListMock.Verify(l => l.ListAsync(Period, cancellationTokenSource.Token), Times.Once());
        coordinatesMock.Verify(r => r.GetRegisteredCoordinatesAsync(It.IsAny<IReadOnlySet<LocationName>>(), cancellationTokenSource.Token), Times.Once());
    }

    private static IEnumerable<ScheduleId> GetIds(ScheduleOutlines schedules) => schedules.Outlines.Select(outline => outline.ScheduleId);
}
