using System.Globalization;
using System.Windows.Data;
using Domain;

namespace Wpf.Converters;

public sealed class DayOffsetToLabelConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DayOffset dayOffset)
        {
            return null;
        }

        var offset = dayOffset.Value;
        return offset switch
        {
            0 => "開始日",
            -1 => "前日",
            1 => "翌日",
            < 0 => $"{-offset}日前",
            > 0 => $"{offset}日後",
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
