using Application;
using Domain;
using Moq;
using Xunit;

namespace Application.Tests;

public class RegisterScheduleUseCaseTests
{
    [Theory]
    [InlineData("東京")]
    [InlineData(null)]
    public async Task 値オブジェクトを渡して実行するとそれらを持つScheduleがリポジトリに保存される(string? locationName)
    {
        await AssertScheduleIsSavedWithLocation(locationName is null ? null : new LocationName(locationName));
    }

    private static async Task AssertScheduleIsSavedWithLocation(LocationName? location)
    {
        var repositoryMock = new Mock<IScheduleRepository>();
        repositoryMock.Setup(r => r.AddAsync(It.IsAny<Schedule>())).Returns(Task.CompletedTask);
        var useCase = new RegisterScheduleUseCase(repositoryMock.Object);
        var title = new ScheduleTitle("会議");
        var period = new SchedulePeriod(new ScheduleStartDate(new DateOnly(2026, 11, 21)), new DateOnly(2026, 11, 21), new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0)));
        var description = new ScheduleDescription("会議の詳細");
        var warningConditions = new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>
        {
            [new DayOffset(-1)] = new WarningConditionSet(new HashSet<WeatherCondition> { WeatherCondition.Rain }),
        });

        await useCase.ExecuteAsync(title, period, location, description, warningConditions);

        repositoryMock.Verify(
            r => r.AddAsync(It.Is<Schedule>(s => s.Title == title && s.Period == period && s.Location == location && s.Description == description && s.WarningConditions == warningConditions)),
            Times.Once());
    }
}
