using System.Text.Json;
using Domain;

namespace Infrastructure;

public sealed class OpenMeteoWeatherApiClient(HttpClient forecastHttpClient, HttpClient archiveHttpClient)
    : IOpenMeteoForecastWeatherApi, IOpenMeteoArchiveWeatherApi
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    async Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>> IOpenMeteoForecastWeatherApi.GetDailyForecastAsync(
        IReadOnlySet<GeoCoordinate> coordinates, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
        => await CallAsync(forecastHttpClient, "v1/forecast", coordinates, startDate, endDate, cancellationToken);

    async Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>> IOpenMeteoArchiveWeatherApi.GetDailyForecastAsync(
        IReadOnlySet<GeoCoordinate> coordinates, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
        => await CallAsync(archiveHttpClient, "v1/archive", coordinates, startDate, endDate, cancellationToken);

    private static async Task<IReadOnlyDictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>> CallAsync(
        HttpClient httpClient, string path, IReadOnlySet<GeoCoordinate> coordinates, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        if (coordinates.Count == 0)
        {
            return new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>();
        }

        var coordinateList = coordinates.ToList();
        var latitudes = string.Join(",", coordinateList.Select(c => c.Latitude.Value));
        var longitudes = string.Join(",", coordinateList.Select(c => c.Longitude.Value));
        var url = $"{path}?latitude={latitudes}&longitude={longitudes}&daily=weathercode&timezone=Asia%2FTokyo&start_date={startDate:yyyy-MM-dd}&end_date={endDate:yyyy-MM-dd}";
        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var forecasts = ParseForecastResponses(body);

        var result = new Dictionary<GeoCoordinate, IReadOnlyDictionary<DateOnly, int>>();
        for (var i = 0; i < coordinateList.Count; i++)
        {
            result[coordinateList[i]] = ToWeatherCodesByDate(forecasts[i].Daily);
        }

        return result;
    }

    private static List<OpenMeteoForecastResponse> ParseForecastResponses(string body)
    {
        using var document = JsonDocument.Parse(body);
        if (document.RootElement.ValueKind == JsonValueKind.Array)
        {
            return JsonSerializer.Deserialize<List<OpenMeteoForecastResponse>>(body, JsonOptions)!;
        }

        return new List<OpenMeteoForecastResponse> { JsonSerializer.Deserialize<OpenMeteoForecastResponse>(body, JsonOptions)! };
    }

    private static Dictionary<DateOnly, int> ToWeatherCodesByDate(OpenMeteoDailyResponse daily)
    {
        var result = new Dictionary<DateOnly, int>();
        for (var i = 0; i < daily.Time.Count; i++)
        {
            result[DateOnly.Parse(daily.Time[i])] = daily.Weathercode[i];
        }

        return result;
    }

    private sealed record OpenMeteoForecastResponse(OpenMeteoDailyResponse Daily);

    private sealed record OpenMeteoDailyResponse(List<string> Time, List<int> Weathercode);
}
