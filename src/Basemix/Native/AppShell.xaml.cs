using Basemix.Import.Native;
using Basemix.Litters.Native;
using Basemix.Owners.Native;
using Basemix.OwnerUpdates.Native;
using Basemix.Rats.Native;
using Basemix.Settings.Native;

namespace Basemix.Native;

public partial class AppShell : Shell
{
    private const double LockedFlyoutWidth = 900;

    public AppShell()
    {
        this.InitializeComponent();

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

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width <= 0)
        {
            return;
        }

        var wide = width >= LockedFlyoutWidth;
        var target = wide ? FlyoutBehavior.Locked : FlyoutBehavior.Flyout;
        if (this.FlyoutBehavior != target)
        {
            this.FlyoutBehavior = target;
            this.CloseFlyoutButton.IsVisible = !wide;
        }
    }

    private void OnCloseFlyoutClicked(object? sender, EventArgs e)
    {
        this.FlyoutIsPresented = false;
    }
}
