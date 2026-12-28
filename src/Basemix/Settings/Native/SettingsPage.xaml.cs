using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Settings.Native;

public partial class SettingsPage : ContentPage
{
    private readonly NativePageHost<SettingsViewModel> host;

    public SettingsPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<SettingsViewModel>(this, PageLoadMode.OnReturnFromChild);
    }

    private SettingsViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnSaveClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.SettingsLoaded)
            {
                return;
            }

            if (await this.ViewModel.SaveFormAsync())
            {
                await this.host.Messages.ShowSuccessAsync("Settings saved.");
            }
        });

    private void OnDeathReasonsClicked(object? sender, EventArgs e) =>
        this.ViewModel.OpenDeathReasons();

    private async void OnToggleInterfaceClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (await this.ConfirmAsync(this.ViewModel.ToggleUiPrompt))
            {
                await this.ViewModel.ToggleUiAsync();
            }
        });
}
