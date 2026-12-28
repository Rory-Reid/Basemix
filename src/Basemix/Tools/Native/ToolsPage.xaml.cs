using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Tools.Native;

public partial class ToolsPage : ContentPage
{
    private readonly NativePageHost<ToolsViewModel> host;

    public ToolsPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<ToolsViewModel>(this, PageLoadMode.Always);
    }

    private ToolsViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnExportClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            await this.ViewModel.ExportDb();
            if (this.ViewModel.LastOperationSucceeded == true)
            {
                await this.host.Messages.ShowSuccessAsync("Backup exported.");
            }
            else if (this.ViewModel.LastOperationSucceeded == false)
            {
                await this.host.Messages.ShowErrorAsync("Could not export the backup. Details have been saved under Last Application Error.");
            }
        });

    private async void OnImportClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(() =>
        {
            this.ViewModel.OpenImport();
            return Task.CompletedTask;
        });

    private async void OnRecreateClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.DangerZoneEnabled &&
                await this.ConfirmAsync(this.ViewModel.RecreateDatabasePrompt))
            {
                await this.ViewModel.RecreateDatabase();
                await this.host.Messages.ShowSuccessAsync("Database re-created.");
            }
        });

    private async void OnLoadClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            await this.ViewModel.LoadDb();
            if (this.ViewModel.LastOperationSucceeded == true)
            {
                await this.host.Messages.ShowSuccessAsync("Database loaded.");
            }
            else if (this.ViewModel.LastOperationSucceeded == false)
            {
                await this.host.Messages.ShowErrorAsync("Could not load the database. Details have been saved under Last Application Error.");
            }
        });
}
