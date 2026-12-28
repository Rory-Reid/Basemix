using Basemix.Lib.Identity;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Litters;

public class LittersViewModel : ObservableObject, IInitializableViewModel
{
    public ILittersRepository Repository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;
    public FilterContext Filter { get; set; } = null!;

    public List<LitterOverview> LitterList { get; private set; } = new();

    private List<LitterListItem> litterItems = new();
    public List<LitterListItem> LitterItems
    {
        get => this.litterItems;
        private set => this.SetProperty(ref this.litterItems, value);
    }

    public async Task InitializeAsync()
    {
        await this.Search();
    }

    public void OpenLitterProfile(long litterId)
    {
        this.Nav.NavigateTo($"/litters/{litterId}");
    }

    public async Task CreateLitter()
    {
        var litter = await Litter.Create(this.Repository);
        this.Nav.NavigateTo($"/litters/{litter.Id.Value}/edit");
    }

    public async Task Search()
    {
        var litters = await this.Repository.SearchLitters(
            this.Filter.LittersShowOnlyBredByMe ? true : null);
        this.LitterList = litters;
        this.LitterItems = litters
            .Select(litter => new LitterListItem(
                TryGetId(litter.Id),
                litter.LitterName,
                BuildDetails(litter)))
            .ToList();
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
            ? $"Born {date:dd MMM yyyy}"
            : "Date of birth unknown";
        return $"{born} · {litter.OffspringCount} offspring";
    }
}

public record LitterListItem(long Id, string Name, string Details);
