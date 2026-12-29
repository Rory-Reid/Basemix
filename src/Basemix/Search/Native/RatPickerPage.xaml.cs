using Basemix.Lib.Rats;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Search.Native;

public partial class RatPickerPage : ContentPage
{
    private readonly NativePageHost<RatPickerViewModel> host;

    public RatPickerPage(RatPickerViewModel viewModel)
    {
        this.InitializeComponent();
        this.host = new NativePageHost<RatPickerViewModel>(this, PageLoadMode.Once, viewModel);
    }

    public Action<RatSearchResult?> OnPicked { get; set; } = _ => { };

    private RatPickerViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnSearchPressed(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.Search);

    private async void OnRatTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() =>
        {
            if (e.Parameter is RatPickerItem item)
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
