using Basemix.Services;
using Basemix.Shared;

namespace Basemix.Rats.Native;

public partial class PedigreeExportPage : ContentPage
{
    private readonly RatProfileViewModel viewModel;

    public PedigreeExportPage(RatProfileViewModel viewModel)
    {
        this.InitializeComponent();
        this.viewModel = viewModel;
        this.BindingContext = viewModel;
    }

    private void OnCloseClicked(object? sender, EventArgs e)
    {
        _ = Shell.Current.Navigation.PopModalAsync();
    }

    private async void OnExportClicked(object? sender, EventArgs e)
    {
        await this.viewModel.ExportPedigree();
        await Shell.Current.Navigation.PopModalAsync();

        var messages = ServiceHelper.GetRequiredService<IUserMessageService>();
        if (this.viewModel.ExportSuccess == true)
        {
            await messages.ShowSuccessAsync("Pedigree exported.");
        }
        else
        {
            await messages.ShowErrorAsync("Pedigree export failed. Check Tools for the error details.");
        }
    }
}
