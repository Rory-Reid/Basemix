using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Index.Native;

public partial class HomePage : ContentPage
{
    private readonly NativePageHost<IndexViewModel> host;

    public HomePage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<IndexViewModel>(this, PageLoadMode.Once, new IndexViewModel());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnWebsiteClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(() => Launcher.Default.OpenAsync("https://basemix.app"));

    private async void OnFacebookClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(() => Launcher.Default.OpenAsync("https://www.facebook.com/groups/basemix"));

    private async void OnNfrsThreadClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(() => Launcher.Default.OpenAsync("https://nfrs.org/forum/viewtopic.php?t=29536"));

    private async void OnNfrsPmClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(() => Launcher.Default.OpenAsync("https://nfrs.org/forum/memberlist.php?mode=viewprofile&u=3884"));
}
