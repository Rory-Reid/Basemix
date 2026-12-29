using System.Collections.ObjectModel;
using Basemix.Lib;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;

namespace Basemix.Litters;

public class LitterProfileViewModel : PageViewModel, IInitializableViewModel
{
    private ILittersRepository Repository { get; }
    private IRatsRepository RatsRepository { get; }
    private INavigator Nav { get; }
    public NowDateOnly Now { get; }
    private LitterEstimator Estimator { get; }

    public LitterProfileViewModel(
        ILittersRepository repository,
        IRatsRepository ratsRepository,
        INavigator nav,
        NowDateOnly now,
        LitterEstimator estimator)
    {
        this.Repository = repository;
        this.RatsRepository = ratsRepository;
        this.Nav = nav;
        this.Now = now;
        this.Estimator = estimator;
    }

    public long Id { get; set; }

    private bool litterLoaded;
    private Litter litter = null!;
    private Estimation estimates = null!;
    private bool showRatSearch;
    private Sex? ratSearchSex;
    private bool? ratSearchIsAssignedToLitter;
    private string ratSearchTerm = string.Empty;
    private List<RatSearchResult> ratSearchResults = new();
    private ObservableCollection<LitterOffspringItem> offspringItems = new();
    private LitterProfileDisplay display = LitterProfileDisplay.Empty;
    private string? statusMessage;

    public bool LitterLoaded
    {
        get => this.litterLoaded;
        private set
        {
            if (this.SetProperty(ref this.litterLoaded, value))
            {
                this.NotifyParentProperties();
            }
        }
    }

    public Litter Litter
    {
        get => this.litter;
        private set
        {
            if (this.SetProperty(ref this.litter, value))
            {
                this.NotifyParentProperties();
            }
        }
    }

    public Estimation Estimates
    {
        get => this.estimates;
        private set => this.SetProperty(ref this.estimates, value);
    }

    public bool ShowRatSearch
    {
        get => this.showRatSearch;
        set => this.SetProperty(ref this.showRatSearch, value);
    }

    public Sex? RatSearchSex
    {
        get => this.ratSearchSex;
        set => this.SetProperty(ref this.ratSearchSex, value);
    }

    public bool? RatSearchIsAssignedToLitter
    {
        get => this.ratSearchIsAssignedToLitter;
        set => this.SetProperty(ref this.ratSearchIsAssignedToLitter, value);
    }

    public string RatSearchTerm
    {
        get => this.ratSearchTerm;
        set => this.SetProperty(ref this.ratSearchTerm, value);
    }

    public List<RatSearchResult> RatSearchResults
    {
        get => this.ratSearchResults;
        set => this.SetProperty(ref this.ratSearchResults, value);
    }

    public Func<RatSearchResult, Task> SetResult { get; set; } = _ => Task.CompletedTask;

    public ObservableCollection<LitterOffspringItem> OffspringItems
    {
        get => this.offspringItems;
        private set
        {
            if (this.SetProperty(ref this.offspringItems, value))
            {
                this.OnPropertyChanged(nameof(this.ShowNoOffspring));
            }
        }
    }

    public LitterProfileDisplay Display
    {
        get => this.display;
        private set
        {
            if (this.SetProperty(ref this.display, value))
            {
                this.OnPropertyChanged(nameof(this.ShowLitterContent));
                this.OnPropertyChanged(nameof(this.ShowLitterNotFound));
                this.OnPropertyChanged(nameof(this.ShowNoOffspring));
            }
        }
    }

    public string? StatusMessage
    {
        get => this.statusMessage;
        private set => this.SetProperty(ref this.statusMessage, value);
    }

    public bool ShowLitterContent => this.HasCompletedLoad && !this.IsLoading && this.Display.ShowContent;
    public bool ShowLitterNotFound => this.HasCompletedLoad && !this.IsLoading && this.Display.ShowNotFound;

