using System.Text.Json;
using Domain;

namespace Infrastructure;

public static class WeatherWarningConditionsExtendedPropertyMapper
{
    public static string? ToJson(WeatherWarningConditions warningConditions)
    {
        if (warningConditions.Conditions.Count == 0)
        {
            return null;
        }

        var raw = warningConditions.Conditions.ToDictionary(
            pair => pair.Key.Value,
            pair => pair.Value.Value.Select(ToStoredValue).ToArray());
        return JsonSerializer.Serialize(raw);
    }

    public static WeatherWarningConditions FromJson(string? json)
    {
        if (json is null)
        {
            return new WeatherWarningConditions(new Dictionary<DayOffset, WarningConditionSet>());
        }

        var raw = JsonSerializer.Deserialize<Dictionary<int, string[]>>(json)!;
        var conditions = raw.ToDictionary(
            pair => new DayOffset(pair.Key),
            pair => new WarningConditionSet(pair.Value.Select(ToWeatherCondition)));
        return new WeatherWarningConditions(conditions);
    }

    private static readonly Dictionary<WeatherCondition, string> StoredValuesByWeather = [];
    private static readonly Dictionary<string, WeatherCondition> WeathersByStoredValue = [];

    // 保存する文字列はenumの順序・名前と切り離した固定値にする(enumを変えても保存済みのデータが別の天候として読まれないように)。
    // 対応はこのswitch式1か所にだけ書き、双方向のDictionaryを作る。switch式はCS8509で網羅が強制され、
    // 文字列が重なるとAddが例外を投げるため、双方向とも網羅と一意性が保証される。
    static WeatherWarningConditionsExtendedPropertyMapper()
    {
        foreach (var weather in Enum.GetValues<WeatherCondition>())
        {
            var storedValue = weather switch
            {
                WeatherCondition.Clear => "clear",
                WeatherCondition.PartlyCloudy => "partlyCloudy",
                WeatherCondition.Cloudy => "cloudy",
                WeatherCondition.Fog => "fog",
                WeatherCondition.Rain => "rain",
                WeatherCondition.Snow => "snow",
                WeatherCondition.Thunderstorm => "thunderstorm",
            };
            StoredValuesByWeather.Add(weather, storedValue);
            WeathersByStoredValue.Add(storedValue, weather);
        }
    }

    private static string ToStoredValue(WeatherCondition weather) => StoredValuesByWeather[weather];

    private static WeatherCondition ToWeatherCondition(string storedValue) =>
        WeathersByStoredValue.TryGetValue(storedValue, out var weather)
            ? weather
            : throw new ArgumentOutOfRangeException(nameof(storedValue), storedValue, "未知の天候の文字列です。");
}
