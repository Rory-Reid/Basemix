using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Litters.Native;

public partial class LittersPage : ContentPage
{
    private readonly NativePageHost<LittersViewModel> host;

    public LittersPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<LittersViewModel>(this, PageLoadMode.OnReturnFromChild);
    }

    private LittersViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.ReloadListAsync();
    }

    private async void OnAddClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.CreateLitter);

    private async void OnFilterChanged(object? sender, ToggledEventArgs e)
    {
        if (this.BindingContext is not LittersViewModel viewModel || viewModel.BredByMe == e.Value)
        {
            return;
        }

        viewModel.BredByMe = e.Value;
        await this.host.ReloadListAsync();
    }

    private async void OnLitterTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() => e.Parameter is long litterId
            ? this.ViewModel.OpenLitterProfile(litterId)
            : Task.CompletedTask);
}
