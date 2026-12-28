using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Owners;

public class OwnerProfileViewModel : ObservableObject, IInitializableViewModel
{
    public IOwnersRepository Repository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;

    public long Id { get; set; }

    public bool OwnerLoaded { get; private set; }
    public Owner Owner { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var owner = await this.Repository.GetOwner(this.Id);
        if (owner == null)
        {
            return;
        }

        this.OwnerLoaded = true;
        this.Owner = owner;
    }

    public void Edit()
    {
        this.Nav.NavigateTo($"/owners/{this.Id}/edit");
    }

    public void OpenRatProfile(long ratId)
    {
        this.Nav.NavigateTo($"/rats/{ratId}");
    }
}
