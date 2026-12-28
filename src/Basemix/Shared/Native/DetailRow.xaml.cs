namespace Basemix.Shared.Native;

/// <summary>
/// Two-column caption/value row with a consistent caption column width, optional value colour,
/// wrapping, visibility (via <see cref="VisualElement.IsVisible"/>) and tap handling.
/// </summary>
public partial class DetailRow : ContentView
{
    public static readonly BindableProperty CaptionProperty = BindableProperty.Create(
        nameof(Caption),
        typeof(string),
        typeof(DetailRow),
        string.Empty,
        propertyChanged: OnPropertyChangedStatic);

    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value),
        typeof(string),
        typeof(DetailRow),
        string.Empty,
        propertyChanged: OnPropertyChangedStatic);

    public static readonly BindableProperty CaptionWidthProperty = BindableProperty.Create(
        nameof(CaptionWidth),
        typeof(double),
        typeof(DetailRow),
        110d,
        propertyChanged: OnPropertyChangedStatic);

    public static readonly BindableProperty ValueColorProperty = BindableProperty.Create(
        nameof(ValueColor),
        typeof(Color),
        typeof(DetailRow),
        null,
        propertyChanged: OnPropertyChangedStatic);

    public static readonly BindableProperty WrapProperty = BindableProperty.Create(
        nameof(Wrap),
        typeof(bool),
        typeof(DetailRow),
        false,
        propertyChanged: OnPropertyChangedStatic);

    public static readonly BindableProperty IsValueTappableProperty = BindableProperty.Create(
        nameof(IsValueTappable),
        typeof(bool),
        typeof(DetailRow),
        false,
        propertyChanged: OnPropertyChangedStatic);

    private bool tapAttached;

    public DetailRow()
    {
        this.InitializeComponent();
        this.CaptionLabel.Text = this.Caption;
        this.ValueLabel.Text = this.Value;
        this.ApplyCaptionWidth();
        this.ApplyValueColor();
        this.ApplyWrap();
        this.ApplyTappable();
    }

    public event EventHandler<TappedEventArgs>? ValueTapped;

    public string Caption
    {
        get => (string)this.GetValue(CaptionProperty);
        set => this.SetValue(CaptionProperty, value);
    }

    public string Value
    {
        get => (string)this.GetValue(ValueProperty);
        set => this.SetValue(ValueProperty, value);
    }

    public double CaptionWidth
    {
        get => (double)this.GetValue(CaptionWidthProperty);
        set => this.SetValue(CaptionWidthProperty, value);
    }

    public Color? ValueColor
    {
        get => (Color?)this.GetValue(ValueColorProperty);
        set => this.SetValue(ValueColorProperty, value);
    }

    public bool Wrap
    {
        get => (bool)this.GetValue(WrapProperty);
        set => this.SetValue(WrapProperty, value);
    }

    public bool IsValueTappable
    {
        get => (bool)this.GetValue(IsValueTappableProperty);
        set => this.SetValue(IsValueTappableProperty, value);
    }

    private static void OnPropertyChangedStatic(BindableObject bindable, object oldValue, object newValue) =>
        ((DetailRow)bindable).ApplyAll();

    private void ApplyAll()
    {
        this.CaptionLabel.Text = this.Caption;
        this.ValueLabel.Text = this.Value;
        this.ApplyCaptionWidth();
        this.ApplyValueColor();
        this.ApplyWrap();
        this.ApplyTappable();
    }

    private void ApplyCaptionWidth()
    {
        var width = this.CaptionWidth > 0 ? this.CaptionWidth : 110;
        this.CaptionColumn.Width = new GridLength(width);
    }

    private void ApplyValueColor()
    {
        if (this.ValueColor is { } color)
        {
            this.ValueLabel.TextColor = color;
        }
        else
        {
            this.ValueLabel.SetDynamicResource(Label.TextColorProperty, "TextPrimary");
        }
    }

    private void ApplyWrap()
    {
        this.ValueLabel.LineBreakMode = this.Wrap ? LineBreakMode.WordWrap : LineBreakMode.NoWrap;
        var options = this.Wrap ? LayoutOptions.Start : LayoutOptions.Center;
        this.CaptionLabel.VerticalOptions = options;
        this.ValueLabel.VerticalOptions = options;
    }

    private void ApplyTappable()
    {
        if (this.IsValueTappable && !this.tapAttached)
        {
            var recognizer = new TapGestureRecognizer();
            recognizer.Tapped += this.OnValueTapped;
            this.ValueLabel.GestureRecognizers.Add(recognizer);
            SemanticProperties.SetHint(this.ValueLabel, string.IsNullOrWhiteSpace(this.Caption)
                ? "Double tap to open"
                : $"Double tap to open {this.Caption.ToLowerInvariant()}");
            this.tapAttached = true;
        }
        else if (!this.IsValueTappable && this.tapAttached)
        {
            this.ValueLabel.GestureRecognizers.Clear();
            SemanticProperties.SetHint(this.ValueLabel, null);
            this.tapAttached = false;
        }
    }

    private void OnValueTapped(object? sender, TappedEventArgs e) => this.ValueTapped?.Invoke(this, e);
}
