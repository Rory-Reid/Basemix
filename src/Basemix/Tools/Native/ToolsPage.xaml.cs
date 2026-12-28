using Basemix.Services;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Tools.Native;

public partial class ToolsPage : ContentPage
{
    private ToolsViewModel? viewModel;
    private bool refreshing;

    public ToolsPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<ToolsViewModel>();
            await this.viewModel.InitializeAsync();
        }

        this.Refresh();
    }

    private void Refresh()
    {
        if (this.viewModel == null)
        {
            return;
        }

        this.refreshing = true;
        this.DbPathLabel.Text = this.viewModel.DbPath;
        this.DangerSwitch.IsToggled = this.viewModel.DangerZoneEnabled;
        this.RecreateButton.IsEnabled = this.viewModel.DangerZoneEnabled;
        this.LoadButton.IsEnabled = this.viewModel.DangerZoneEnabled;
        this.refreshing = false;

        this.DbModifiedLabel.IsVisible = this.viewModel.DbModified;
        var error = this.viewModel.ErrorContext.LastError;
        this.ErrorLabel.Text = error;
        this.ErrorLabel.IsVisible = !string.IsNullOrEmpty(error);
    }

    private void OnDangerToggled(object? sender, ToggledEventArgs e)
    {
        if (this.viewModel == null || this.refreshing)
        {
            return;
        }

        this.viewModel.DangerZoneEnabled = e.Value;
        this.RecreateButton.IsEnabled = e.Value;
        this.LoadButton.IsEnabled = e.Value;
    }

    private async void OnExportClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            var previousError = this.viewModel.ErrorContext.LastError;
            await this.viewModel.ExportDb();
            this.Refresh();
            if (string.IsNullOrEmpty(this.viewModel.ErrorContext.LastError) || this.viewModel.ErrorContext.LastError == previousError)
            {
                await ServiceHelper.GetRequiredService<IUserMessageService>().ShowSuccessAsync("Backup exported.");
            }
        }
    }

    private void OnImportClicked(object? sender, EventArgs e) => this.viewModel?.OpenImport();

    private async void OnRecreateClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { DangerZoneEnabled: true } vm && await this.ConfirmAsync(vm.RecreateDatabasePrompt))
        {
            await vm.RecreateDatabase();
            this.Refresh();
            await ServiceHelper.GetRequiredService<IUserMessageService>().ShowSuccessAsync("Database re-created.");
        }
    }

    private async void OnLoadClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.LoadDb();
            this.Refresh();
        }
    }

}
