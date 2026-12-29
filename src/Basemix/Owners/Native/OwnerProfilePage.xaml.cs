using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Owners.Native;

[QueryProperty(nameof(OwnerId), "id")]
public partial class OwnerProfilePage : ContentPage
{
    private readonly NativePageHost<OwnerProfileViewModel> host;

    public OwnerProfilePage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<OwnerProfileViewModel>(this, PageLoadMode.Always, viewModel =>
        {
            if (long.TryParse(this.OwnerId, out var id))
            {
                viewModel.Id = id;
            }
        });
    }

    public string OwnerId { get; set; } = string.Empty;

    private OwnerProfileViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnEditClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.Edit);

    private async void OnRatTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() => e.Parameter is long ratId
            ? this.ViewModel.OpenRatProfile(ratId)
            : Task.CompletedTask);

    private async void OnEmailTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.Display.EmailUri is { } uri)
            {
                await Launcher.Default.OpenAsync(uri);
            }
        });

    private async void OnPhoneTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.Display.PhoneUri is { } uri)
            {
                await Launcher.Default.OpenAsync(uri);
            }
        });

    private async void OnMissingBackClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.host.GoBackAsync);
}
