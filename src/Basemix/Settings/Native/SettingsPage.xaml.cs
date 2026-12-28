using Basemix.Services;
using Basemix.Shared.Native;

namespace Basemix.Settings.Native;

public partial class SettingsPage : ContentPage
{
    private SettingsViewModel? viewModel;

    public SettingsPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<SettingsViewModel>();
            await this.viewModel.InitializeAsync();
            this.BindingContext = this.viewModel;
            ConfirmationPresenter.Attach(this, this.viewModel);
        }
    }

    private void OnToggleInterfaceClicked(object? sender, EventArgs e)
    {
        this.viewModel?.RequestToggleUi();
    }
}
