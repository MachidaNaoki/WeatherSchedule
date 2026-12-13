using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Wpf.Converters;

public sealed class DoubleToGridLengthConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is double width ? new GridLength(width) : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is GridLength gridLength ? gridLength.Value : null;
    }
}
