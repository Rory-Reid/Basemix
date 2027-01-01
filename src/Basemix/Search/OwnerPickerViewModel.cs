using System.Collections.ObjectModel;
using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;

namespace Basemix.Search;

public class OwnerPickerViewModel : PageViewModel, IInitializableViewModel
{
    private IOwnersRepository Repository { get; }

    public OwnerPickerViewModel(IOwnersRepository repository) => this.Repository = repository;

    public OwnerPickerRequest Request { get; set; } = new();

    private string? searchTerm;
    private List<OwnerSearchResult> results = new();
    private ObservableCollection<OwnerPickerItem> resultItems = new();
    private int searchGeneration;

    public string? SearchTerm
    {
        get => this.searchTerm;
        set => this.SetProperty(ref this.searchTerm, value);
    }

    public List<OwnerSearchResult> Results
    {
        get => this.results;
        private set => this.SetProperty(ref this.results, value);
    }

    public ObservableCollection<OwnerPickerItem> ResultItems
    {
        get => this.resultItems;
        private set => this.SetProperty(ref this.resultItems, value);
    }

    public async Task InitializeAsync()
    {
        this.SearchTerm = this.Request.SearchTerm;
        await this.Search();
    }

    public async Task Search()
    {
        var generation = Interlocked.Increment(ref this.searchGeneration);
        var searchTerm = this.SearchTerm;
        var results = await Task.Run(() => this.Repository.SearchOwner(searchTerm));
        if (generation != Volatile.Read(ref this.searchGeneration))
        {
            return;
        }

        this.Results = results;
        this.ResultItems = new ObservableCollection<OwnerPickerItem>(
            results.Select(result => new OwnerPickerItem(result)));
    }
}
