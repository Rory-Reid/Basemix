using System.ComponentModel;
using Basemix.Lib.Settings.Persistence;
using Basemix.Services;
using Basemix.Shared;
using Basemix.Shared.Native;
using Microsoft.Maui.Controls.Shapes;

namespace Basemix.Settings.Native;

public partial class DeathReasonsPage : ContentPage
{
    private const string EditGlyph = "\uE3C9";
    private const string DeleteGlyph = "\uE872";
    private const string HideGlyph = "\uE8F5";
    private const string RestoreGlyph = "\uE8F4";
    private const string SaveGlyph = "\uE5CA";
    private const string CancelGlyph = "\uE5CD";

    private DeathReasonsViewModel? viewModel;
    private bool loading;

    public DeathReasonsPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<DeathReasonsViewModel>();
            ConfirmationPresenter.Attach(this, this.viewModel);
        }

        this.viewModel.PropertyChanged -= this.OnViewModelPropertyChanged;
        this.viewModel.PropertyChanged += this.OnViewModelPropertyChanged;

        this.loading = true;
        this.ShowHiddenSwitch.IsToggled = this.viewModel.ShowHidden;
        this.loading = false;
        await this.viewModel.LoadReasons();
        this.Rebuild();
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConfirmingViewModel.PendingConfirmation) && this.viewModel?.PendingConfirmation == null)
        {
            await Task.Yield();
            this.Rebuild();
        }
    }

    private void Rebuild()
    {
        if (this.viewModel == null)
        {
            return;
        }

        var vm = this.viewModel;
        this.ErrorMessageLabel.Text = vm.ErrorMessage;
        this.ErrorMessageLabel.IsVisible = !string.IsNullOrEmpty(vm.ErrorMessage);
        this.StatusMessageLabel.Text = vm.StatusMessage;
        this.StatusMessageLabel.IsVisible = !string.IsNullOrEmpty(vm.StatusMessage);

        this.ReasonsList.Children.Clear();
        foreach (var reason in vm.Reasons)
        {
            this.ReasonsList.Children.Add(this.BuildRow(reason));
        }
    }

    private View BuildRow(DeathReason reason)
    {
        var vm = this.viewModel!;
        var card = CreateCard();

        if (vm.EditingReasonId == reason.Id)
        {
            var entry = new Entry
            {
                Text = vm.EditingReason ?? string.Empty,
                Placeholder = "Death reason name",
                BackgroundColor = Colors.Transparent,
                VerticalOptions = LayoutOptions.Center
            };
            entry.TextChanged += (_, e) => vm.EditingReason = e.NewTextValue;

            var save = CreateIconButton(SaveGlyph, "Save name", danger: false);
            save.Clicked += async (_, _) =>
            {
                await vm.SaveRename();
                this.Rebuild();
            };

            var cancel = CreateIconButton(CancelGlyph, "Cancel rename", danger: false);
            cancel.Clicked += (_, _) =>
            {
                vm.CancelRename();
                this.Rebuild();
            };

            var editGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 4
            };
            editGrid.Add(entry, 0, 0);
            editGrid.Add(save, 1, 0);
            editGrid.Add(cancel, 2, 0);

            var caption = new Label { Text = "Rename reason", FontSize = 13 };
            caption.SetDynamicResource(Label.TextColorProperty, "TextSecondary");

            var editContent = new VerticalStackLayout { Spacing = 2 };
            editContent.Add(caption);
            editContent.Add(editGrid);
            card.Content = editContent;
            return card;
        }

        var name = new Label
        {
            Text = reason.Reason,
            FontSize = 16,
            LineBreakMode = LineBreakMode.TailTruncation
        };
        name.SetDynamicResource(Label.TextColorProperty, "TextPrimary");

        var badges = new HorizontalStackLayout { Spacing = 6 };
        badges.Add(CreateBadge(reason.IsBuiltin ? "Built-in" : "Custom", "AccentTint"));
        if (reason.Hidden)
        {
            badges.Add(CreateBadge("Hidden", "PageBg"));
        }

        var labels = new VerticalStackLayout
        {
            Spacing = 4,
            VerticalOptions = LayoutOptions.Center
        };
        labels.Add(name);
        labels.Add(badges);

        var actions = new HorizontalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center
        };

        if (!reason.IsBuiltin)
        {
            var rename = CreateIconButton(EditGlyph, "Rename reason", danger: false);
            rename.Clicked += (_, _) =>
            {
                vm.BeginRename(reason);
                this.Rebuild();
            };
            actions.Add(rename);

            var delete = CreateIconButton(DeleteGlyph, "Delete reason", danger: true);
            delete.Clicked += (_, _) => vm.RequestDeleteReason(reason);
            actions.Add(delete);
        }

        var visibility = CreateIconButton(
            reason.Hidden ? RestoreGlyph : HideGlyph,
            reason.Hidden ? "Restore reason" : "Hide reason",
            danger: false);
        visibility.Clicked += async (_, _) =>
        {
            if (reason.Hidden)
            {
                await vm.RestoreReason(reason);
            }
            else
            {
                await vm.HideReason(reason);
            }

            this.Rebuild();
        };
        actions.Add(visibility);

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 8
        };
        row.Add(labels, 0, 0);
        row.Add(actions, 1, 0);
        card.Content = row;
        return card;
    }

    private static Border CreateCard()
    {
        var card = new Border
        {
            Padding = new Thickness(12, 8),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) }
        };
        card.SetDynamicResource(Border.BackgroundColorProperty, "Surface");
        card.SetDynamicResource(Border.StrokeProperty, "BorderColour");
        return card;
    }

    private static Border CreateBadge(string text, string backgroundResource)
    {
        var label = new Label { Text = text, FontSize = 12 };
        label.SetDynamicResource(Label.TextColorProperty, "TextSecondary");

        var badge = new Border
        {
            Padding = new Thickness(6, 2),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(6) },
            Content = label,
            VerticalOptions = LayoutOptions.Center
        };
        badge.SetDynamicResource(Border.BackgroundColorProperty, backgroundResource);
        return badge;
    }

    private static Button CreateIconButton(string glyph, string description, bool danger)
    {
        var button = new Button
        {
            Text = glyph,
            FontFamily = "MaterialIcons",
            FontSize = 22,
            BackgroundColor = Colors.Transparent,
            Padding = new Thickness(4),
            MinimumWidthRequest = 40,
            MinimumHeightRequest = 40,
            WidthRequest = 40,
            HeightRequest = 40,
            VerticalOptions = LayoutOptions.Center
        };
        button.SetDynamicResource(Button.TextColorProperty, danger ? "Danger" : "PrimaryDark");
        SemanticProperties.SetDescription(button, description);
        return button;
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        this.viewModel.NewReason = this.NewReasonEntry.Text;
        await this.viewModel.AddReason();
        this.NewReasonEntry.Text = string.Empty;
        this.Rebuild();
    }

    private async void OnShowHiddenToggled(object? sender, ToggledEventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        this.viewModel.ShowHidden = e.Value;
        await this.viewModel.LoadReasons();
        this.Rebuild();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (this.viewModel != null)
        {
            this.viewModel.PropertyChanged -= this.OnViewModelPropertyChanged;
        }
    }
}
