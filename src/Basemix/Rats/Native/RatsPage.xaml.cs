using Basemix.Services;

namespace Basemix.Rats.Native;

public partial class RatsPage : ContentPage
{
    private RatsViewModel? viewModel;
    private bool initialisingFilter;

    public RatsPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<RatsViewModel>();
            this.initialisingFilter = true;
            this.HideDeceasedCheckBox.IsChecked = this.viewModel.Filter.RatsHideDeceased;
            this.HideUnownedCheckBox.IsChecked = this.viewModel.Filter.RatsHideUnowned;
            this.initialisingFilter = false;
            this.BindingContext = this.viewModel;
        }

        await this.viewModel.InitializeAsync();
        this.RefreshBindings();
    }

    private void RefreshBindings()
    {
        this.BindingContext = null;
        this.BindingContext = this.viewModel;
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.CreateRat();
        }
    }

    private async void OnSearchPressed(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.Search();
        }
    }

    private async void OnFilterChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (this.viewModel == null || this.initialisingFilter)
        {
            return;
        }

        this.viewModel.Filter.RatsHideDeceased = this.HideDeceasedCheckBox.IsChecked;
        this.viewModel.Filter.RatsHideUnowned = this.HideUnownedCheckBox.IsChecked;
        await this.viewModel.Search();
        this.RefreshBindings();
    }

    private void OnRatTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long ratId)
        {
            this.viewModel?.OpenRatProfile(ratId);
        }
    }
}
