namespace Basemix.Shared.Native;

public partial class EmptyStateView : ContentView
{
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(EmptyStateView), string.Empty, propertyChanged: OnContentChanged);

    public static readonly BindableProperty MessageProperty = BindableProperty.Create(
        nameof(Message), typeof(string), typeof(EmptyStateView), string.Empty, propertyChanged: OnContentChanged);

    public static readonly BindableProperty ActionTextProperty = BindableProperty.Create(
        nameof(ActionText), typeof(string), typeof(EmptyStateView), string.Empty, propertyChanged: OnContentChanged);

    public EmptyStateView()
    {
        this.InitializeComponent();
        this.ApplyContent();
    }

    public event EventHandler? ActionClicked;

    public string Title
    {
        get => (string)this.GetValue(TitleProperty);
        set => this.SetValue(TitleProperty, value);
    }

    public string Message
    {
        get => (string)this.GetValue(MessageProperty);
        set => this.SetValue(MessageProperty, value);
    }

    public string ActionText
    {
        get => (string)this.GetValue(ActionTextProperty);
        set => this.SetValue(ActionTextProperty, value);
    }

    private static void OnContentChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((EmptyStateView)bindable).ApplyContent();

    private void ApplyContent()
    {
        this.TitleLabel.Text = this.Title;
        this.MessageLabel.Text = this.Message;
        this.ActionButton.Text = this.ActionText;
        this.ActionButton.IsVisible = !string.IsNullOrWhiteSpace(this.ActionText);
    }

    private void OnActionClicked(object? sender, EventArgs e) => this.ActionClicked?.Invoke(this, EventArgs.Empty);
}
