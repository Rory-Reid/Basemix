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

    public List<RatSearchResult> RatsList { get; private set; } = new();

    public string? SearchTerm { get; set; }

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
        this.RatsList = await this.Repository.SearchRat(
            this.SearchTerm,
            this.Filter.RatsHideDeceased ? false : null,
            this.Filter.RatsHideUnowned ? true : null);
    }
}
