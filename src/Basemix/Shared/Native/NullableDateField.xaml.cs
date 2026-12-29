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

    public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
        nameof(Description),
        typeof(string),
        typeof(NullableDateField),
        "Date",
        propertyChanged: OnDescriptionPropertyChanged);

    private bool syncing;
    private bool pickerOpened;
#if MACCATALYST
    private MacCatalystDatePopover? datePopover;
#endif

    public NullableDateField()
    {
        this.InitializeComponent();
#if MACCATALYST
        // The stock compact picker is hidden and made non-interactive; taps on the whole field
        // open MacCatalystDatePopover instead.
        this.Picker.InputTransparent = true;
        this.Unloaded += (_, _) => this.datePopover?.Dismiss();
#endif
        this.Picker.Format = DateDisplay.Format;
        this.Picker.Date = DateTime.Today;
        this.UpdateDescription();
        this.UpdatePresentation(null);
    }

    public DateOnly? Date
    {
        get => (DateOnly?)this.GetValue(DateProperty);
        set => this.SetValue(DateProperty, value);
    }

    public string Description
    {
        get => (string)this.GetValue(DescriptionProperty);
        set => this.SetValue(DescriptionProperty, value);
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

    private static void OnDescriptionPropertyChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((NullableDateField)bindable).UpdateDescription();

    private void UpdateDescription()
    {
        var description = string.IsNullOrWhiteSpace(this.Description) ? "Date" : this.Description;
        SemanticProperties.SetDescription(this.Picker, description);
        SemanticProperties.SetDescription(this.ClearButton, $"Clear {description.ToLowerInvariant()}");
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

    private void OnPickerAreaTapped(object? sender, TappedEventArgs e)
    {
#if MACCATALYST
        if (this.Picker.Handler?.PlatformView is not UIKit.UIView platformView)
        {
            return;
        }

        this.datePopover ??= new MacCatalystDatePopover();
        var initialDate = this.Date ?? DateOnly.FromDateTime(DateTime.Today);
        this.datePopover.Show(
            platformView,
            initialDate,
            date => this.SetDateFromInteraction(date),
            () =>
            {
                // Closing the calendar without changing an unset field means "today".
                if (this.Date == null)
                {
                    this.SetDateFromInteraction(initialDate);
                }
            });
#endif
    }

    private void SetDateFromInteraction(DateOnly date)
    {
        this.syncing = true;
        this.Date = date;
        this.Picker.Date = date.ToDateTime(TimeOnly.MinValue);
        this.UpdatePresentation(date);
        this.syncing = false;
    }

    private void OnPickerFocused(object? sender, FocusEventArgs e)
    {
        this.pickerOpened = true;
    }

    private void OnPickerUnfocused(object? sender, FocusEventArgs e)
    {
        // Native pickers seed an unset field with today's date. Closing the picker commits the
        // displayed date even when the user did not move the wheel, so opening an empty field and
        // pressing Done immediately produces today. Clear is the explicit way back to unknown.
        if (this.pickerOpened && this.Date == null && this.Picker.Date is { } chosen)
        {
            this.syncing = true;
            var date = DateOnly.FromDateTime(chosen);
            this.Date = date;
            this.UpdatePresentation(date);
            this.syncing = false;
        }

        this.pickerOpened = false;
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        this.syncing = true;
        this.Date = null;
        this.Picker.Date = DateTime.Today;
        this.pickerOpened = false;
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
