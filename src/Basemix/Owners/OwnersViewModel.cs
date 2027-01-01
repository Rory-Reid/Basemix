using System.Collections.ObjectModel;
using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;

namespace Basemix.Owners;

public class OwnersViewModel : PageViewModel, IInitializableViewModel, IDraftPreservingViewModel
{
    private IOwnersRepository Repository { get; }
    private INavigator Nav { get; }

    public OwnersViewModel(IOwnersRepository repository, INavigator nav)
    {
        this.Repository = repository;
        this.Nav = nav;
    }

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
        await this.Nav.NavigateToAsync($"/owners/{owner.Id.Value}/edit");
    }

    /// <summary>
    /// Refreshes the list after returning from a child page on the UI thread, keeping the current
    /// search term and filters owned by this view model.
    /// </summary>
    public Task RefreshPreservingDraftAsync() => this.Search();

    public async Task Search()
    {
        var generation = Interlocked.Increment(ref this.searchGeneration);
        var searchTerm = this.SearchTerm;
        var owners = await Task.Run(() => this.Repository.SearchOwner(searchTerm));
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

    public Task OpenOwnerProfile(long ownerId) => this.Nav.NavigateToAsync($"/owners/{ownerId}");
}

public record OwnerListItem(long Id, string DisplayName);
