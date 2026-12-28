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

    private List<OwnerListItem> ownerItems = new();
    public List<OwnerListItem> OwnerItems
    {
        get => this.ownerItems;
        private set => this.SetProperty(ref this.ownerItems, value);
    }

    public async Task InitializeAsync() => await this.Search();

    public async Task CreateOwner()
    {
        var owner = await Owner.Create(this.Repository);
        this.Nav.NavigateTo($"/owners/{owner.Id.Value}/edit");
    }

    public async Task Search()
    {
        var owners = await this.Repository.SearchOwner(this.SearchTerm);
        this.OwnersList = owners;
        this.OwnerItems = owners
            .Select(owner => new OwnerListItem(
                owner.Id.Value,
                string.IsNullOrWhiteSpace(owner.Name) ? "Unnamed owner" : owner.Name!.Trim()))
            .ToList();
    }

    public void OpenOwnerProfile(long ownerId)
    {
        this.Nav.NavigateTo($"/owners/{ownerId}");
    }
}

public record OwnerListItem(long Id, string DisplayName);
