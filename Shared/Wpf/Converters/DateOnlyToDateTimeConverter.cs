using System.Globalization;
using System.Windows.Data;

namespace Wpf.Converters;

public sealed class DateOnlyToDateTimeConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is DateOnly dateOnly ? dateOnly.ToDateTime(TimeOnly.MinValue) : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is DateTime dateTime ? DateOnly.FromDateTime(dateTime) : null;
    }
}
