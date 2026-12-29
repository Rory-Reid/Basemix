using CoreGraphics;
using Foundation;
using Microsoft.Maui.Platform;
using UIKit;

namespace Basemix.Shared.Native;

/// <summary>
/// Presents an inline UIDatePicker inside a popover on Mac Catalyst. The stock compact
/// UIDatePicker only accepts clicks on its internal text-field segments, and MAUI's Focus()/
/// IsOpen does not open it (https://github.com/dotnet/maui/issues/42462). Using our own popover
/// from a field-wide tap target makes the whole field work and gives a normal calendar UI.
/// </summary>
internal sealed class MacCatalystDatePopover
{
    private CalendarViewController? presentedController;

    public void Show(
        UIView sourceView,
        DateOnly initialDate,
        Action<DateOnly> onDateChanged,
        Action onDismissed)
    {
        this.Dismiss();
        if (sourceView.Window?.RootViewController is not UIViewController root)
        {
            return;
        }

        CalendarViewController? controller = null;
        controller = new CalendarViewController(
            initialDate,
            onDateChanged,
            () =>
            {
                if (ReferenceEquals(this.presentedController, controller))
                {
                    this.presentedController = null;
                    onDismissed();
                }
            });

        controller.ModalPresentationStyle = UIModalPresentationStyle.Popover;
        if (controller.PopoverPresentationController is { } popover)
        {
            popover.SourceView = sourceView;
            popover.SourceRect = new CGRect(
                sourceView.Bounds.GetMidX(),
                sourceView.Bounds.GetMidY(),
                1,
                1);
            popover.PermittedArrowDirections = UIPopoverArrowDirection.Any;
        }

        this.presentedController = controller;
        GetTopViewController(root).PresentViewController(controller, true, null);
    }

    public void Dismiss()
    {
        var controller = this.presentedController;
        this.presentedController = null;
        controller?.DismissViewController(true, null);
    }

    private static UIViewController GetTopViewController(UIViewController controller) =>
        controller.PresentedViewController is { } presented
            ? GetTopViewController(presented)
            : controller;

    private sealed class CalendarViewController : UIViewController
    {
        private readonly UIDatePicker calendar;
        private readonly Action<DateOnly> onDateChanged;
        private readonly Action onDismissed;

        public CalendarViewController(
            DateOnly initialDate,
            Action<DateOnly> onDateChanged,
            Action onDismissed)
        {
            this.onDateChanged = onDateChanged;
            this.onDismissed = onDismissed;
            this.calendar = new UIDatePicker
            {
                Mode = UIDatePickerMode.Date,
                PreferredDatePickerStyle = UIDatePickerStyle.Inline,
                TimeZone = NSTimeZone.LocalTimeZone,
                Date = initialDate.ToDateTime(TimeOnly.MinValue).ToNSDate(),
                TranslatesAutoresizingMaskIntoConstraints = false
            };
            this.calendar.ValueChanged += this.OnCalendarValueChanged;
        }

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            var view = this.View!;
            view.AddSubview(this.calendar);
            NSLayoutConstraint.ActivateConstraints(new[]
            {
                this.calendar.CenterXAnchor.ConstraintEqualTo(view.SafeAreaLayoutGuide.CenterXAnchor),
                this.calendar.CenterYAnchor.ConstraintEqualTo(view.SafeAreaLayoutGuide.CenterYAnchor)
            });
            this.PreferredContentSize = this.calendar.SystemLayoutSizeFittingSize(UIView.UILayoutFittingCompressedSize);
        }

        public override void ViewDidDisappear(bool animated)
        {
            base.ViewDidDisappear(animated);
            this.onDismissed();
        }

        private void OnCalendarValueChanged(object? sender, EventArgs e) =>
            this.onDateChanged(DateOnly.FromDateTime(this.calendar.Date.ToDateTime()));
    }
}
