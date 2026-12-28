using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Rats.Native;

[QueryProperty(nameof(RatId), "id")]
public partial class RatProfilePage : ContentPage
{
    private readonly NativePageHost<RatProfileViewModel> host;

    public RatProfilePage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<RatProfileViewModel>(this, PageLoadMode.Always, viewModel =>
        {
            if (long.TryParse(this.RatId, out var id))
            {
                viewModel.Id = id;
            }
        });
    }

    public string RatId { get; set; } = string.Empty;

    private RatProfileViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private void OnEditClicked(object? sender, EventArgs e) => this.ViewModel.Edit();

    private void OnOwnerUpdatesClicked(object? sender, EventArgs e) => this.ViewModel.OpenOwnerUpdates();

    private void OnOwnerTapped(object? sender, TappedEventArgs e) => this.ViewModel.OpenOwnerProfile();

    private async void OnNewLitterClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.NewLitter);

    private void OnLitterTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long id)
        {
            this.ViewModel.OpenLitterProfile(id);
        }
    }

    private async void OnExportClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            var exportPage = new PedigreeExportPage(this.ViewModel);
            await Shell.Current.Navigation.PushModalAsync(ModalNavigation.Create(exportPage));
        });

    private void OnExpandAllClicked(object? sender, EventArgs e) => this.ViewModel.ExpandAllPedigree();

    private void OnCollapseAllClicked(object? sender, EventArgs e) => this.ViewModel.CollapseAllPedigree();

    private void OnPedigreeToggleClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: string path })
        {
            this.ViewModel.TogglePedigreeRow(path);
        }
    }

    private void OnPedigreeRatClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: long ratId })
        {
            this.ViewModel.OpenRatProfile(ratId);
        }
    }

    private async void OnMissingBackClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.host.GoBackAsync);
}
