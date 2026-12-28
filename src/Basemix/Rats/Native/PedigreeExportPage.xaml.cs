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
    }
}
