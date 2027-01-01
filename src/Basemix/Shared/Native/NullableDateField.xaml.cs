using Basemix.Shared;
#if IOS
using IosDatePicker = Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.DatePicker;
using IosUpdateMode = Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.UpdateMode;
#endif

namespace Basemix.Shared.Native;

public partial class NullableDateField : ContentView
{
    public static readonly BindableProperty DateProperty = BindableProperty.Create(
        nameof(Date),
        typeof(DateOnly?),
        typeof(NullableDateField),
        default(DateOnly?),
        BindingMode.TwoWay,
        propertyChanged: (bindable, _, _) => ((NullableDateField)bindable).UpdateDate());

    public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
        nameof(Description),
        typeof(string),
        typeof(NullableDateField),
        "Date",
        propertyChanged: (bindable, _, _) => ((NullableDateField)bindable).UpdateDescription());

#if MACCATALYST
    private readonly MacCatalystDatePopover datePopover = new();
#else
    private bool updatingPicker;
#endif

    public NullableDateField()
    {
        this.InitializeComponent();
        this.Picker.Format = DateDisplay.Format;
#if !MACCATALYST
        this.Picker.DateSelected += this.OnDateSelected;
#endif
#if IOS
        IosDatePicker.SetUpdateMode(this.Picker, IosUpdateMode.WhenFinished);
        // Reapply the bound date when reopening after a wheel change that was dismissed without Done.
        this.Picker.Opened += (_, _) => this.Picker.Handler?.UpdateValue(nameof(DatePicker.Date));
#endif
        this.Unloaded += (_, _) => this.ClosePicker();
        this.BindingContextChanged += (_, _) => this.ClosePicker();
        this.UpdateDate();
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

    private void UpdateDate()
    {
#if MACCATALYST
        this.ClosePicker();
        this.ValueLabel.Text = DateDisplay.FormatOrFallback(this.Date, "Select date");
        this.ValueLabel.SetDynamicResource(Label.TextColorProperty, this.Date.HasValue ? "TextPrimary" : "TextSecondary");
#else
        // DateSelected also fires when application code changes Date.
        this.updatingPicker = true;
        try
        {
            this.Picker.Date = this.Date?.ToDateTime(TimeOnly.MinValue);
        }
        finally
        {
            this.updatingPicker = false;
        }

#if !WINDOWS
        this.ValueLabel.IsVisible = this.Date is null;
#endif
#endif
        this.ClearButton.IsVisible = this.Date.HasValue;
        this.UpdateDescription();
    }

    private void UpdateDescription()
    {
        var description = string.IsNullOrWhiteSpace(this.Description) ? "Date" : this.Description;
#if MACCATALYST
        SemanticProperties.SetDescription(this.PickerButton, $"{description}, {this.ValueLabel.Text}");
#else
        SemanticProperties.SetDescription(this.Picker, description);
#endif
        this.ClearButton.Description = $"Clear {description.ToLowerInvariant()}";
    }

#if !MACCATALYST
    private void OnDateSelected(object? sender, DateChangedEventArgs e)
    {
        if (!this.updatingPicker)
        {
            this.Date = e.NewDate is { } value ? DateOnly.FromDateTime(value) : null;
        }
    }
#endif

    private void OnPickerButtonClicked(object? sender, EventArgs e)
    {
#if MACCATALYST
        if (this.PickerButton.Handler?.PlatformView is UIKit.UIView sourceView)
        {
            this.datePopover.Show(sourceView, this.Date, date => this.Date = date);
        }
#endif
    }

    private void ClosePicker()
    {
#if MACCATALYST
        this.datePopover.Dismiss();
#else
        if (this.Picker.IsOpen)
        {
            this.Picker.IsOpen = false;
        }
#endif
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        this.ClosePicker();
        this.Date = null;
    }
}
