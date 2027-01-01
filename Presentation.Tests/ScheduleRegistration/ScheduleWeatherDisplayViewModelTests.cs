using Application;
using Domain;
using Moq;
using Presentation;
using Xunit;

namespace Presentation.Tests;

public class ScheduleWeatherDisplayViewModelTests
{
    private static readonly LocationName Tokyo = new("東京");

    private static SchedulePeriodInputViewModel CreatePeriod(DateOnly startDate, DateOnly endDate)
    {
        return new SchedulePeriodInputViewModel(new SchedulePeriod(
            new ScheduleStartDate(startDate),
            endDate,
            new ScheduleTimeRange(new TimeOnly(10, 0), new TimeOnly(11, 0))));
    }

    private static LocationWeathers CreateWeathers()
    {
        var repositoryMock = new Mock<ISingleCoordinateWeatherQueryRepository>();
        repositoryMock.Setup(r => r.GetDailyForecastAsync(It.IsAny<GeoCoordinate>(), It.IsAny<IReadOnlySet<DateOnly>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<DateOnly, WeatherCondition>
            {
                [new DateOnly(2026, 11, 22)] = WeatherCondition.Clear,
                [new DateOnly(2026, 11, 23)] = WeatherCondition.Rain,
                [new DateOnly(2026, 11, 24)] = WeatherCondition.Snow,
                [new DateOnly(2026, 11, 25)] = WeatherCondition.Fog,
            });
        return new LocationWeathers(TestScopeFactory.Of(TestLocationWeatherUseCase.Create(repositoryMock)));
    }

    private static HashSet<DateOnly> AllDates() => new()
    {
        new(2026, 11, 22),
        new(2026, 11, 23),
        new(2026, 11, 24),
        new(2026, 11, 25),
    };

    [Fact]
    public async Task 保持している天気のうち期間内の日付だけを日付順に公開する()
    {
        var weathers = CreateWeathers();
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24));
        var viewModel = new ScheduleWeatherDisplayViewModel(weathers, period);

        await weathers.RefreshAsync(Tokyo, AllDates());

        Assert.Equal(
            new List<KeyValuePair<DateOnly, WeatherCondition>>
            {
                new(new DateOnly(2026, 11, 23), WeatherCondition.Rain),
                new(new DateOnly(2026, 11, 24), WeatherCondition.Snow),
            },
            viewModel.Weathers);
    }

    [Fact]
    public async Task 期間を変更すると表示する天気の範囲も追従する()
    {
        var weathers = CreateWeathers();
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24));
        var viewModel = new ScheduleWeatherDisplayViewModel(weathers, period);
        await weathers.RefreshAsync(Tokyo, AllDates());

        period.EndDate = new DateOnly(2026, 11, 25);

        Assert.Equal(
            new List<KeyValuePair<DateOnly, WeatherCondition>>
            {
                new(new DateOnly(2026, 11, 23), WeatherCondition.Rain),
                new(new DateOnly(2026, 11, 24), WeatherCondition.Snow),
                new(new DateOnly(2026, 11, 25), WeatherCondition.Fog),
            },
            viewModel.Weathers);
    }

    [Fact]
    public async Task 期間が不正な場合は天気を空にする()
    {
        var weathers = CreateWeathers();
        var period = CreatePeriod(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 24));
        var viewModel = new ScheduleWeatherDisplayViewModel(weathers, period);
        await weathers.RefreshAsync(Tokyo, AllDates());

        period.EndDate = new DateOnly(2026, 11, 22);

        Assert.Empty(viewModel.Weathers);
    }
}
