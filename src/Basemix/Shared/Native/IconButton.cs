using System.Runtime.CompilerServices;

namespace Basemix.Shared.Native;

/// <summary>
/// Icon-only MaterialIcons button that standardizes glyph rendering, accessible description,
/// size, danger colour and disabled opacity. Uses an image source rather than button text so
/// screen readers do not also announce the raw MaterialIcons glyph codepoint.
/// </summary>
public class IconButton : Button
{
    public static readonly BindableProperty GlyphProperty = BindableProperty.Create(
        nameof(Glyph),
        typeof(string),
        typeof(IconButton),
        string.Empty,
        propertyChanged: OnGlyphChanged);

    public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
        nameof(Description),
        typeof(string),
        typeof(IconButton),
        string.Empty,
        propertyChanged: OnDescriptionChanged);

    public static readonly BindableProperty IsDangerProperty = BindableProperty.Create(
        nameof(IsDanger),
        typeof(bool),
        typeof(IconButton),
        false,
        propertyChanged: OnIsDangerChanged);

    public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(
        nameof(IconSize),
        typeof(double),
        typeof(IconButton),
        22d,
        propertyChanged: OnIconSizeChanged);

    private readonly FontImageSource fontSource;

    public IconButton()
    {
        this.fontSource = new FontImageSource
        {
            FontFamily = "MaterialIcons",
            Size = 22,
            Color = ThemeHelper.GetColor("PrimaryDark")
        };
        this.BackgroundColor = Colors.Transparent;
        this.Padding = new Thickness(4);
        this.MinimumWidthRequest = 40;
        this.MinimumHeightRequest = 40;
        this.FontSize = 22;
        this.ImageSource = this.fontSource;
        this.UpdateIconColor();
    }

    public string Glyph
    {
        get => (string)this.GetValue(GlyphProperty);
        set => this.SetValue(GlyphProperty, value);
    }

    public string Description
    {
        get => (string)this.GetValue(DescriptionProperty);
        set => this.SetValue(DescriptionProperty, value);
    }

    public bool IsDanger
    {
        get => (bool)this.GetValue(IsDangerProperty);
        set => this.SetValue(IsDangerProperty, value);
    }

    public double IconSize
    {
        get => (double)this.GetValue(IconSizeProperty);
        set => this.SetValue(IconSizeProperty, value);
    }

    protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == IsEnabledProperty.PropertyName)
        {
            this.Opacity = this.IsEnabled ? 1 : 0.4;
        }
        else if (propertyName == TextColorProperty.PropertyName)
        {
            this.UpdateIconColor();
        }
        else if (propertyName == FontSizeProperty.PropertyName)
        {
            this.fontSource.Size = this.FontSize;
        }
    }

    private static void OnGlyphChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var button = (IconButton)bindable;
        button.fontSource.Glyph = newValue as string ?? string.Empty;
    }

    private static void OnDescriptionChanged(BindableObject bindable, object oldValue, object newValue) =>
        SemanticProperties.SetDescription((IconButton)bindable, newValue as string ?? string.Empty);

    private static void OnIsDangerChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((IconButton)bindable).UpdateIconColor();

    private static void OnIconSizeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var button = (IconButton)bindable;
        button.fontSource.Size = newValue is double size ? size : 22;
    }

    private void UpdateIconColor() =>
        this.fontSource.Color = this.IsSet(TextColorProperty) && this.TextColor is { } textColor
            ? textColor
            : ThemeHelper.GetColor(this.IsDanger ? "Danger" : "PrimaryDark");
}
