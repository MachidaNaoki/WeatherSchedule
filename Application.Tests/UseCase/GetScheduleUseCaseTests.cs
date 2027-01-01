using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class GetScheduleUseCaseTests
{
    [Fact]
    public async Task IDを渡すと成功しリポジトリが返した予定がそのまま返る()
    {
        var expected = new ScheduleDetailDto(
            new ScheduleIdentity(new ScheduleId("event-id-1"), "etag-1"),
            new ScheduleTitle("会議"),
            new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 23)), new DateOnly(2026, 11, 23), new ScheduleTimeRange(new TimeOnly(10, 30), new TimeOnly(11, 30))),
            new LocationName("東京"),
            new ScheduleDescription("会議の詳細"),
            new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>()));
        var id = new ScheduleId("event-id-1");
        var queryRepositoryMock = new Mock<IScheduleDetailQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetAsync(id)).ReturnsAsync((ScheduleDetailQueryResult)expected);
        var useCase = new GetScheduleUseCase(queryRepositoryMock.Object);

        var result = await useCase.ExecuteAsync(id);

        Assert.True(result is ScheduleDetailDto);
        Assert.Same(expected, result switch { ScheduleDetailDto detail => detail, _ => null });
        queryRepositoryMock.Verify(r => r.GetAsync(id), Times.Once());
    }

    [Fact]
    public async Task リポジトリがNotFoundを返す場合NotFoundで失敗する()
    {
        var id = new ScheduleId("event-id-1");
        var queryRepositoryMock = new Mock<IScheduleDetailQueryRepository>();
        queryRepositoryMock.Setup(r => r.GetAsync(id)).ReturnsAsync((ScheduleDetailQueryResult)new ScheduleDetailQueryNotFound());
        var useCase = new GetScheduleUseCase(queryRepositoryMock.Object);

        var result = await useCase.ExecuteAsync(id);

        Assert.True(result is GetScheduleNotFound);
    }
}
