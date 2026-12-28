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
            ConfirmationPresenter.Attach(this, this.viewModel);
        }

        this.viewModel.PropertyChanged -= this.OnViewModelPropertyChanged;
        this.viewModel.PropertyChanged += this.OnViewModelPropertyChanged;

        this.loading = true;
        this.ShowHiddenSwitch.IsToggled = this.viewModel.ShowHidden;
        this.loading = false;
        await this.viewModel.LoadReasons();
        this.Refresh();
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConfirmingViewModel.PendingConfirmation) && this.viewModel?.PendingConfirmation == null)
        {
            await Task.Yield();
            this.Refresh();
        }
    }

    private void Refresh()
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

        this.ReasonsCollectionView.ItemsSource = vm.Reasons
            .Select(reason => new DeathReasonRow(reason))
            .ToList();
    }

    private static DeathReasonRow? RowFromSender(object? sender) =>
        sender is Button { CommandParameter: DeathReasonRow row } ? row : null;

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        this.viewModel.NewReason = this.NewReasonEntry.Text;
        await this.viewModel.AddReason();
        if (string.IsNullOrEmpty(this.viewModel.ErrorMessage))
        {
            this.NewReasonEntry.Text = string.Empty;
            this.NewReasonEntry.Unfocus();
        }

        this.Refresh();
    }

    private async void OnRenameClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null || RowFromSender(sender) is not { } row)
        {
            return;
        }

        var newName = await this.DisplayPromptAsync(
            "Rename death reason",
            "Enter a new name for this custom death reason.",
            accept: "Save",
            cancel: "Cancel",
            placeholder: "Death reason name",
            maxLength: 200,
            initialValue: row.Reason);

        if (newName == null)
        {
            return;
        }

        this.viewModel.BeginRename(row.Source);
        this.viewModel.EditingReason = newName;
        await this.viewModel.SaveRename();
        this.Refresh();
    }

    private void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null && RowFromSender(sender) is { } row)
        {
            this.viewModel.RequestDeleteReason(row.Source);
        }
    }

    private async void OnToggleVisibilityClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null || RowFromSender(sender) is not { } row)
        {
            return;
        }

        if (row.Source.Hidden)
        {
            await this.viewModel.RestoreReason(row.Source);
        }
        else
        {
            await this.viewModel.HideReason(row.Source);
        }

        this.Refresh();
    }

    private async void OnShowHiddenToggled(object? sender, ToggledEventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        this.viewModel.ShowHidden = e.Value;
        await this.viewModel.LoadReasons();
        this.Refresh();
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

public class DeathReasonRow
{
    public DeathReasonRow(DeathReason source)
    {
        this.Source = source;
    }

    public DeathReason Source { get; }
    public string Reason => this.Source.Reason;
    public bool IsHidden => this.Source.Hidden;
    public bool CanRename => !this.Source.IsBuiltin;
    public bool CanDelete => !this.Source.IsBuiltin;
    public string TypeLabel => this.Source.IsBuiltin ? "Built-in" : "Custom";
    public string VisibilityGlyph => this.Source.Hidden ? "\ue8f4" : "\ue8f5";
    public string VisibilityDescription => this.Source.Hidden ? "Restore reason" : "Hide reason";
}
