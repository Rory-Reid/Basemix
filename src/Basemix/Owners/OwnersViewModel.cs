using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Owners;

public class OwnersViewModel : ObservableObject, IInitializableViewModel
{
    public IOwnersRepository Repository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;

    private string? searchTerm;
    private List<OwnerSearchResult> ownersList = new();

    public string? SearchTerm
    {
        get => this.searchTerm;
        set => this.SetProperty(ref this.searchTerm, value);
    }

    public List<OwnerSearchResult> OwnersList
    {
        get => this.ownersList;
        private set => this.SetProperty(ref this.ownersList, value);
    }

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
