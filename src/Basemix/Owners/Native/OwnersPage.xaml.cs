using Basemix.Services;

namespace Basemix.Owners.Native;

public partial class OwnersPage : ContentPage
{
    private OwnersViewModel? viewModel;

    public OwnersPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<OwnersViewModel>();
            this.BindingContext = this.viewModel;
        }

        await this.viewModel.InitializeAsync();
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.CreateOwner();
        }
    }

    private async void OnSearchPressed(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.Search();
        }
    }

    private void OnOwnerTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long ownerId)
        {
            this.viewModel?.OpenOwnerProfile(ownerId);
        }
    }
}
