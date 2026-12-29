using System.Collections.ObjectModel;
using System.ComponentModel;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;

namespace Basemix.Litters;

public class EditLitterViewModel : ConfirmingViewModel, IInitializableViewModel, IDraftPreservingViewModel
{
    private ILittersRepository Repository { get; }
    private IRatsRepository RatsRepository { get; }
    private INavigator Nav { get; }

    public long Id { get; set; }

    private bool litterLoaded;
    private Litter litter = null!;
    private LitterForm litterForm = new();
    private EditLitterDisplay display = EditLitterDisplay.Empty;
    private ObservableCollection<LitterOffspringItem> offspringItems = new();
    private bool showRatSearch;
    private Sex? ratSearchSex;
    private bool? ratSearchIsAssignedToLitter;
    private string ratSearchTerm = string.Empty;
    private List<RatSearchResult> ratSearchResults = new();
    private bool mirroringForm;
    private string? statusMessage;

    public EditLitterViewModel(ILittersRepository repository, IRatsRepository ratsRepository, INavigator nav)
    {
        this.Repository = repository;
        this.RatsRepository = ratsRepository;
        this.Nav = nav;
        this.litterForm.PropertyChanged += this.OnLitterFormPropertyChanged;
    }

    public bool LitterLoaded
    {
        get => this.litterLoaded;
        private set
        {
            if (this.SetProperty(ref this.litterLoaded, value))
            {
                this.OnPropertyChanged(nameof(this.ShowLitterContent));
                this.OnPropertyChanged(nameof(this.ShowLitterNotFound));
                this.NotifyParentProperties();
            }
        }
    }

    public Litter Litter
    {
        get => this.litter;
        set
        {
            if (this.SetProperty(ref this.litter, value))
            {
                this.NotifyParentProperties();
            }
        }
    }

    public LitterForm LitterForm
    {
        get => this.litterForm;
        set
        {
            if (ReferenceEquals(this.litterForm, value))
            {
                return;
            }

            this.litterForm.PropertyChanged -= this.OnLitterFormPropertyChanged;
            this.SetProperty(ref this.litterForm, value);
            value.PropertyChanged += this.OnLitterFormPropertyChanged;
        }
    }

    public EditLitterDisplay Display
    {
        get => this.display;
        private set => this.SetProperty(ref this.display, value);
    }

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

    public bool ShowLitterContent => this.HasCompletedLoad && !this.IsLoading && this.LitterLoaded;
    public bool ShowLitterNotFound => this.HasCompletedLoad && !this.IsLoading && !this.LitterLoaded;

    protected override void OnPageLoadStateChanged()
    {
        this.OnPropertyChanged(nameof(this.ShowLitterContent));
        this.OnPropertyChanged(nameof(this.ShowLitterNotFound));
    }
    public bool ShowNoOffspring => this.OffspringItems.Count == 0;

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


    private string? errorMessage;

