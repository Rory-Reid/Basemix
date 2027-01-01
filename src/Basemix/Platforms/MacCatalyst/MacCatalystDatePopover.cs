using CoreGraphics;
using Foundation;
using UIKit;

namespace Basemix.Shared.Native;

internal sealed class MacCatalystDatePopover
{
    private CalendarViewController? presentedController;

    public void Show(UIView sourceView, DateOnly? date, Action<DateOnly> onDateSelected)
    {
        if (this.presentedController is not null ||
            sourceView.Window?.RootViewController is not { } presenter)
        {
            return;
        }

        while (presenter.PresentedViewController is { } presented)
        {
            presenter = presented;
        }

        if (presenter.IsBeingPresented || presenter.IsBeingDismissed || presenter.ViewIfLoaded?.Window is null)
        {
            return;
        }

        var controller = new CalendarViewController(date)
        {
            ModalPresentationStyle = UIModalPresentationStyle.Popover
        };
        if (controller.PopoverPresentationController is not { } popover)
        {
            return;
        }

        popover.SourceView = sourceView;
        popover.SourceRect = sourceView.Bounds;
        popover.PermittedArrowDirections = UIPopoverArrowDirection.Any;

        controller.DateSelected += selectedDate =>
        {
            if (ReferenceEquals(this.presentedController, controller))
            {
                this.Dismiss();
                onDateSelected(selectedDate);
            }
        };
        controller.Disappeared += () =>
        {
            if (ReferenceEquals(this.presentedController, controller))
            {
                this.presentedController = null;
            }
        };

        this.presentedController = controller;
        presenter.PresentViewController(controller, true, () =>
        {
            // A rebind or unload can request dismissal during the presentation animation.
            if (!ReferenceEquals(this.presentedController, controller) &&
                controller.PresentingViewController is not null &&
                !controller.IsBeingDismissed)
            {
                controller.DismissViewController(false, null);
            }
        });
    }

    public void Dismiss()
    {
        var controller = this.presentedController;
        this.presentedController = null;
        if (controller is { IsBeingPresented: false, IsBeingDismissed: false })
        {
            controller.DismissViewController(true, null);
        }
    }

    private sealed class CalendarViewController : UIViewController
    {
        private readonly UICalendarView calendar;
        private readonly SelectionDelegate selectionDelegate;

        public CalendarViewController(DateOnly? date)
        {
            var timeZone = NSTimeZone.LocalTimeZone;
            var gregorian = new NSCalendar(NSCalendarType.Gregorian) { TimeZone = timeZone };

            // Keep the visible month independent from the selection so today can be chosen from null.
            this.selectionDelegate = new SelectionDelegate(value => this.DateSelected?.Invoke(value));
            var selection = new UICalendarSelectionSingleDate(this.selectionDelegate);
            this.calendar = new UICalendarView
            {
                Calendar = gregorian,
                TimeZone = timeZone,
                SelectionBehavior = selection,
                VisibleDateComponents = ToComponents(date ?? DateOnly.FromDateTime(DateTime.Today)),
                TranslatesAutoresizingMaskIntoConstraints = false
            };
            selection.SetSelectedDate(date is { } value ? ToComponents(value) : null, false);
        }

        public event Action<DateOnly>? DateSelected;
        public event Action? Disappeared;

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            var view = this.View!;
            view.AddSubview(this.calendar);
            var safeArea = view.SafeAreaLayoutGuide;
            NSLayoutConstraint.ActivateConstraints(new[]
            {
                this.calendar.LeadingAnchor.ConstraintEqualTo(safeArea.LeadingAnchor, 8),
                this.calendar.TrailingAnchor.ConstraintEqualTo(safeArea.TrailingAnchor, -8),
                this.calendar.TopAnchor.ConstraintEqualTo(safeArea.TopAnchor, 8),
                this.calendar.BottomAnchor.ConstraintEqualTo(safeArea.BottomAnchor, -8)
            });
            this.PreferredContentSize = new CGSize(340, 380);
        }

        public override void ViewDidDisappear(bool animated)
        {
            base.ViewDidDisappear(animated);
            this.Disappeared?.Invoke();
        }

        private static NSDateComponents ToComponents(DateOnly date) => new()
        {
            Year = date.Year,
            Month = date.Month,
            Day = date.Day
        };

        private sealed class SelectionDelegate(Action<DateOnly> onSelect) : UICalendarSelectionSingleDateDelegate
        {
            public override void DidSelectDate(UICalendarSelectionSingleDate selection, NSDateComponents? dateComponents)
            {
                if (dateComponents is { Year: >= 1 and <= 9999 } day)
                {
                    onSelect(new DateOnly((int)day.Year, (int)day.Month, (int)day.Day));
                }
            }
        }
    }
}
