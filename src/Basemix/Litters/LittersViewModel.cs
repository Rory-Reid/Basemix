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
        this.LitterList = await this.Repository.SearchLitters(
            this.Filter.LittersShowOnlyBredByMe ? true : null);
    }
}
