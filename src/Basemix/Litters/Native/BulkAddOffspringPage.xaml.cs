using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Litters.Native;

public partial class BulkAddOffspringPage : ContentPage
{
    private readonly NativePageHost<BulkAddOffspringViewModel> host;

    public BulkAddOffspringPage(long litterId)
    {
        this.InitializeComponent();
        this.host = new NativePageHost<BulkAddOffspringViewModel>(this, PageLoadMode.Once,
            viewModel => viewModel.LitterId = litterId);
    }

    private BulkAddOffspringViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnCancelClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(() => Shell.Current.Navigation.PopModalAsync());

    private async void OnSaveClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!await this.ViewModel.SaveAsync())
            {
                return;
            }

            var summary = this.ViewModel.ResultSummary;
            await Shell.Current.Navigation.PopModalAsync();
            if (!string.IsNullOrEmpty(summary))
            {
                await this.host.Messages.ShowSuccessAsync(summary);
            }
        });

    private async void OnMissingBackClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(() => Shell.Current.Navigation.PopModalAsync());
}
