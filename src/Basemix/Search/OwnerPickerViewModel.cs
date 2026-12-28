using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Search;

public class OwnerPickerViewModel : ObservableObject, IInitializableViewModel
{
    public IOwnersRepository Repository { get; set; } = null!;
    public OwnerPickerRequest Request { get; set; } = new();

    private string? searchTerm;
    private List<OwnerSearchResult> results = new();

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

    public async Task InitializeAsync()
    {
        this.SearchTerm = this.Request.SearchTerm;
        await this.Search();
    }

    public async Task Search()
    {
        this.Results = await this.Repository.SearchOwner(this.SearchTerm);
    }
}