    protected override void OnPageLoadStateChanged()
    {
        this.OnPropertyChanged(nameof(this.ShowLitterContent));
        this.OnPropertyChanged(nameof(this.ShowLitterNotFound));
    }
    public bool ShowNoOffspring => this.OffspringItems.Count == 0;

    public bool HasDam => this.LitterLoaded && this.Litter?.DamId != null;
    public bool HasDamName => !string.IsNullOrEmpty(this.Litter?.DamName);
    public bool HasSire => this.LitterLoaded && this.Litter?.SireId != null;
    public bool HasSireName => !string.IsNullOrEmpty(this.Litter?.SireName);

    public async Task InitializeAsync()
    {
        var storedLitter = await this.Repository.GetLitter(this.Id);
        if (storedLitter == null)
        {
            this.LitterLoaded = false;
            this.Litter = null!;
            this.Estimates = null!;
            this.OffspringItems = new ObservableCollection<LitterOffspringItem>();
            this.Display = LitterProfileDisplay.NotFound;
            return;
        }

        this.Litter = storedLitter;
        this.Estimates = await this.Estimator.EstimateFor(this.Litter);
        this.LitterLoaded = true;
        this.RefreshPresentation();
    }

    private void RefreshPresentation()
    {
        if (!this.LitterLoaded || this.Litter == null)
        {
            this.OffspringItems = new ObservableCollection<LitterOffspringItem>();
            this.Display = LitterProfileDisplay.NotFound;
            return;
        }

        var items = this.Litter.Offspring.Select(offspring => new LitterOffspringItem(offspring)).ToList();
        this.OffspringItems = new ObservableCollection<LitterOffspringItem>(items);
        var estimates = this.Estimates ?? new Estimation();
        var showEstimates = this.Now is not null && estimates.IsRelevant(this.Now);
        this.Display = LitterProfileDisplay.Create(this.Litter, estimates, showEstimates, items.Count);
        this.NotifyParentProperties();
    }

    private void NotifyParentProperties()
    {
        this.OnPropertyChanged(nameof(this.HasDam));
        this.OnPropertyChanged(nameof(this.HasDamName));
        this.OnPropertyChanged(nameof(this.HasSire));
        this.OnPropertyChanged(nameof(this.HasSireName));
    }

    public Task OpenRatProfile(long ratId) => this.Nav.NavigateToAsync($"/rats/{ratId}");

    public Task Edit() => this.Nav.NavigateToAsync($"/litters/{this.Id}/edit");

    public string LitterName() => this.Litter is null ? "Anonymous litter" : LitterNames.DisplayName(this.Litter);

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

        this.RefreshPresentation();
        await this.Nav.NavigateToAsync($"/rats/{rat.Id.Value}/edit");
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
        this.RefreshPresentation();
        await this.Nav.NavigateToAsync($"/rats/{rat.Id.Value}/edit");
    }

    public void OpenDamSearch()
    {
        this.RatSearchResults = new List<RatSearchResult>();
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
        var result = await this.Litter.SetDam(this.Repository, rat);
        this.StatusMessage = result == LitterAddResult.Success ? "Dam assigned." : null;
        this.RefreshPresentation();
    }

    public void OpenSireSearch()
    {
        this.RatSearchResults = new List<RatSearchResult>();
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
        var result = await this.Litter.SetSire(this.Repository, rat);
        this.StatusMessage = result == LitterAddResult.Success ? "Sire assigned." : null;
        this.RefreshPresentation();
    }

    public void OpenOffspringSearch()
    {
        this.RatSearchResults = new List<RatSearchResult>();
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
        this.StatusMessage = "Offspring added.";
        this.RefreshPresentation();
    }

    public async Task Search()
    {
        this.RatSearchResults = (await this.RatsRepository.SearchRat(
            this.RatSearchTerm,
            sex: this.RatSearchSex,
            isAssignedToLitter: false)).ToList();
    }
}
