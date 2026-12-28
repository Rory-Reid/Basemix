using Basemix.Services;

namespace Basemix.Owners.Native;

[QueryProperty(nameof(OwnerId), "id")]
public partial class OwnerProfilePage : ContentPage
{
    private OwnerProfileViewModel? viewModel;

    public OwnerProfilePage()
    {
        this.InitializeComponent();
    }

    public string OwnerId { get; set; } = string.Empty;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<OwnerProfileViewModel>();
            if (long.TryParse(this.OwnerId, out var id))
            {
                this.viewModel.Id = id;
            }

            await this.viewModel.InitializeAsync();
            this.BindingContext = this.viewModel;
        }

        this.Body.IsVisible = this.viewModel.OwnerLoaded;
        this.Missing.IsVisible = !this.viewModel.OwnerLoaded;
    }

    private void OnEditClicked(object? sender, EventArgs e)
    {
        this.viewModel?.Edit();
    }

    private void OnRatTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long ratId)
        {
            this.viewModel?.OpenRatProfile(ratId);
        }
    }
}
