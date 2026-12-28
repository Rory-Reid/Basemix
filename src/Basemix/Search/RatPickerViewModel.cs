using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Search;

public class RatPickerViewModel : ObservableObject, IInitializableViewModel
{
    public IRatsRepository Repository { get; set; } = null!;
    public RatPickerRequest Request { get; set; } = new("Find a rat");

    private string? searchTerm;
    private List<RatSearchResult> results = new();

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

    public async Task InitializeAsync()
    {
        this.SearchTerm = this.Request.SearchTerm;
        await this.Search();
    }

    public async Task Search()
    {
        this.Results = await this.Repository.SearchRat(
            this.SearchTerm,
            sex: this.Request.Sex,
            isAssignedToLitter: this.Request.IsAssignedToLitter);
    }
}
