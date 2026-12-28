using Basemix.Services;

namespace Basemix.Litters.Native;

public partial class LittersPage : ContentPage
{
    private LittersViewModel? viewModel;
    private bool loadingFilter;

    public LittersPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<LittersViewModel>();
            this.loadingFilter = true;
            this.BredByMeCheckBox.IsChecked = this.viewModel.Filter.LittersShowOnlyBredByMe;
            this.loadingFilter = false;
            this.BindingContext = this.viewModel;
        }

        await this.viewModel.InitializeAsync();
        this.BindingContext = null;
        this.BindingContext = this.viewModel;
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.CreateLitter();
        }
    }

    private async void OnFilterChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (this.viewModel == null || this.loadingFilter)
        {
            return;
        }

        this.viewModel.Filter.LittersShowOnlyBredByMe = this.BredByMeCheckBox.IsChecked;
        await this.viewModel.Search();
        this.BindingContext = null;
        this.BindingContext = this.viewModel;
    }

    private void OnLitterTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long litterId)
        {
            this.viewModel?.OpenLitterProfile(litterId);
        }
    }
}
