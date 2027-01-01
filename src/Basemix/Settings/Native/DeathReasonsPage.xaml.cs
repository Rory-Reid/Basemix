using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Settings.Native;

public partial class DeathReasonsPage : ContentPage
{
    private readonly NativePageHost<DeathReasonsViewModel> host;

    public DeathReasonsPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<DeathReasonsViewModel>(this, PageLoadMode.Once,
            viewModel => viewModel.RunListQueriesInBackground = true);
    }

    private DeathReasonsViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync(initializeOnUiThread: true);
    }

    private static DeathReasonRow? RowFromSender(object? sender) =>
        sender is Button { CommandParameter: DeathReasonRow row } ? row : null;

    private async Task ShowOutcomeAsync()
    {
        if (string.IsNullOrEmpty(this.ViewModel.ErrorMessage) &&
            !string.IsNullOrEmpty(this.ViewModel.StatusMessage))
        {
            await this.host.Messages.ShowSuccessAsync(this.ViewModel.StatusMessage);
        }
    }

    private async void OnAddClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            await this.ViewModel.AddReason();
            await this.ShowOutcomeAsync();
        });

    private async void OnRenameClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (RowFromSender(sender) is not { } row)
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

            this.ViewModel.BeginRename(row.Source);
            this.ViewModel.EditingReason = newName;
            await this.ViewModel.SaveRename();
            await this.ShowOutcomeAsync();
        });

    private async void OnDeleteClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (RowFromSender(sender) is { } row &&
                await this.ConfirmAsync(this.ViewModel.DeleteReasonPrompt(row.Source)))
            {
                await this.ViewModel.DeleteReason(row.Source);
                await this.ShowOutcomeAsync();
            }
        });

    private async void OnToggleVisibilityClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (RowFromSender(sender) is not { } row)
            {
                return;
            }

            if (row.Source.Hidden)
            {
                await this.ViewModel.RestoreReason(row.Source);
            }
            else
            {
                await this.ViewModel.HideReason(row.Source);
            }

            await this.ShowOutcomeAsync();
        });

    private async void OnShowHiddenToggled(object? sender, ToggledEventArgs e)
    {
        if (this.BindingContext is not DeathReasonsViewModel viewModel || viewModel.ShowHidden == e.Value)
        {
            return;
        }

        viewModel.ShowHidden = e.Value;
        await this.host.RequestRefreshAsync(viewModel.LoadReasons);
    }
}
