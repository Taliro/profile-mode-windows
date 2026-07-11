using System.Globalization;
using System.Windows.Data;

namespace profile_mode_windows.Presentation.Converters;

public sealed class EmptyStringDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        string.IsNullOrWhiteSpace(value as string) ? parameter?.ToString() ?? "Non défini" : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value;
}