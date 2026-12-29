namespace Basemix.Shared.Native;

public partial class SearchField : ContentView
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(SearchField),
        default(string),
        BindingMode.TwoWay,
        propertyChanged: OnTextPropertyChanged);

    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
        nameof(Placeholder),
        typeof(string),
        typeof(SearchField),
        "Search",
        propertyChanged: OnPlaceholderPropertyChanged);

    private CancellationTokenSource? debounce;
    private bool syncing;
    private bool suppressDebounce;

    public SearchField()
    {
        this.InitializeComponent();
        SemanticProperties.SetDescription(this.Entry, this.Placeholder ?? "Search");
        this.Entry.TextChanged += this.OnEntryTextChanged;
        this.Unloaded += (_, _) => this.CancelDebounce();
    }

    public event EventHandler? SearchRequested;

    public string? Text
    {
        get => (string?)this.GetValue(TextProperty);
        set => this.SetValue(TextProperty, value);
    }

    public string? Placeholder
    {
        get => (string?)this.GetValue(PlaceholderProperty);
        set => this.SetValue(PlaceholderProperty, value);
    }

    private static void OnTextPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var field = (SearchField)bindable;
        if (field.syncing)
        {
            return;
        }

        var text = newValue as string ?? string.Empty;
        field.syncing = true;
        if (field.Entry.Text != text)
        {
            field.Entry.Text = text;
        }

        field.ClearButton.IsVisible = !string.IsNullOrEmpty(text);
        field.syncing = false;
    }

    private static void OnPlaceholderPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var field = (SearchField)bindable;
        var placeholder = newValue as string ?? "Search";
        field.Entry.Placeholder = placeholder;
        SemanticProperties.SetDescription(field.Entry, placeholder);
    }

    private void OnEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (this.syncing)
        {
            return;
        }

        this.syncing = true;
        this.Text = e.NewTextValue ?? string.Empty;
        this.ClearButton.IsVisible = !string.IsNullOrEmpty(e.NewTextValue);
        this.syncing = false;

        if (!this.suppressDebounce)
        {
            this.DebounceSearch();
        }
    }

    private async void DebounceSearch()
    {
        this.CancelDebounce();
        this.debounce = new CancellationTokenSource();
        var token = this.debounce.Token;
        try
        {
            await Task.Delay(250, token);
            if (!token.IsCancellationRequested)
            {
                this.SearchRequested?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void OnEntryCompleted(object? sender, EventArgs e)
    {
        this.CancelDebounce();
        this.SearchRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        this.CancelDebounce();
        this.suppressDebounce = true;
        this.Entry.Text = string.Empty;
        this.suppressDebounce = false;
        this.SearchRequested?.Invoke(this, EventArgs.Empty);
    }

    private void CancelDebounce()
    {
        this.debounce?.Cancel();
        this.debounce?.Dispose();
        this.debounce = null;
    }
}