    public string? ErrorMessage
    {
        get => this.errorMessage;
        private set
        {
            if (this.SetProperty(ref this.errorMessage, value))
            {
                this.OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrEmpty(this.ErrorMessage);
    public string? StatusMessage
    {
        get => this.statusMessage;
        private set => this.SetProperty(ref this.statusMessage, value);
    }

    public bool HasDam => this.LitterLoaded && this.Litter?.DamId != null;
    public bool HasDamName => !string.IsNullOrEmpty(this.Litter?.DamName);
    public bool HasSire => this.LitterLoaded && this.Litter?.SireId != null;
    public bool HasSireName => !string.IsNullOrEmpty(this.Litter?.SireName);

    public async Task InitializeAsync()
    {
        var litter = await this.Repository.GetLitter(this.Id);
        if (litter == null)
        {
            this.LitterLoaded = false;
            this.Litter = null!;
            this.LitterForm = new LitterForm();
            this.OffspringItems = new ObservableCollection<LitterOffspringItem>();
            this.Display = EditLitterDisplay.Empty;
            this.NotifyParentProperties();
            return;
        }

        this.Litter = litter;
        this.LitterLoaded = true;
        this.LitterForm = CreateForm(litter);
        this.RefreshPresentation();
    }

    /// <summary>
    /// Reloads related data (parents and offspring) after returning from child navigation while
    /// keeping the user's in-progress form edits.
    /// </summary>
    public async Task RefreshPreservingDraftAsync()
    {
        var draft = this.LitterLoaded ? EditLitterDraft.Capture(this.LitterForm) : null;
        await this.InitializeAsync();
        if (draft == null || !this.LitterLoaded)
        {
            return;
        }

        this.mirroringForm = true;
        try
        {
            draft.ApplyTo(this.LitterForm);
        }
        finally
        {
            this.mirroringForm = false;
        }

        draft.ApplyTo(this.Litter);
    }

    private static LitterForm CreateForm(Litter litter) => new()
    {
        Name = litter.Name,
        BredByMe = litter.BredByMe,
        DateOfPairing = litter.DateOfPairing,
        DateOfBirth = litter.DateOfBirth,
        Stillborn = litter.Stillborn,
        Notes = litter.Notes
    };

    private void OnLitterFormPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (this.mirroringForm || !this.LitterLoaded || this.Litter == null)
        {
            return;
        }

        this.ErrorMessage = null;

        switch (e.PropertyName)
        {
            case nameof(LitterForm.Name):
                this.Litter.Name = this.LitterForm.Name;
                break;
            case nameof(LitterForm.BredByMe):
                this.Litter.BredByMe = this.LitterForm.BredByMe;
                break;
            case nameof(LitterForm.DateOfPairing):
                this.Litter.DateOfPairing = this.LitterForm.DateOfPairing;
                break;
            case nameof(LitterForm.DateOfBirth):
                this.Litter.DateOfBirth = this.LitterForm.DateOfBirth;
                break;
            case nameof(LitterForm.Stillborn):
                this.Litter.Stillborn = this.LitterForm.Stillborn;
                break;
            case nameof(LitterForm.Notes):
                this.Litter.Notes = this.LitterForm.Notes;
                break;
        }
    }

    private void RefreshPresentation()
    {
        if (!this.LitterLoaded || this.Litter == null)
        {
            this.OffspringItems = new ObservableCollection<LitterOffspringItem>();
            this.Display = EditLitterDisplay.Empty;
            return;
        }

        this.Display = EditLitterDisplay.Create(this.Litter);
        this.OffspringItems = new ObservableCollection<LitterOffspringItem>(
            this.Litter.Offspring.Select(offspring => new LitterOffspringItem(offspring)));
        this.NotifyParentProperties();
    }

    private void NotifyParentProperties()
    {
        this.OnPropertyChanged(nameof(this.HasDam));
        this.OnPropertyChanged(nameof(this.HasDamName));
        this.OnPropertyChanged(nameof(this.HasSire));
        this.OnPropertyChanged(nameof(this.HasSireName));
    }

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

    public async Task RemoveParent(Sex sex)
    {
        await (sex switch
        {
            Sex.Buck => this.Litter.RemoveSire(this.Repository),
            Sex.Doe => this.Litter.RemoveDam(this.Repository),
            _ => throw new ArgumentOutOfRangeException(nameof(sex))
        });

        this.StatusMessage = sex == Sex.Buck ? "Sire removed." : "Dam removed.";
        this.RefreshPresentation();
    }

    public async Task AddOffspring()
    {
        await this.Litter.Save(this.Repository);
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

    public Task EditOffspring(long ratId) => this.Nav.NavigateToAsync($"/rats/{ratId}/edit");

    public Task EditRat(long ratId) => this.EditOffspring(ratId);

    public async Task Search()
    {
        this.RatSearchResults = await this.RatsRepository.SearchRat(
            this.RatSearchTerm,
            sex: this.RatSearchSex,
            isAssignedToLitter: this.RatSearchIsAssignedToLitter);
    }

    public void OpenDamSearch()
    {
        this.RatSearchResults = new List<RatSearchResult>();
        this.RatSearchTerm = string.Empty;
        this.RatSearchSex = Sex.Doe;
        this.RatSearchIsAssignedToLitter = null;
        this.SetResult = async (rat) =>
        {
            await this.AssignDam(rat);
            this.ShowRatSearch = false;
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
        };
        this.ShowRatSearch = true;
    }

    public async Task AddExistingOffspring(RatSearchResult rat)
    {
        await this.Litter.AddOffspring(this.Repository, rat);
        if (this.Litter.DateOfBirth == null && rat.DateOfBirth != null)
        {
            this.Litter.DateOfBirth = rat.DateOfBirth;
            this.LitterForm.DateOfBirth = rat.DateOfBirth;
            await this.Litter.Save(this.Repository);
        }

        this.StatusMessage = "Offspring added.";
        this.RefreshPresentation();
    }

    public async Task Save()
    {
        if (!this.LitterForm.IsStillbornValid)
        {
            this.ErrorMessage = "Stillborn must be a whole number of 0 or more.";
            return;
        }

        this.ErrorMessage = null;
        await this.Litter.Save(this.Repository);
        await this.Nav.BackAsync();
    }

    public ConfirmationPrompt DeleteLitterPrompt => new(
        "Delete litter?",
        $"This will permanently delete {this.LitterName()}. Any offspring will be kept but will no " +
        "longer be attached to this litter. This cannot be undone.",
        "Delete litter");

    public void RequestDeleteLitter() => this.RequestConfirmation(this.DeleteLitterPrompt, this.Delete);

    public async Task Delete()
    {
        await this.Repository.DeleteLitter(this.Litter.Id);
        await this.Nav.NavigateToAsync("/litters");
    }

    public ConfirmationPrompt RemoveParentPrompt(Sex sex)
    {
        var (role, name) = sex switch
        {
            Sex.Buck => ("sire", this.Litter.SireName),
            Sex.Doe => ("dam", this.Litter.DamName),
            _ => throw new ArgumentOutOfRangeException(nameof(sex))
        };
        var parent = string.IsNullOrWhiteSpace(name) ? $"the {role}" : $"\"{name}\"";
        return new ConfirmationPrompt(
            $"Remove {role}?",
            $"This will remove {parent} as the {role} of this litter. The rat itself will not be deleted.",
            $"Remove {role}");
    }

    public void RequestRemoveParent(Sex sex) =>
        this.RequestConfirmation(this.RemoveParentPrompt(sex), () => this.RemoveParent(sex));

    public ConfirmationPrompt RemoveOffspringPrompt(Offspring rat)
    {
        var name = string.IsNullOrWhiteSpace(rat.Name) ? "this offspring" : $"\"{rat.Name}\"";
        return new ConfirmationPrompt(
            "Remove from litter?",
            $"This will remove {name} from this litter. The rat itself will not be deleted.",
            "Remove from litter");
    }

    public void RequestRemoveOffspring(Offspring rat) =>
        this.RequestConfirmation(this.RemoveOffspringPrompt(rat), () => this.RemoveOffspring(rat));

    public async Task RemoveOffspring(Offspring rat)
    {
        await this.Litter.RemoveOffspring(this.Repository, rat.Id);
        this.StatusMessage = "Offspring removed.";
        this.RefreshPresentation();
    }

    private sealed record EditLitterDraft(
        string? Name,
        bool BredByMe,
        DateOnly? DateOfPairing,
        DateOnly? DateOfBirth,
        int Stillborn,
        string? StillbornText,
        string? Notes)
    {
        public static EditLitterDraft Capture(LitterForm form) => new(
            form.Name,
            form.BredByMe,
            form.DateOfPairing,
            form.DateOfBirth,
            form.Stillborn,
            form.StillbornText,
            form.Notes);

        public void ApplyTo(LitterForm form)
        {
            form.Name = this.Name;
            form.BredByMe = this.BredByMe;
            form.DateOfPairing = this.DateOfPairing;
            form.DateOfBirth = this.DateOfBirth;
            form.Stillborn = this.Stillborn;
            form.StillbornText = this.StillbornText;
            form.Notes = this.Notes;
        }

        public void ApplyTo(Litter litter)
        {
            litter.Name = this.Name;
            litter.BredByMe = this.BredByMe;
            litter.DateOfPairing = this.DateOfPairing;
            litter.DateOfBirth = this.DateOfBirth;
            litter.Stillborn = this.Stillborn;
            litter.Notes = this.Notes;
        }
    }
}

public class LitterForm : ObservableViewModel
{
    private string? name;
    private bool bredByMe;
    private DateOnly? dateOfPairing;
    private DateOnly? dateOfBirth;
    private int stillborn;
    private string? stillbornText = "0";
    private bool syncingStillborn;
    private string? notes;

    public string? Name
    {
        get => this.name;
        set => this.SetProperty(ref this.name, value);
    }

    public bool BredByMe
    {
        get => this.bredByMe;
        set => this.SetProperty(ref this.bredByMe, value);
    }

    public DateOnly? DateOfPairing
    {
        get => this.dateOfPairing;
        set => this.SetProperty(ref this.dateOfPairing, value);
    }

    public DateOnly? DateOfBirth
    {
        get => this.dateOfBirth;
        set => this.SetProperty(ref this.dateOfBirth, value);
    }

    public int Stillborn
    {
        get => this.stillborn;
        set
        {
            if (!this.SetProperty(ref this.stillborn, value) || this.syncingStillborn)
            {
                return;
            }

            this.syncingStillborn = true;
            this.StillbornText = value.ToString();
            this.syncingStillborn = false;
        }
    }

    public string? StillbornText
    {
        get => this.stillbornText;
        set
        {
            if (!this.SetProperty(ref this.stillbornText, value))
            {
                return;
            }

            if (this.syncingStillborn)
            {
                return;
            }

            if (int.TryParse(value, out var parsed) && parsed >= 0)
            {
                this.syncingStillborn = true;
                this.Stillborn = parsed;
                this.syncingStillborn = false;
            }

            this.OnPropertyChanged(nameof(this.IsStillbornValid));
        }
    }

    public bool IsStillbornValid => int.TryParse(this.StillbornText, out var parsed) && parsed >= 0;

    public string? Notes
    {
        get => this.notes;
        set => this.SetProperty(ref this.notes, value);
    }
}
