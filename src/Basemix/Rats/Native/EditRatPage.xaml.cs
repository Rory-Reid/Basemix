using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Rats.Native;

[QueryProperty(nameof(RatId), "id")]
public partial class EditRatPage : ContentPage
{
    private readonly NativePageHost<EditRatViewModel> host;

    public EditRatPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<EditRatViewModel>(this, PageLoadMode.OnReturnFromChild, viewModel =>
        {
            if (long.TryParse(this.RatId, out var id))
            {
                viewModel.Id = id;
            }
        });
    }

    public string RatId { get; set; } = string.Empty;

    private EditRatViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnSaveClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.RatLoaded)
            {
                await this.ViewModel.SaveAndGoBack();
            }
        });

    private async void OnPhotoClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            var previousError = this.ViewModel.ErrorContext.LastError;
            await this.ViewModel.UploadPhoto();
            if (!string.IsNullOrEmpty(this.ViewModel.ErrorContext.LastError) &&
                this.ViewModel.ErrorContext.LastError != previousError)
            {
                await this.host.Messages.ShowErrorAsync("Could not save the photo.");
            }
        });

    private async void OnRemovePhotoClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.RatLoaded && await this.ConfirmAsync(this.ViewModel.DeletePhotoPrompt))
            {
                var previousError = this.ViewModel.ErrorContext.LastError;
                await this.ViewModel.DeletePhoto();
                if (!string.IsNullOrEmpty(this.ViewModel.ErrorContext.LastError) &&
                    this.ViewModel.ErrorContext.LastError != previousError)
                {
                    await this.host.Messages.ShowErrorAsync("Could not remove the photo.");
                }
            }
        });

    private async void OnFindOwnerClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            var picker = this.host.GetService<IPickerService>();
            var result = await picker.PickOwnerAsync(new OwnerPickerRequest());
            if (result != null)
            {
                await this.ViewModel.SetOwnerResult(result);
            }
        });

    private async void OnAddOwnerClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.AddOwner);

    private async void OnRemoveOwnerClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.RatLoaded && await this.ConfirmAsync(this.ViewModel.RemoveOwnerPrompt))
            {
                await this.ViewModel.RemoveOwner();
            }
        });

    private void OnOwnerTapped(object? sender, TappedEventArgs e) => this.ViewModel.OpenOwnerEdit();

    private async void OnNewLitterClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.NewLitter);

    private void OnLitterTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long id)
        {
            this.ViewModel.EditLitter(id);
        }
    }

    private async void OnDeleteClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.RatLoaded && await this.ConfirmAsync(this.ViewModel.DeleteRatPrompt))
            {
                await this.ViewModel.DeleteRat();
            }
        });

    private async void OnMissingBackClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.host.GoBackAsync);
}
