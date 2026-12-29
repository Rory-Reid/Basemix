using System.Collections.ObjectModel;
using Basemix.Import.Native;
using Basemix.Litters.Native;
using Basemix.Owners.Native;
using Basemix.OwnerUpdates.Native;
using Basemix.Rats.Native;
using Basemix.Settings.Native;
using Basemix.Shared;
using Basemix.Shared.Native;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Native;

public partial class AppShell : Shell
{
    private const double LockedFlyoutWidth = 900;
    private readonly ErrorContext errorContext;
    private bool flyoutNavigationInProgress;

    public AppShell(ErrorContext errorContext)
    {
        this.InitializeComponent();
        this.errorContext = errorContext;

        this.FlyoutMenuItems = new ObservableCollection<FlyoutMenuItem>
        {
            new("Home", "//home", Icons.Home),
            new("Rats", "//rats", Icons.Rats),
            new("Litters", "//litters", Icons.Litters),
            new("Owners", "//owners", Icons.Owners),
            new("Statistics", "//statistics", Icons.Statistics),
            new("Tools", "//tools", Icons.Tools),
            new("Settings", "//settings", Icons.Settings)
        };
        this.BindingContext = this;

        this.Navigated += this.OnNavigated;
        this.SizeChanged += (_, _) => this.UpdateLayoutForWidth(this.Width);
        this.Loaded += (_, _) => this.UpdateLayoutForWidth(this.Width);
        this.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(this.FlyoutIsPresented) && this.FlyoutIsPresented)
            {
                this.UpdateSelection();
            }
        };

        Routing.RegisterRoute("owner", typeof(OwnerProfilePage));
        Routing.RegisterRoute("owner-edit", typeof(EditOwnerPage));
        Routing.RegisterRoute("rat", typeof(RatProfilePage));
        Routing.RegisterRoute("rat-edit", typeof(EditRatPage));
        Routing.RegisterRoute("rat-updates", typeof(OwnerUpdatesPage));
        Routing.RegisterRoute("litter", typeof(LitterProfilePage));
        Routing.RegisterRoute("litter-edit", typeof(EditLitterPage));
        Routing.RegisterRoute("settings-death-reasons", typeof(DeathReasonsPage));
        Routing.RegisterRoute("import-ratrecords", typeof(ImportRatRecordsPage));
    }

    public ObservableCollection<FlyoutMenuItem> FlyoutMenuItems { get; }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        this.UpdateLayoutForWidth(width);
    }

    private void UpdateLayoutForWidth(double width)
    {
        if (width <= 0)
        {
            return;
        }

        var wide = width >= LockedFlyoutWidth;
        var target = wide ? FlyoutBehavior.Locked : FlyoutBehavior.Flyout;
        if (this.FlyoutBehavior != target)
        {
            this.FlyoutBehavior = target;
        }

        this.CloseFlyoutButton.IsVisible = !wide;
    }

    private void OnNavigated(object? sender, ShellNavigatedEventArgs e)
    {
#if ANDROID || IOS || MACCATALYST || WINDOWS
        Preferences.Default.Set("native_launch_pending", false);
#endif
        this.UpdateSelection(e.Current?.Location?.OriginalString);
    }

    private void UpdateSelection(string? location = null)
    {
        location ??= this.CurrentState?.Location?.OriginalString ?? string.Empty;
        foreach (var item in this.FlyoutMenuItems)
        {
            item.IsSelected = location.StartsWith(item.Route, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void OnCloseFlyoutClicked(object? sender, EventArgs e)
    {
        this.FlyoutIsPresented = false;
    }

    private async void OnFlyoutItemTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string route || this.flyoutNavigationInProgress)
        {
            return;
        }

        this.flyoutNavigationInProgress = true;
        try
        {
            this.FlyoutIsPresented = false;
            this.UpdateSelection(route);
            await this.GoToAsync(route);
        }
        catch (Exception exception)
        {
            this.errorContext.LastError = exception.ToString();
            await this.ShowErrorAsync("Navigation failed. Details have been saved under Tools.");
            this.UpdateSelection();
        }
        finally
        {
            this.flyoutNavigationInProgress = false;
        }
    }
}

public partial class FlyoutMenuItem : ObservableObject
{
    private bool isSelected;

    public FlyoutMenuItem(string title, string route, string glyph)
    {
        this.Title = title;
        this.Route = route;
        this.Glyph = glyph;
    }

    public string Title { get; }
    public string Route { get; }
    public string Glyph { get; }

    public bool IsSelected
    {
        get => this.isSelected;
        set => this.SetProperty(ref this.isSelected, value);
    }
}
