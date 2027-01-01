using System.Collections;
using System.ComponentModel;
using Application;
using Domain;

namespace Presentation;

public sealed class LocationWeathers(IScopeFactory<IGetLocationWeatherUseCase> getLocationWeatherUseCaseScopeFactory) :IReadOnlyDictionary<DateOnly, WeatherCondition>, INotifyPropertyChanged
{
    private IReadOnlyDictionary<DateOnly, WeatherCondition> weathersByDate = new Dictionary<DateOnly, WeatherCondition>();

    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task RefreshAsync(LocationName location, IReadOnlySet<DateOnly> dates, CancellationToken cancellationToken = default)
    {
        Clear();

        await using (var scope = getLocationWeatherUseCaseScopeFactory.Create())
        {
            weathersByDate = await scope.Instance.ExecuteAsync(location, dates, cancellationToken);
        }


        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }

    public void Clear()
    {
        weathersByDate = new Dictionary<DateOnly, WeatherCondition>();
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }

    public WeatherCondition this[DateOnly key] => weathersByDate[key];

    public IEnumerable<DateOnly> Keys => weathersByDate.Keys;

    public IEnumerable<WeatherCondition> Values => weathersByDate.Values;

    public int Count => weathersByDate.Count;

    public bool ContainsKey(DateOnly key) => weathersByDate.ContainsKey(key);

    public bool TryGetValue(DateOnly key, out WeatherCondition value) => weathersByDate.TryGetValue(key, out value);

    public IEnumerator<KeyValuePair<DateOnly, WeatherCondition>> GetEnumerator() => weathersByDate.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
