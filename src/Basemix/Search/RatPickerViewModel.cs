using System.Collections.ObjectModel;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;

namespace Basemix.Search;

public class RatPickerViewModel : PageViewModel, IInitializableViewModel
{
    private IRatsRepository Repository { get; }

    public RatPickerViewModel(IRatsRepository repository) => this.Repository = repository;

    public RatPickerRequest Request { get; set; } = new("Find a rat");

    private string? searchTerm;
    private List<RatSearchResult> results = new();
    private ObservableCollection<RatPickerItem> resultItems = new();
    private int searchGeneration;

    public string? SearchTerm
    {
        get => this.searchTerm;
        set => this.SetProperty(ref this.searchTerm, value);
    }

    public List<RatSearchResult> Results
    {
        get => this.results;
        private set => this.SetProperty(ref this.results, value);
    }

    public ObservableCollection<RatPickerItem> ResultItems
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
        var request = this.Request;
        var results = await Task.Run(() => this.Repository.SearchRat(
            searchTerm, sex: request.Sex, isAssignedToLitter: request.IsAssignedToLitter));
        if (generation != Volatile.Read(ref this.searchGeneration))
        {
            return;
        }

        this.Results = results;
        this.ResultItems = new ObservableCollection<RatPickerItem>(
            results.Select(result => new RatPickerItem(result)));
    }
}
