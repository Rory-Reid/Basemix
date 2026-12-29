using Basemix.Shared;
using MauiLabel = Microsoft.Maui.Controls.Label;

namespace Basemix.Shared.Native;

/// <summary>
/// Form field wrapper that renders a consistent <c>FormLabel</c> caption above its child control.
/// Usage: <c>&lt;native:FormField Label="Name"&gt;&lt;Entry ... /&gt;&lt;/native:FormField&gt;</c>.
/// The caption is propagated as the accessible description of leaf input controls only; layout
/// containers and buttons are left untouched so their children remain visible to accessibility.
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

    protected override void OnChildAdded(Element child)
    {
        base.OnChildAdded(child);
        this.ApplySemantics(child);
    }

    private static void OnLabelChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((FormField)bindable).ApplyLabel();

    private void ApplyLabel()
    {
        this.header.Text = this.Label;
        this.header.IsVisible = !string.IsNullOrWhiteSpace(this.Label);
        foreach (var child in this.Children)
        {
            this.ApplySemantics(child as Element);
        }
    }

    private void ApplySemantics(Element? child)
    {
        if (child == null || ReferenceEquals(child, this.header) || string.IsNullOrWhiteSpace(this.Label))
        {
            return;
        }

        if (child is NullableDateField dateField)
        {
            dateField.Description = this.Label;
            return;
        }

        if (child is Entry or Editor or Picker or DatePicker or Switch or SearchBar)
        {
            SemanticProperties.SetDescription(child, this.Label);
            return;
        }

        if (child is Layout layout)
        {
            foreach (var grandChild in layout.Children)
            {
                this.ApplySemantics(grandChild as Element);
            }
        }
        else if (child is ContentView { Content: { } content })
        {
            this.ApplySemantics(content as Element);
        }
        else if (child is Border { Content: { } borderContent })
        {
            this.ApplySemantics(borderContent as Element);
        }
    }
}
