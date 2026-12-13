using System.Globalization;
using System.Windows.Data;

namespace Wpf.Converters;

public sealed class DateOnlyToShortLabelConverter : IValueConverter
{
    private static readonly CultureInfo JapaneseCulture = new("ja-JP");

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is DateOnly date ? date.ToString("M/d(ddd)", JapaneseCulture) : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
