using Basemix.Lib.Owners;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Search.Native;

public partial class OwnerPickerPage : ContentPage
{
    private readonly NativePageHost<OwnerPickerViewModel> host;

    public OwnerPickerPage(OwnerPickerViewModel viewModel)
    {
        this.InitializeComponent();
        this.host = new NativePageHost<OwnerPickerViewModel>(this, PageLoadMode.Once, viewModel);
    }

    public Action<OwnerSearchResult?> OnPicked { get; set; } = _ => { };

    private OwnerPickerViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnSearchPressed(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.Search);

    private async void OnOwnerTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() =>
        {
            if (e.Parameter is OwnerPickerItem item)
            {
                this.OnPicked(item.Result);
            }

            return Task.CompletedTask;
        });

    private async void OnCancelClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(() =>
        {
            this.OnPicked(null);
            return Task.CompletedTask;
        });
}
