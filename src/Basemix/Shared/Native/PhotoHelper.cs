using System.Globalization;
using Basemix.Lib.Media;

namespace Basemix.Shared.Native;

public static class PhotoHelper
{
    public static ImageSource? ToImageSource(RatPhoto? photo)
    {
        if (photo == null)
        {
            return null;
        }

        var bytes = photo.Data;
        return ImageSource.FromStream(() => new MemoryStream(bytes));
    }
}

/// <summary>
/// Small platform bridge that turns a view-model <see cref="RatPhoto"/> into a MAUI image source.
/// </summary>
public class PhotoToImageSourceConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        PhotoHelper.ToImageSource(value as RatPhoto);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
