using Basemix.Lib.Owners;

namespace Basemix.Search.Native;

public partial class OwnerPickerPage : ContentPage
{
    private readonly OwnerPickerViewModel viewModel;

    public OwnerPickerPage(OwnerPickerViewModel viewModel)
    {
        this.InitializeComponent();
        this.viewModel = viewModel;
        this.BindingContext = viewModel;
    }

    public Action<OwnerSearchResult?> OnPicked { get; set; } = _ => { };

    private async void OnSearchPressed(object? sender, EventArgs e)
    {
        await this.viewModel.Search();
    }

    private void OnOwnerTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long id)
        {
            var result = this.viewModel.Results.FirstOrDefault(r => r.Id.Value == id);
            if (result != null)
            {
                this.OnPicked(result);
            }
        }
    }

    private void OnCancelClicked(object? sender, EventArgs e)
    {
        this.OnPicked(null);
    }
}
