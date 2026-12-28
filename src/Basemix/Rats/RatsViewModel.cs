using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Rats;

public class RatsViewModel : ObservableObject, IInitializableViewModel
{
    public IRatsRepository Repository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;
    public FilterContext Filter { get; set; } = null!;

    private List<RatSearchResult> ratsList = new();
    private List<RatListItem> ratListItems = new();
    private string? searchTerm;

    public List<RatSearchResult> RatsList
    {
        get => this.ratsList;
        private set => this.SetProperty(ref this.ratsList, value);
    }

    public List<RatListItem> RatListItems
    {
        get => this.ratListItems;
        private set => this.SetProperty(ref this.ratListItems, value);
    }

    public string? SearchTerm
    {
        get => this.searchTerm;
        set => this.SetProperty(ref this.searchTerm, value);
    }

    public async Task InitializeAsync()
    {
        await this.Search();
    }

    public void OpenRatProfile(long ratId)
    {
        this.Nav.NavigateTo($"/rats/{ratId}");
    }

    public async Task CreateRat()
    {
        var rat = await Rat.Create(this.Repository);
        this.Nav.NavigateTo($"/rats/{rat.Id.Value}/edit");
    }

    public async Task Search()
    {
        var results = await this.Repository.SearchRat(
            this.SearchTerm,
            this.Filter.RatsHideDeceased ? false : null,
            this.Filter.RatsHideUnowned ? true : null);
        this.RatsList = results;
        this.RatListItems = results.Select(result => new RatListItem(result)).ToList();
    }
}

public record RatListItem(long Id, string Name, string Subtitle)
{
    public RatListItem(RatSearchResult result)
        : this(
            result.Id.IsAnonymous ? 0 : result.Id.Value,
            string.IsNullOrWhiteSpace(result.Name) ? "Unnamed rat" : result.Name!.Trim(),
            BuildSubtitle(result))
    {
    }

    public bool HasSubtitle => !string.IsNullOrEmpty(this.Subtitle);

    private static string BuildSubtitle(RatSearchResult result)
    {
        var parts = new List<string>();
        if (result.Sex != null)
        {
            parts.Add(result.Sex.ToString()!);
        }

        if (result.DateOfBirth is { } dob)
        {
            parts.Add($"Born {dob:d MMM yyyy}");
        }

        return string.Join(" · ", parts);
    }
}
