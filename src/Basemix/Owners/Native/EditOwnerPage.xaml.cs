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

            await this.viewModel.InitializeAsync();
            this.BindingContext = this.viewModel;
            ConfirmationPresenter.Attach(this, this.viewModel);
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.SaveAndGoBack();
        }
    }

    private void OnDeleteClicked(object? sender, EventArgs e)
    {
        this.viewModel?.RequestDelete();
    }
}
