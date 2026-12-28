using Basemix.Index;

namespace Basemix.Index.Native;

public partial class HomePage : ContentPage
{
    public HomePage()
    {
        this.InitializeComponent();
        this.BindingContext = new IndexViewModel();
    }

    private async void OnWebsiteClicked(object? sender, EventArgs e) =>
        await Launcher.Default.OpenAsync("https://basemix.app");

    private async void OnFacebookClicked(object? sender, EventArgs e) =>
        await Launcher.Default.OpenAsync("https://www.facebook.com/groups/basemix");

    private async void OnNfrsThreadClicked(object? sender, EventArgs e) =>
        await Launcher.Default.OpenAsync("https://nfrs.org/forum/viewtopic.php?t=29536");

    private async void OnNfrsPmClicked(object? sender, EventArgs e) =>
        await Launcher.Default.OpenAsync("https://nfrs.org/forum/memberlist.php?mode=viewprofile&u=3884");
}
