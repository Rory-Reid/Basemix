using System.Collections.ObjectModel;
using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;

namespace Basemix.Owners;

public class OwnersViewModel : ObservableViewModel, IInitializableViewModel
{
    public IOwnersRepository Repository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;

    private string? searchTerm;
    private List<OwnerSearchResult> ownersList = new();
    private ObservableCollection<OwnerListItem> ownerItems = new();
    private int searchGeneration;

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

    public ObservableCollection<OwnerListItem> OwnerItems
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
        var generation = Interlocked.Increment(ref this.searchGeneration);
        var owners = await Task.Run(() => this.Repository.SearchOwner(this.SearchTerm));
        if (generation != Volatile.Read(ref this.searchGeneration))
        {
            return;
        }

        this.OwnersList = owners;
        this.OwnerItems = new ObservableCollection<OwnerListItem>(
            owners.Select(owner => new OwnerListItem(
                owner.Id.Value,
                string.IsNullOrWhiteSpace(owner.Name) ? "Unnamed owner" : owner.Name!.Trim())));
    }

    public void OpenOwnerProfile(long ownerId)
    {
        this.Nav.NavigateTo($"/owners/{ownerId}");
    }
}

public record OwnerListItem(long Id, string DisplayName);
