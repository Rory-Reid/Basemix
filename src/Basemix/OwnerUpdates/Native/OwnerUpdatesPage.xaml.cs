using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.OwnerUpdates.Native;

[QueryProperty(nameof(RatId), "id")]
public partial class OwnerUpdatesPage : ContentPage
{
    private readonly NativePageHost<OwnerUpdatesViewModel> host;

    public OwnerUpdatesPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<OwnerUpdatesViewModel>(this, PageLoadMode.OnReturnFromChild, viewModel =>
        {
            if (long.TryParse(this.RatId, out var id))
            {
                viewModel.RatId = id;
            }
        });
    }

    public string RatId { get; set; } = string.Empty;

    private OwnerUpdatesViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnSaveUpdateClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            await this.ViewModel.SaveForm();
            await this.ShowSuccessIfPresentAsync();
        });

    private async void OnCancelEditClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(() =>
        {
            this.ViewModel.CancelEdit();
            return Task.CompletedTask;
        });

    private void OnEditUpdateClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: long updateId })
        {
            return;
        }

        var update = this.ViewModel.Updates.FirstOrDefault(u => u.Id.Value == updateId);
        if (update != null)
        {
            this.ViewModel.BeginEdit(update);
        }
    }

    private async void OnDeleteUpdateClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (sender is not Button { CommandParameter: long updateId })
            {
                return;
            }

            var viewModel = this.ViewModel;
            var update = viewModel.Updates.FirstOrDefault(u => u.Id.Value == updateId);
            if (update == null || !await this.ConfirmAsync(viewModel.DeleteUpdatePrompt(update)))
            {
                return;
            }

            await viewModel.DeleteUpdate(update);
            await this.ShowSuccessIfPresentAsync();
        });

    private async Task ShowSuccessIfPresentAsync()
    {
        var viewModel = this.ViewModel;
        if (string.IsNullOrEmpty(viewModel.ErrorMessage) && !string.IsNullOrEmpty(viewModel.StatusMessage))
        {
            await this.host.Messages.ShowSuccessAsync(viewModel.StatusMessage);
        }
    }

    private async void OnMissingBackClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.host.GoBackAsync);
}
