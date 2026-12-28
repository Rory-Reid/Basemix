using MauiLabel = Microsoft.Maui.Controls.Label;

namespace Basemix.Shared.Native;

/// <summary>
/// Form field wrapper that renders a consistent <c>FormLabel</c> caption above its child control.
/// Usage: <c>&lt;native:FormField Label="Name"&gt;&lt;Entry ... /&gt;&lt;/native:FormField&gt;</c>.
/// </summary>
[ContentProperty(nameof(Children))]
public class FormField : VerticalStackLayout
{
    public static readonly BindableProperty LabelProperty = BindableProperty.Create(
        nameof(Label),
        typeof(string),
        typeof(FormField),
        string.Empty,
        propertyChanged: OnLabelChanged);

    private readonly MauiLabel header;

    public FormField()
    {
        this.Spacing = 4;
        this.header = new MauiLabel
        {
            FontSize = 13
        };
        this.header.SetDynamicResource(MauiLabel.TextColorProperty, "TextSecondary");
        this.Children.Add(this.header);
        this.ApplyLabel();
    }

    public string Label
    {
        get => (string)this.GetValue(LabelProperty);
        set => this.SetValue(LabelProperty, value);
    }

    private static void OnLabelChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((FormField)bindable).ApplyLabel();

    private void ApplyLabel()
    {
        this.header.Text = this.Label;
        this.header.IsVisible = !string.IsNullOrWhiteSpace(this.Label);
    }
}
