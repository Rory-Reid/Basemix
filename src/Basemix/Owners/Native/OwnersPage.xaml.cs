using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Owners.Native;

public partial class OwnersPage : ContentPage
{
    private readonly NativePageHost<OwnersViewModel> host;

    public OwnersPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<OwnersViewModel>(this, PageLoadMode.OnReturnFromChild);
    }

    private OwnersViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnAddClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.CreateOwner);

    private async void OnSearchPressed(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.Search);

    private async void OnOwnerTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() => e.Parameter is long ownerId
            ? this.ViewModel.OpenOwnerProfile(ownerId)
            : Task.CompletedTask);
}
