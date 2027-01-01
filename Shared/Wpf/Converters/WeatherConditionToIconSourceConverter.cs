using System.Globalization;
using System.Windows.Data;
using Domain;

namespace Wpf.Converters;

public sealed class WeatherConditionToIconSourceConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is WeatherCondition condition ? $"pack://application:,,,/Wpf;component/Assets/Weather/{ToIconFileName(condition)}" : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    // ファイル名はenumの名前と切り離して1つずつ指定する(enumの名前を変えてもアイコンが外れないように)。
    private static string ToIconFileName(WeatherCondition condition) => condition switch
    {
        WeatherCondition.Clear => "Clear.svg",
        WeatherCondition.PartlyCloudy => "PartlyCloudy.svg",
        WeatherCondition.Cloudy => "Cloudy.svg",
        WeatherCondition.Fog => "Fog.svg",
        WeatherCondition.Rain => "Rain.svg",
        WeatherCondition.Snow => "Snow.svg",
        WeatherCondition.Thunderstorm => "Thunderstorm.svg",
    };
}
