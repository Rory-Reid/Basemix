using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Owners;

public class OwnersViewModel : ObservableObject, IInitializableViewModel
{
    public IOwnersRepository Repository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;

    public string? SearchTerm { get; set; }

    public List<OwnerSearchResult> OwnersList { get; private set; } = new();

    public async Task InitializeAsync() => await this.Search();

    public async Task CreateOwner()
    {
        var owner = await Owner.Create(this.Repository);
        this.Nav.NavigateTo($"/owners/{owner.Id.Value}/edit");
    }

    public async Task Search()
    {
        this.OwnersList = await this.Repository.SearchOwner(this.SearchTerm);
    }

    public void OpenOwnerProfile(long ownerId)
    {
        this.Nav.NavigateTo($"/owners/{ownerId}");
    }
}
