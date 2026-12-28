using System.ComponentModel;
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
            ConfirmationPresenter.Attach(this, this.viewModel);
        }

        this.viewModel.PropertyChanged -= this.OnViewModelPropertyChanged;
        this.viewModel.PropertyChanged += this.OnViewModelPropertyChanged;
        this.Refresh();
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConfirmingViewModel.PendingConfirmation) && this.viewModel?.PendingConfirmation == null)
        {
            await Task.Yield();
            this.Refresh();
        }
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
            await this.viewModel.ExportDb();
            this.Refresh();
        }
    }

    private void OnImportClicked(object? sender, EventArgs e) => this.viewModel?.OpenImport();

    private void OnRecreateClicked(object? sender, EventArgs e) => this.viewModel?.RequestRecreateDatabase();

    private async void OnLoadClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.LoadDb();
            this.Refresh();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (this.viewModel != null)
        {
            this.viewModel.PropertyChanged -= this.OnViewModelPropertyChanged;
        }
    }
}
