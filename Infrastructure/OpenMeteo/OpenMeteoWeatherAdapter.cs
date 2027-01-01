using Application;
using Domain;

namespace Infrastructure;

public sealed class OpenMeteoWeatherAdapter(
    IOpenMeteoForecastWeatherApi forecastApi, IOpenMeteoArchiveWeatherApi archiveApi, TimeProvider timeProvider)
    : IWeatherQueryRepository, ISingleCoordinateWeatherQueryRepository
{
    // forecast APIが対応する未来日数(16日先まで)に収まるよう、安全側に2日分の余裕を持たせた値
    // (早朝など実行タイミングによってtodayがAPI側の基準日とずれるとMaxForecastDaysAhead=15でもエラーになるため)
    private const int MaxForecastDaysAhead = 14;

    // archive APIはデータ確定までに数日(概ね5日程度)の遅延があるため、
    // その遅延より余裕を持った1週間を境に、より古い日付はarchive APIへ切り替える
    private const int ArchiveThresholdDaysAgo = 7;

    public async Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>>> GetDailyForecastAsync(
        IReadOnlySet<GeoCoordinate> coordinates, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var clampedEndDate = Min(endDate, today.AddDays(MaxForecastDaysAhead));
        var boundaryDate = today.AddDays(-ArchiveThresholdDaysAgo);
        var archiveRange = ToRange(startDate, Min(clampedEndDate, boundaryDate.AddDays(-1)));
        var forecastRange = ToRange(Max(startDate, boundaryDate), clampedEndDate);

        var archiveResult = await FetchByRangeAsync(coordinates, archiveRange, archiveApi.GetDailyForecastAsync, cancellationToken);
        var forecastResult = await FetchByRangeAsync(coordinates, forecastRange, forecastApi.GetDailyForecastAsync, cancellationToken);

        return ToWeatherConditions(Merge(archiveResult, forecastResult));
    }

    // Open-Meteoの呼び出しは複数座標をまとめて受け取る形のため、1座標のセットで呼んで結果から取り出す
    public async Task<IReadOnlyDictionary<DateOnly, WeatherCondition>> GetDailyForecastAsync(
        GeoCoordinate coordinate, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        var weathersByCoordinate = await GetDailyForecastAsync(
            new HashSet<GeoCoordinate> { coordinate }, startDate, endDate, cancellationToken);
        return weathersByCoordinate.GetValueOrDefault(coordinate, EmptyWeatherConditions);
    }

    private static readonly IReadOnlyDictionary<DateOnly, WeatherCondition> EmptyWeatherConditions = new Dictionary<DateOnly, WeatherCondition>();

    private static readonly IReadOnlyDictionary<DateOnly, int> EmptyWeatherCodes = new Dictionary<DateOnly, int>();

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;

    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    private static (DateOnly Min, DateOnly Max)? ToRange(DateOnly start, DateOnly end) => start <= end ? (start, end) : null;

    private static async Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>> FetchByRangeAsync(
        IReadOnlySet<GeoCoordinate> coordinates, (DateOnly Min, DateOnly Max)? range,
        Func<IReadOnlySet<GeoCoordinate>, DateOnly, DateOnly, CancellationToken, Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>>> fetchAsync,
        CancellationToken cancellationToken)
        => range is null
            ? new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>()
            : await fetchAsync(coordinates, range.Value.Min, range.Value.Max, cancellationToken);

    private static IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>> Merge(
        IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>> first,
        IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>> second)
        => first.Keys.Union(second.Keys).ToDictionary(
            coordinate => coordinate,
            coordinate => (IReadOnlyDictionary<DateOnly, int>)GetWeatherCodes(first, coordinate)
                .Concat(GetWeatherCodes(second, coordinate))
                .ToDictionary(pair => pair.Key, pair => pair.Value));

    private static IReadOnlyDictionary<DateOnly, int> GetWeatherCodes(
        IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>> source, GeoCoordinate coordinate)
        => source.GetValueOrDefault(coordinate, EmptyWeatherCodes);

    private static IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, WeatherCondition>> ToWeatherConditions(
        IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>> weatherCodesByCoordinate)
    {
        return weatherCodesByCoordinate.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyDictionary<DateOnly, WeatherCondition>)pair.Value.ToDictionary(
                dateAndCode => dateAndCode.Key,
                dateAndCode => ToWeatherCondition(dateAndCode.Value)));
    }

    // WMO天気コード → WeatherCondition(Open-Meteoの仕様に基づく対応表)
    private static WeatherCondition ToWeatherCondition(int weatherCode) => weatherCode switch
    {
        0 => WeatherCondition.Clear,
        1 or 2 => WeatherCondition.PartlyCloudy,
        3 => WeatherCondition.Cloudy,
        45 or 48 => WeatherCondition.Fog,
        51 or 53 or 55 or 56 or 57 or 61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => WeatherCondition.Rain,
        71 or 73 or 75 or 77 or 85 or 86 => WeatherCondition.Snow,
        95 or 96 or 99 => WeatherCondition.Thunderstorm,
        _ => throw new ArgumentOutOfRangeException(nameof(weatherCode), weatherCode, "未知の天気コードです。"),
    };
}
