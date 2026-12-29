namespace Basemix.Shared.Native;

/// <summary>
/// Reads application colours from the shared resource dictionary so shared controls and
/// navigation helpers do not hardcode palette values.
/// </summary>
public static class ThemeHelper
{
    public static Color GetColor(string resourceKey, Color? fallback = null)
    {
        if (Application.Current?.Resources.TryGetValue(resourceKey, out var value) == true &&
            value is Color color)
        {
            return color;
        }

        return fallback ?? Colors.Transparent;
    }

    public static void ApplyColor(Element target, BindableProperty property, string resourceKey) =>
        target.SetDynamicResource(property, resourceKey);
}
