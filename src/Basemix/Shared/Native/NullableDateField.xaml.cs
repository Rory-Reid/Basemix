using Basemix.Shared;

namespace Basemix.Shared.Native;

public partial class NullableDateField : ContentView
{
    public static readonly BindableProperty DateProperty = BindableProperty.Create(
        nameof(Date),
        typeof(DateOnly?),
        typeof(NullableDateField),
        default(DateOnly?),
        BindingMode.TwoWay,
        propertyChanged: OnDatePropertyChanged);

    private bool syncing;
    private DateTime? pickerValueAtFocus;

    public NullableDateField()
    {
        this.InitializeComponent();
        this.Picker.Format = DateDisplay.Format;
        this.Picker.Date = DateTime.Today;
        this.UpdatePresentation(null);
    }

    public DateOnly? Date
    {
        get => (DateOnly?)this.GetValue(DateProperty);
        set => this.SetValue(DateProperty, value);
    }

    private static void OnDatePropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var field = (NullableDateField)bindable;
        if (field.syncing)
        {
            return;
        }

        field.syncing = true;
        var date = newValue as DateOnly?;
        field.Picker.Date = date?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        field.UpdatePresentation(date);
        field.syncing = false;
    }

    private void OnDateSelected(object? sender, DateChangedEventArgs e)
    {
        if (this.syncing)
        {
            return;
        }

        this.syncing = true;
        var date = e.NewDate is { } value ? DateOnly.FromDateTime(value) : (DateOnly?)null;
        this.Date = date;
        this.UpdatePresentation(date);
        this.syncing = false;
    }

    private void OnPickerFocused(object? sender, FocusEventArgs e)
    {
        this.pickerValueAtFocus = this.Picker.Date;
    }

    private void OnPickerUnfocused(object? sender, FocusEventArgs e)
    {
        // Only commit a date if the user actually changed the picker value; dismissing
        // without choosing must leave an unset field unset.
        if (this.Date == null && this.Picker.Date is { } chosen && chosen != this.pickerValueAtFocus)
        {
            this.syncing = true;
            var date = DateOnly.FromDateTime(chosen);
            this.Date = date;
            this.UpdatePresentation(date);
            this.syncing = false;
        }
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        this.syncing = true;
        this.Date = null;
        this.Picker.Date = DateTime.Today;
        this.UpdatePresentation(null);
        this.syncing = false;
    }

    private void UpdatePresentation(DateOnly? date)
    {
        this.ValueLabel.Text = DateDisplay.FormatOrFallback(date, "Select date");
        this.ValueLabel.SetDynamicResource(Label.TextColorProperty, date != null ? "TextPrimary" : "TextSecondary");
        this.ClearButton.IsVisible = date != null;
    }
}
