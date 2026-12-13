namespace Infrastructure;

public sealed class OpenMeteoWeatherCacheRecord
{
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public DateOnly Date { get; set; }
    public int WeatherCode { get; set; }
    public DateTime FetchedAt { get; set; }
    public bool IsPermanent { get; set; }
}
