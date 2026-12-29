using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Rats.Native;

public partial class RatsPage : ContentPage
{
    private readonly NativePageHost<RatsViewModel> host;

    public RatsPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<RatsViewModel>(this, PageLoadMode.OnReturnFromChild);
    }

    private RatsViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnAddClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.CreateRat);

    private async void OnSearchPressed(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.Search);

    private async void OnFilterChanged(object? sender, ToggledEventArgs e)
    {
        var hideDeceased = this.HideDeceasedSwitch.IsToggled;
        var hideUnowned = this.HideUnownedSwitch.IsToggled;
        if (this.ViewModel.HideDeceased == hideDeceased && this.ViewModel.HideUnowned == hideUnowned)
        {
            return;
        }

        await this.host.RunSafeAsync(() =>
        {
            this.ViewModel.HideDeceased = hideDeceased;
            this.ViewModel.HideUnowned = hideUnowned;
            return this.ViewModel.Search();
        });
    }

    private async void OnRatTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() => e.Parameter is long ratId
            ? this.ViewModel.OpenRatProfile(ratId)
            : Task.CompletedTask);
}
