using System.Collections.ObjectModel;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;

namespace Basemix.Rats;

public class RatsViewModel : PageViewModel, IInitializableViewModel, IDraftPreservingViewModel
{
    private IRatsRepository Repository { get; }
    private INavigator Nav { get; }
    public FilterContext Filter { get; }

    public RatsViewModel(IRatsRepository repository, FilterContext filter, INavigator nav)
    {
        this.Repository = repository;
        this.Filter = filter;
        this.Nav = nav;
    }

    private List<RatSearchResult> ratsList = new();
    private ObservableCollection<RatListItem> ratListItems = new();
    private string? searchTerm;
    private int searchGeneration;

    public List<RatSearchResult> RatsList
    {
        get => this.ratsList;
        private set => this.SetProperty(ref this.ratsList, value);
    }

    public ObservableCollection<RatListItem> RatListItems
    {
        get => this.ratListItems;
        private set => this.SetProperty(ref this.ratListItems, value);
    }

    public string? SearchTerm
    {
        get => this.searchTerm;
        set => this.SetProperty(ref this.searchTerm, value);
    }

    /// <summary>
    /// Observable view of the shared filter context. Mirrors <see cref="FilterContext.RatsHideDeceased"/>
    /// so native switches can bind without resetting BindingContext.
    /// </summary>
    public bool HideDeceased
    {
        get => this.Filter.RatsHideDeceased;
        set
        {
            if (this.Filter.RatsHideDeceased == value)
            {
                return;
            }

            this.Filter.RatsHideDeceased = value;
            this.OnPropertyChanged();
        }
    }

    public bool HideUnowned
    {
        get => this.Filter.RatsHideUnowned;
        set
        {
            if (this.Filter.RatsHideUnowned == value)
            {
                return;
            }

            this.Filter.RatsHideUnowned = value;
            this.OnPropertyChanged();
        }
    }

    public async Task InitializeAsync()
    {
        await this.Search();
    }

    public Task OpenRatProfile(long ratId) => this.Nav.NavigateToAsync($"/rats/{ratId}");

    public async Task CreateRat()
    {
        var rat = await Rat.Create(this.Repository);
        await this.Nav.NavigateToAsync($"/rats/{rat.Id.Value}/edit");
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
        var hideDeceased = this.HideDeceased;
        var hideUnowned = this.HideUnowned;
        var results = await Task.Run(() => this.Repository.SearchRat(
            searchTerm, hideDeceased ? false : null, hideUnowned ? true : null));
        if (generation != Volatile.Read(ref this.searchGeneration))
        {
            return;
        }

        this.RatsList = results;
        this.RatListItems = new ObservableCollection<RatListItem>(
            results.Select(result => new RatListItem(result)));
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
            parts.Add($"Born {DateDisplay.FormatDate(dob)}");
        }

        return string.Join(" · ", parts);
    }
}
