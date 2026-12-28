using Basemix.Owners.Native;

namespace Basemix.Native;

public partial class AppShell : Shell
{
    public AppShell()
    {
        this.InitializeComponent();

        Routing.RegisterRoute("owner", typeof(OwnerProfilePage));
        Routing.RegisterRoute("owner-edit", typeof(EditOwnerPage));
    }
}
