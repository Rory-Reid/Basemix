using System.ComponentModel;
using Basemix.Lib.Settings.Persistence;
using Basemix.Services;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Settings.Native;

public partial class DeathReasonsPage : ContentPage
{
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
            this.viewModel.PropertyChanged += this.OnViewModelPropertyChanged;
            ConfirmationPresenter.Attach(this, this.viewModel);
        }

        this.loading = true;
        this.ShowHiddenCheckBox.IsChecked = this.viewModel.ShowHidden;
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
        if (vm.EditingReasonId == reason.Id)
        {
            var entry = new Entry { Text = vm.EditingReason ?? string.Empty };
            entry.TextChanged += (_, e) => vm.EditingReason = e.NewTextValue;
            var save = new Button { Text = "Save", Padding = new Thickness(10, 6) };
            save.Clicked += async (_, _) => { await vm.SaveRename(); this.Rebuild(); };
            var cancel = new Button { Text = "Cancel", Padding = new Thickness(10, 6) };
            cancel.Clicked += (_, _) => { vm.CancelRename(); this.Rebuild(); };
            var editRow = new HorizontalStackLayout { Spacing = 8 };
            editRow.Add(entry);
            editRow.Add(save);
            editRow.Add(cancel);
            return editRow;
        }

        var name = new Label
        {
            Text = reason.Hidden ? $"{reason.Reason} (Hidden)" : reason.Reason,
            VerticalOptions = LayoutOptions.Center
        };
        var type = new Label
        {
            Text = reason.IsBuiltin ? "Built-in" : "Custom",
            VerticalOptions = LayoutOptions.Center
        };
        type.SetDynamicResource(Label.TextColorProperty, "TextSecondary");

        var actions = new HorizontalStackLayout { Spacing = 8 };
        if (!reason.IsBuiltin)
        {
            var rename = new Button { Text = "Rename", Padding = new Thickness(10, 6) };
            rename.Clicked += (_, _) => { vm.BeginRename(reason); this.Rebuild(); };
            actions.Add(rename);

            var delete = new Button { Text = "Delete", Padding = new Thickness(10, 6) };
            delete.SetDynamicResource(Button.BackgroundColorProperty, "Danger");
            delete.Clicked += (_, _) => vm.RequestDeleteReason(reason);
            actions.Add(delete);
        }

        if (!reason.IsBuiltin)
        {
            if (reason.Hidden)
            {
                var restore = new Button { Text = "Restore", Padding = new Thickness(10, 6) };
                restore.Clicked += async (_, _) => { await vm.RestoreReason(reason); this.Rebuild(); };
                actions.Add(restore);
            }
            else
            {
                var hide = new Button { Text = "Hide", Padding = new Thickness(10, 6) };
                hide.Clicked += async (_, _) => { await vm.HideReason(reason); this.Rebuild(); };
                actions.Add(hide);
            }
        }
        else if (reason.Hidden)
        {
            var restore = new Button { Text = "Restore", Padding = new Thickness(10, 6) };
            restore.Clicked += async (_, _) => { await vm.RestoreReason(reason); this.Rebuild(); };
            actions.Add(restore);
        }
        else
        {
            var hide = new Button { Text = "Hide", Padding = new Thickness(10, 6) };
            hide.Clicked += async (_, _) => { await vm.HideReason(reason); this.Rebuild(); };
            actions.Add(hide);
        }

        var row = new Border();
        row.SetDynamicResource(Border.BackgroundColorProperty, "Surface");
        row.SetDynamicResource(Border.StrokeProperty, "BorderColour");
        row.Padding = new Thickness(12);
        var content = new VerticalStackLayout { Spacing = 6 };
        var top = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        top.Add(name, 0, 0);
        top.Add(type, 1, 0);
        content.Add(top);
        content.Add(actions);
        row.Content = content;
        return row;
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

    private async void OnShowHiddenChanged(object? sender, CheckedChangedEventArgs e)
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
