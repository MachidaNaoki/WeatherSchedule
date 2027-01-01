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
        IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> datesByCoordinate, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var boundaryDate = today.AddDays(-ArchiveThresholdDaysAgo);
        var maxForecastDate = today.AddDays(MaxForecastDaysAhead);

        var clippedDatesByCoordinate = ClipToForecastLimit(datesByCoordinate, maxForecastDate);
        var forecastDatesByCoordinate = ExtractForecastDates(clippedDatesByCoordinate, boundaryDate);
        var archiveDatesByCoordinate = ExtractArchiveDates(clippedDatesByCoordinate, forecastDatesByCoordinate);
        var forecastRangeByCoordinate = ToDateRanges(forecastDatesByCoordinate);
        var archiveRangeByCoordinate = ToDateRanges(archiveDatesByCoordinate);

        var archiveResult = await FetchByRangesAsync(archiveRangeByCoordinate, archiveApi.GetDailyForecastAsync, cancellationToken);
        var forecastResult = await FetchByRangesAsync(forecastRangeByCoordinate, forecastApi.GetDailyForecastAsync, cancellationToken);

        var weatherCodesByCoordinate = clippedDatesByCoordinate.Keys
            .Select(coordinate => (coordinate, WeatherCodes: ResolveWeatherCodes(
                archiveDatesByCoordinate[coordinate], archiveResult.GetValueOrDefault(coordinate, EmptyWeatherCodes),
                forecastDatesByCoordinate[coordinate], forecastResult.GetValueOrDefault(coordinate, EmptyWeatherCodes))))
            .Where(pair => pair.WeatherCodes.Count > 0)
            .ToDictionary(pair => pair.coordinate, pair => pair.WeatherCodes);

        return ToWeatherConditions(weatherCodesByCoordinate);
    }

    // Open-Meteoの呼び出しは複数座標をまとめて受け取る形のため、1座標のセットで呼んで結果から取り出す
    public async Task<IReadOnlyDictionary<DateOnly, WeatherCondition>> GetDailyForecastAsync(
        GeoCoordinate coordinate, IReadOnlySet<DateOnly> dates, CancellationToken cancellationToken = default)
    {
        var weathersByCoordinate = await GetDailyForecastAsync(
            new Dictionary<GeoCoordinate, IReadOnlySet<DateOnly>> { [coordinate] = dates }, cancellationToken);
        return weathersByCoordinate.GetValueOrDefault(coordinate, EmptyWeatherConditions);
    }

    private static readonly IReadOnlyDictionary<DateOnly, WeatherCondition> EmptyWeatherConditions = new Dictionary<DateOnly, WeatherCondition>();

    private static readonly IReadOnlyDictionary<DateOnly, int> EmptyWeatherCodes = new Dictionary<DateOnly, int>();

    // archiveDates/forecastDatesは排他的に振り分けられているため、
    // 「その日付集合に属する分だけAPI結果から取り出して連結する」だけで良く、キー重複の解決は不要
    private static IReadOnlyDictionary<DateOnly, int> ResolveWeatherCodes(
        IReadOnlySet<DateOnly> archiveDates, IReadOnlyDictionary<DateOnly, int> archiveWeatherCodes,
        IReadOnlySet<DateOnly> forecastDates, IReadOnlyDictionary<DateOnly, int> forecastWeatherCodes)
    {
        var fromArchive = archiveDates.Where(archiveWeatherCodes.ContainsKey).ToDictionary(date => date, date => archiveWeatherCodes[date]);
        var fromForecast = forecastDates.Where(forecastWeatherCodes.ContainsKey).ToDictionary(date => date, date => forecastWeatherCodes[date]);
        return fromArchive.Concat(fromForecast).ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    private static async Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>> FetchByRangesAsync(
        IReadOnlyDictionary<GeoCoordinate, (DateOnly Min, DateOnly Max)?> rangeByCoordinate,
        Func<IReadOnlySet<GeoCoordinate>, DateOnly, DateOnly, CancellationToken, Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>>> fetchAsync,
        CancellationToken cancellationToken)
    {
        var weatherCodesByCoordinate = new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>();

        // 取得先のキャッシュが1つのDbContextを共有しており、DbContextは同時に使えないため、並行にせず1件ずつ取得する
        foreach (var (coordinate, range) in rangeByCoordinate)
        {
            if (range is not { } dateRange)
            {
                continue;
            }

            var result = await fetchAsync(new HashSet<GeoCoordinate> { coordinate }, dateRange.Min, dateRange.Max, cancellationToken);
            weatherCodesByCoordinate[coordinate] = result.GetValueOrDefault(coordinate, EmptyWeatherCodes);
        }

        return weatherCodesByCoordinate;
    }

    private static IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> ClipToForecastLimit(
        IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> datesByCoordinate, DateOnly maxForecastDate)
        => datesByCoordinate.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlySet<DateOnly>)pair.Value.Where(date => date <= maxForecastDate).ToHashSet());

    private static IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> ExtractForecastDates(
        IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> clippedDatesByCoordinate, DateOnly boundaryDate)
        => clippedDatesByCoordinate.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlySet<DateOnly>)pair.Value.Where(date => date >= boundaryDate).ToHashSet());

    private static IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> ExtractArchiveDates(
        IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> clippedDatesByCoordinate,
        IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> forecastDatesByCoordinate)
        => clippedDatesByCoordinate.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlySet<DateOnly>)pair.Value.Except(forecastDatesByCoordinate[pair.Key]).ToHashSet());

    private static IReadOnlyDictionary<GeoCoordinate, (DateOnly Min, DateOnly Max)?> ToDateRanges(
        IReadOnlyDictionary<GeoCoordinate, IReadOnlySet<DateOnly>> datesByCoordinate)
        => datesByCoordinate.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Count > 0 ? ((DateOnly Min, DateOnly Max)?)(pair.Value.Min(), pair.Value.Max()) : null);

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
