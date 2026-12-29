using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Rats.Native;

public partial class PedigreeExportPage : ContentPage
{
    private readonly NativePageHost<RatProfileViewModel> host;

    public PedigreeExportPage(RatProfileViewModel viewModel)
    {
        this.InitializeComponent();
        this.host = new NativePageHost<RatProfileViewModel>(this, PageLoadMode.Once, viewModel);
    }

    private RatProfileViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnCloseClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () => await Shell.Current.Navigation.PopModalAsync());

    private async void OnExportClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            await this.ViewModel.ExportPedigree();
            await Shell.Current.Navigation.PopModalAsync();

            if (this.ViewModel.ExportSuccess == true)
            {
                await this.host.Messages.ShowSuccessAsync("Pedigree exported.");
            }
            else
            {
                await this.host.Messages.ShowErrorAsync("Pedigree export failed. Check Tools for the error details.");
            }
        });
}
