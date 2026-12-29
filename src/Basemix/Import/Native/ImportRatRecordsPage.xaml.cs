using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Import.Native;

public partial class ImportRatRecordsPage : ContentPage
{
    private readonly NativePageHost<ImportRatRecordsViewModel> host;

    public ImportRatRecordsPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<ImportRatRecordsViewModel>(this, PageLoadMode.Once);
    }

    private ImportRatRecordsViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnLoadClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            await this.ViewModel.LoadSpreadsheet();
            if (this.ViewModel.HasLoadError)
            {
                await this.host.Messages.ShowErrorAsync("Could not load the spreadsheet.");
            }
        });

    private async void OnImportClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.HasLoadedData)
            {
                return;
            }

            await this.ViewModel.Import();
            if (this.ViewModel.Imported)
            {
                await this.host.Messages.ShowSuccessAsync("Import complete.");
            }
        });
}
