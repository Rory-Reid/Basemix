using Basemix.Services;
using Basemix.Shared.Native;

namespace Basemix.Owners.Native;

[QueryProperty(nameof(OwnerId), "id")]
public partial class EditOwnerPage : ContentPage
{
    private EditOwnerViewModel? viewModel;

    public EditOwnerPage()
    {
        this.InitializeComponent();
    }

    public string OwnerId { get; set; } = string.Empty;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<EditOwnerViewModel>();
            if (long.TryParse(this.OwnerId, out var id))
            {
                this.viewModel.Id = id;
            }

            ConfirmationPresenter.Attach(this, this.viewModel);
            await Task.Run(() => this.viewModel.InitializeAsync());
            this.BindingContext = this.viewModel;
        }

        this.Body.IsVisible = this.viewModel.OwnerLoaded;
        this.Missing.IsVisible = !this.viewModel.OwnerLoaded;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { OwnerLoaded: true })
        {
            await this.viewModel.SaveAndGoBack();
        }
    }

    private void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { OwnerLoaded: true })
        {
            this.viewModel.RequestDelete();
        }
    }
}
