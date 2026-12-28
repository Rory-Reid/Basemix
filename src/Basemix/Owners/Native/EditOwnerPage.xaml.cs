using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Owners.Native;

[QueryProperty(nameof(OwnerId), "id")]
public partial class EditOwnerPage : ContentPage
{
    private readonly NativePageHost<EditOwnerViewModel> host;

    public EditOwnerPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<EditOwnerViewModel>(this, PageLoadMode.OnReturnFromChild, viewModel =>
        {
            if (long.TryParse(this.OwnerId, out var id))
            {
                viewModel.Id = id;
            }
        });
    }

    public string OwnerId { get; set; } = string.Empty;

    private EditOwnerViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnSaveClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.OwnerLoaded)
            {
                return;
            }

            await this.ViewModel.SaveAndGoBack();
            await this.host.Messages.ShowSuccessAsync("Owner saved.");
        });

    private async void OnDeleteClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            var viewModel = this.ViewModel;
            if (!viewModel.OwnerLoaded || !await this.ConfirmAsync(viewModel.DeletePrompt))
            {
                return;
            }

            await viewModel.Delete();
            await this.host.Messages.ShowSuccessAsync("Owner deleted.");
        });

    private async void OnMissingBackClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.host.GoBackAsync);
}
