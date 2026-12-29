using System.Collections.ObjectModel;
using Basemix.Lib.Identity;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Shared;

namespace Basemix.Litters;

public class LittersViewModel : PageViewModel, IInitializableViewModel, IDraftPreservingViewModel
{
    private ILittersRepository Repository { get; }
    private INavigator Nav { get; }
    public FilterContext Filter { get; }

    public LittersViewModel(ILittersRepository repository, FilterContext filter, INavigator nav)
    {
        this.Repository = repository;
        this.Filter = filter;
        this.Nav = nav;
    }

    private List<LitterOverview> litterList = new();
    private ObservableCollection<LitterListItem> litterItems = new();

    public List<LitterOverview> LitterList
    {
        get => this.litterList;
        private set => this.SetProperty(ref this.litterList, value);
    }

    private int searchGeneration;

    public ObservableCollection<LitterListItem> LitterItems
    {
        get => this.litterItems;
        private set => this.SetProperty(ref this.litterItems, value);
    }

    /// <summary>
    /// Observable view of the shared filter context. Mirrors <see cref="FilterContext.LittersShowOnlyBredByMe"/>
    /// so native switches can bind without resetting BindingContext.
    /// </summary>
    public bool BredByMe
    {
        get => this.Filter.LittersShowOnlyBredByMe;
        set
        {
            if (this.Filter.LittersShowOnlyBredByMe == value)
            {
                return;
            }

            this.Filter.LittersShowOnlyBredByMe = value;
            this.OnPropertyChanged();
        }
    }

    public async Task InitializeAsync()
    {
        await this.Search();
    }

    public Task OpenLitterProfile(long litterId) => this.Nav.NavigateToAsync($"/litters/{litterId}");

    public async Task CreateLitter()
    {
        var litter = await Litter.Create(this.Repository);
        await this.Nav.NavigateToAsync($"/litters/{litter.Id.Value}/edit");
    }

    /// <summary>
    /// Refreshes the list after returning from a child page on the UI thread, keeping the current
    /// search term and filters owned by this view model.
    /// </summary>
    public Task RefreshPreservingDraftAsync() => this.Search();

    public async Task Search()
    {
        var generation = Interlocked.Increment(ref this.searchGeneration);
        var litters = await Task.Run(() => this.Repository.SearchLitters(
            this.Filter.LittersShowOnlyBredByMe ? true : null));
        if (generation != Volatile.Read(ref this.searchGeneration))
        {
            return;
        }

        this.LitterList = litters;
        this.LitterItems = new ObservableCollection<LitterListItem>(
            litters.Select(litter => new LitterListItem(
                TryGetId(litter.Id),
                litter.LitterName,
                BuildDetails(litter))));
    }

    private static long TryGetId(LitterIdentity id)
    {
        try
        {
            return id.Value;
        }
        catch (NoIdentityException)
        {
            return 0;
        }
    }

    private static string BuildDetails(LitterOverview litter)
    {
        var born = litter.DateOfBirth is { } date
            ? $"Born {DateDisplay.FormatDate(date)}"
            : "Date of birth unknown";
        return $"{born} · {litter.OffspringCount} offspring";
    }
}

public record LitterListItem(long Id, string Name, string Details)
{
    public bool HasDetails => !string.IsNullOrEmpty(this.Details);
}
