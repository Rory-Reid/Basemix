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
