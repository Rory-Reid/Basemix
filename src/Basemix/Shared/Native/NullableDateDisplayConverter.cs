using System.Globalization;
using Basemix.Shared;

namespace Basemix.Shared.Native;

public class NullableDateDisplayConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is DateOnly date ? DateDisplay.FormatDate(date) : "No date";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
