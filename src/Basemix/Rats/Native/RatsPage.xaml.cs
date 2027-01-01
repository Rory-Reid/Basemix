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
        await this.host.ReloadListAsync();
    }

    private async void OnAddClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.CreateRat);

    private async void OnSearchPressed(object? sender, EventArgs e) =>
        await this.host.ReloadListAsync();

    private async void OnFilterChanged(object? sender, ToggledEventArgs e)
    {
        if (this.BindingContext is not RatsViewModel viewModel)
        {
            return;
        }

        if (sender == this.HideDeceasedSwitch && viewModel.HideDeceased != e.Value)
        {
            viewModel.HideDeceased = e.Value;
        }
        else if (sender == this.HideUnownedSwitch && viewModel.HideUnowned != e.Value)
        {
            viewModel.HideUnowned = e.Value;
        }
        else
        {
            return;
        }

        await this.host.ReloadListAsync();
    }

    private async void OnRatTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() => e.Parameter is long ratId
            ? this.ViewModel.OpenRatProfile(ratId)
            : Task.CompletedTask);
}
