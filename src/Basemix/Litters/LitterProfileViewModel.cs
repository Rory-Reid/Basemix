using Basemix.Lib;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Litters;

public class LitterProfileViewModel : ObservableObject, IInitializableViewModel
{
    public ILittersRepository Repository { get; set; } = null!;
    public IRatsRepository RatsRepository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;
    public NowDateOnly Now { get; set; } = null!;
    public LitterEstimator Estimator { get; set; } = null!;

    public long Id { get; set; }

    public bool LitterLoaded { get; private set; }
    public Litter Litter { get; private set; } = null!;
    public Estimation Estimates { get; private set; } = null!;

    public bool ShowRatSearch { get; set; }
    public Sex? RatSearchSex { get; set; }
    public bool? RatSearchIsAssignedToLitter { get; set; }
    public string RatSearchTerm { get; set; } = string.Empty;
    public List<RatSearchResult> RatSearchResults { get; set; } = new();
    public Func<RatSearchResult, Task> SetResult { get; set; } = _ => Task.CompletedTask;

    public bool HasDam => this.Litter.DamId != null;
    public bool HasDamName => !string.IsNullOrEmpty(this.Litter.DamName);
    public bool HasSire => this.Litter.SireId != null;
    public bool HasSireName => !string.IsNullOrEmpty(this.Litter.SireName);

    public async Task InitializeAsync()
    {
        var storedLitter = await this.Repository.GetLitter(this.Id);
        if (storedLitter == null)
        {
            return;
        }

        this.LitterLoaded = true;
        this.Litter = storedLitter;
        this.Estimates = await this.Estimator.EstimateFor(this.Litter);
    }

    public void OpenRatProfile(long ratId)
    {
        this.Nav.NavigateTo($"/rats/{ratId}");
    }

    public void Edit()
    {
        this.Nav.NavigateTo($"/litters/{this.Id}/edit");
    }

    public string LitterName() => LitterNames.DisplayName(this.Litter);

    public async Task AddParent(Sex sex)
    {
        var rat = await Rat.Create(this.RatsRepository);
        rat.Sex = sex;
        await rat.Save(this.RatsRepository);

        await (sex switch
        {
            Sex.Buck => this.Litter.SetSire(this.Repository, rat),
            Sex.Doe => this.Litter.SetDam(this.Repository, rat),
            _ => throw new ArgumentOutOfRangeException(nameof(sex))
        });

        this.Nav.NavigateTo($"/rats/{rat.Id.Value}/edit");
    }

    public async Task AddOffspring()
    {
        var rat = await Rat.Create(this.RatsRepository);
        if (this.Litter.DateOfBirth != null)
        {
            rat.DateOfBirth = this.Litter.DateOfBirth;
            await rat.Save(this.RatsRepository);
        }

        await this.Litter.AddOffspring(this.Repository, rat);
        this.Nav.NavigateTo($"/rats/{rat.Id.Value}/edit");
    }

    public void OpenDamSearch()
    {
        this.RatSearchResults.Clear();
        this.RatSearchTerm = string.Empty;
        this.RatSearchSex = Sex.Doe; // TODO implement
        this.RatSearchIsAssignedToLitter = null;
        this.SetResult = async (rat) =>
        {
            await this.AssignDam(rat);
            this.ShowRatSearch = false;
            this.SetResult = _ => Task.CompletedTask;
        };
        this.ShowRatSearch = true;
    }

    public async Task AssignDam(RatSearchResult rat)
    {
        await this.Litter.SetDam(this.Repository, rat);
    }

    public void OpenSireSearch()
    {
        this.RatSearchResults.Clear();
        this.RatSearchTerm = string.Empty;
        this.RatSearchSex = Sex.Buck;
        this.RatSearchIsAssignedToLitter = null;
        this.SetResult = async (rat) =>
        {
            await this.AssignSire(rat);
            this.ShowRatSearch = false;
            this.SetResult = _ => Task.CompletedTask;
        };
        this.ShowRatSearch = true;
    }

    public async Task AssignSire(RatSearchResult rat)
    {
        await this.Litter.SetSire(this.Repository, rat);
    }

    public void OpenOffspringSearch()
    {
        this.RatSearchResults.Clear();
        this.RatSearchTerm = string.Empty;
        this.RatSearchSex = null;
        this.RatSearchIsAssignedToLitter = false;
        this.SetResult = async (rat) =>
        {
            await this.AddExistingOffspring(rat);
            this.ShowRatSearch = false;
            this.SetResult = _ => Task.CompletedTask;
        };
        this.ShowRatSearch = true;
    }

    public async Task AddExistingOffspring(RatSearchResult rat)
    {
        await this.Litter.AddOffspring(this.Repository, rat);
    }

    public async Task Search()
    {
        this.RatSearchResults = await this.RatsRepository.SearchRat(this.RatSearchTerm, sex: this.RatSearchSex, isAssignedToLitter: false);
    }
}
