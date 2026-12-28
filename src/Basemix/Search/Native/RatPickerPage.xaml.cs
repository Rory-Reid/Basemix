using Basemix.Lib.Rats;

namespace Basemix.Search.Native;

public partial class RatPickerPage : ContentPage
{
    private readonly RatPickerViewModel viewModel;

    public RatPickerPage(RatPickerViewModel viewModel)
    {
        this.InitializeComponent();
        this.viewModel = viewModel;
        this.BindingContext = viewModel;
    }

    public Action<RatSearchResult?> OnPicked { get; set; } = _ => { };

    private async void OnSearchPressed(object? sender, EventArgs e)
    {
        await this.viewModel.Search();
    }

    private void OnRatTapped(object? sender, TappedEventArgs e)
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
