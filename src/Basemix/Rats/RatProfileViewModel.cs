using System.Collections.ObjectModel;
using Basemix.Lib;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Media;
using Basemix.Lib.Media.Persistence;
using Basemix.Lib.Pedigrees;
using Basemix.Lib.Pedigrees.Persistence;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Lib.Settings.Persistence;
using Basemix.Pedigree;
using Basemix.Shared;

namespace Basemix.Rats;

public class RatProfileViewModel : PageViewModel, IInitializableViewModel
{
    private IRatsRepository Repository { get; }
    private ILittersRepository LittersRepository { get; }
    private IPedigreeRepository PedigreeRepository { get; }
    private IProfileRepository ProfileRepository { get; }
    private INavigator Nav { get; }
    private PedigreeSvgGenerator SvgGenerator { get; }
    private DateSpanToString DateSpanToString { get; }
    private RatAgeToString RatAgeToString { get; }
    private NowDateOnly NowDateOnly { get; }
    private ErrorContext ErrorContext { get; }
    private IHtmlPrinter HtmlPrinter { get; }
    private IMediaRepository MediaRepository { get; }

    public RatProfileViewModel(
        IRatsRepository repository,
        ILittersRepository littersRepository,
        IPedigreeRepository pedigreeRepository,
        IProfileRepository profileRepository,
        INavigator nav,
        PedigreeSvgGenerator svgGenerator,
        DateSpanToString dateSpanToString,
        RatAgeToString ratAgeToString,
        NowDateOnly nowDateOnly,
        ErrorContext errorContext,
        IHtmlPrinter htmlPrinter,
        IMediaRepository mediaRepository)
    {
        this.Repository = repository;
        this.LittersRepository = littersRepository;
        this.PedigreeRepository = pedigreeRepository;
        this.ProfileRepository = profileRepository;
        this.Nav = nav;
        this.SvgGenerator = svgGenerator;
        this.DateSpanToString = dateSpanToString;
        this.RatAgeToString = ratAgeToString;
        this.NowDateOnly = nowDateOnly;
        this.ErrorContext = errorContext;
        this.HtmlPrinter = htmlPrinter;
        this.MediaRepository = mediaRepository;
    }

    public long Id { get; set; }

    private bool ratLoaded;
    private bool pedigreeLoaded;
    private bool showPdfExport;
    private Rat rat = null!;
    private RatPhoto? photo;
    private bool photoMissing;
    private Node pedigree = null!;
    private PedigreeContext pedigreeContext = null!;
    private string? litterName;
    private bool? exportSuccess;
    private ObservableCollection<RatLitterSummary> litterSummaries = new();
    private RatProfileDisplay display = RatProfileDisplay.Empty;

    public bool RatLoaded
    {
        get => this.ratLoaded;
        private set
        {
            if (this.SetProperty(ref this.ratLoaded, value))
            {
                this.OnPropertyChanged(nameof(this.ShowRatContent));
                this.OnPropertyChanged(nameof(this.ShowRatNotFound));
            }
        }
    }

    public bool PedigreeLoaded
    {
        get => this.pedigreeLoaded;
        private set => this.SetProperty(ref this.pedigreeLoaded, value);
    }

    public bool ShowPdfExport
    {
        get => this.showPdfExport;
        set => this.SetProperty(ref this.showPdfExport, value);
    }

    public Rat Rat
    {
        get => this.rat;
        private set => this.SetProperty(ref this.rat, value);
    }

    public RatPhoto? Photo
    {
        get => this.photo;
        private set => this.SetProperty(ref this.photo, value);
    }

    public bool PhotoMissing
    {
        get => this.photoMissing;
        private set => this.SetProperty(ref this.photoMissing, value);
    }

    public Node Pedigree
    {
        get => this.pedigree;
        private set => this.SetProperty(ref this.pedigree, value);
    }

    public PedigreeAccordionViewModel PedigreeTree { get; } = new();

    public PedigreeContext PedigreeContext
    {
        get => this.pedigreeContext;
        set => this.SetProperty(ref this.pedigreeContext, value);
    }

    public int WeeksBeforeMonths { get; set; }

    public string? LitterName
    {
        get => this.litterName;
        set => this.SetProperty(ref this.litterName, value);
    }

    public bool? ExportSuccess
    {
        get => this.exportSuccess;
        set => this.SetProperty(ref this.exportSuccess, value);
    }

    public ObservableCollection<RatLitterSummary> LitterSummaries
    {
        get => this.litterSummaries;
        private set => this.SetProperty(ref this.litterSummaries, value);
    }

    public RatProfileDisplay Display
    {
        get => this.display;
        private set => this.SetProperty(ref this.display, value);
    }

    public bool ShowRatContent => this.HasCompletedLoad && !this.IsLoading && this.RatLoaded;
    public bool ShowRatNotFound => this.HasCompletedLoad && !this.IsLoading && !this.RatLoaded;

    protected override void OnPageLoadStateChanged()
    {
        this.OnPropertyChanged(nameof(this.ShowRatContent));
        this.OnPropertyChanged(nameof(this.ShowRatNotFound));
    }

    public string? RatAge
    {
        get
        {
            if (this.Rat.DateOfBirth == null)
            {
                return null;
            }

            var ageTo = this.Rat.DateOfDeath ?? this.NowDateOnly();
            return this.WeeksBeforeMonths > 0
                ? this.RatAgeToString(this.Rat.DateOfBirth.Value, ageTo, this.WeeksBeforeMonths)
                : this.DateSpanToString(this.Rat.DateOfBirth.Value, ageTo);
        }
    }

    /// <summary>
    /// Represents when a rat is considered senior in automatic calculations
    /// If this is true, it calls into question if the rat is still alive.
    /// </summary>
    public bool RatIsSenior
    {
        get
        {
            if (this.Rat.DateOfDeath != null)
            {
                return false;
            }

            var ratAge = this.Rat.Age(this.NowDateOnly);
            if (ratAge == null)
            {
                return false; // TODO test
            }

            return (ratAge >= TimeSpan.FromDays(365.25 * 3)) && (ratAge <= TimeSpan.FromDays(365.25 * 4));
        }
    }

    /// <summary>
    /// Represents when a rat is considered too old for automatic calculations.
    /// If this is true, it basically means we assume the rat is not actually the age
    /// we calculate and has likely deceased.
    /// </summary>
    public bool RatTooOld
    {
        get
        {
            if (this.Rat.DateOfDeath != null)
            {
                return false;
            }

            var ratAge = this.Rat.Age(this.NowDateOnly);
            if (ratAge == null)
            {
                return false; // TODO test
            }

            return (ratAge > TimeSpan.FromDays(365.25 * 4));
        }
    }

    public async Task InitializeAsync()
    {
        var rat = await this.Repository.GetRat(this.Id);
        if (rat == null)
        {
            this.RatLoaded = false;
            this.Rat = null!;
            this.Photo = null;
            this.PhotoMissing = false;
            this.PedigreeLoaded = false;
            this.Pedigree = null!;
            this.LitterSummaries = new ObservableCollection<RatLitterSummary>();
            this.LitterName = null;
            this.UpdateDisplay();
            return;
        }

        this.Rat = rat;

        var profile = await this.ProfileRepository.GetDefaultProfile();
        this.WeeksBeforeMonths = profile.AgeDisplay.WeeksBeforeMonths;

        if (rat.PhotoId != null)
        {
            this.Photo = await this.MediaRepository.GetPhoto(rat.PhotoId);
            this.PhotoMissing = this.Photo == null;
        }
        else
        {
            this.Photo = null;
            this.PhotoMissing = false;
        }

        this.LitterSummaries = new ObservableCollection<RatLitterSummary>(
            rat.Litters.Select(litter => new RatLitterSummary(litter)));

        this.LitterName = null;
        var pedigree = await this.PedigreeRepository.GetPedigree(this.Id);
        if (pedigree == null)
        {
            this.PedigreeLoaded = false;
            this.Pedigree = null!;
        }
        else
        {
            this.PedigreeLoaded = true;
            this.Pedigree = pedigree;
            this.PedigreeTree.Load(this.Pedigree, this.Rat.Sex);

            if (!string.IsNullOrEmpty(this.Pedigree.LitterName))
            {
                this.LitterName = this.Pedigree.LitterName;
            }
            else if (!string.IsNullOrEmpty(this.Pedigree.Dam?.Name) && !string.IsNullOrEmpty(this.Pedigree.Sire?.Name))
            {
                this.LitterName = $"{this.Pedigree.Dam.Name} & {this.Pedigree.Sire.Name}'s litter";
            }
            else if (!string.IsNullOrEmpty(this.Pedigree.Dam?.Name))
            {
                this.LitterName = $"{this.Pedigree.Dam.Name} & Unknown Sire's litter";
            }
            else if (!string.IsNullOrEmpty(this.Pedigree.Sire?.Name))
            {
                this.LitterName = $"{this.Pedigree.Sire.Name} & Unknown Dam's litter";
            }
        }

        this.PedigreeContext = new PedigreeContext
        {
            RatteryName = profile.RatteryName,
            FooterText = profile.Pedigree.Footer,
            ShowSex = profile.Pedigree.ShowSex,
            Orientation = profile.Pedigree.Pdf.Orientation
        };

        this.UpdateDisplay();
        this.RatLoaded = true;
    }

    private void UpdateDisplay()
    {
        if (this.Rat == null)
        {
            this.Display = RatProfileDisplay.Empty;
            return;
        }

        this.Display = RatProfileDisplay.Create(
            this.Rat,
            this.Photo != null,
            this.PhotoMissing,
            this.RatAge,
            this.RatIsSenior,
            this.RatTooOld,
            this.PedigreeLoaded,
            this.LitterSummaries.Count);
    }

    public Task Edit() => this.Nav.NavigateToAsync($"/rats/{this.Id}/edit");

    public async Task NewLitter()
    {
        var litter = await Litter.Create(this.LittersRepository);
        if (this.Rat.Sex == Sex.Buck)
        {
            await litter.SetSire(this.LittersRepository, this.Rat);
        }
        else if (this.Rat.Sex == Sex.Doe)
        {
            await litter.SetDam(this.LittersRepository, this.Rat);
        }

        await this.Nav.NavigateToAsync($"/litters/{litter.Id.Value}/edit");
    }

    public Task OpenLitterProfile(long litterId) => this.Nav.NavigateToAsync($"/litters/{litterId}");

    public Task OpenOwnerProfile() => this.Rat?.OwnerId is { } ownerId
        ? this.Nav.NavigateToAsync($"/owners/{ownerId.Value}")
        : Task.CompletedTask;

    public Task OpenOwnerUpdates() => this.Nav.NavigateToAsync($"/rats/{this.Id}/updates");

    public Task OpenRatProfile(long ratId) => this.Nav.NavigateToAsync($"/rats/{ratId}");

    public void TogglePedigreeRow(string path) => this.PedigreeTree.Toggle(path);

    public void ExpandAllPedigree() => this.PedigreeTree.ExpandAll();

    public void CollapseAllPedigree() => this.PedigreeTree.CollapseAll();

    public async Task ExportPedigree()
    {
        try
        {
            var html = this.SvgGenerator.GenerateHtml(
                this.Pedigree,
                this.Rat.Sex,
                this.Rat.DateOfBirth,
                this.PedigreeContext.RatteryName,
                this.LitterName,
                this.PedigreeContext.FooterText,
                this.PedigreeContext.ShowSex,
                this.PedigreeContext.Orientation);

            await this.HtmlPrinter.PrintHtmlAsync(html, $"{this.Rat.Name}-pedigree");
        }
        catch (Exception e)
        {
            this.ShowPdfExport = false;
            this.ExportSuccess = false;
            this.ErrorContext.LastError = e.ToString();
            return;
        }

        this.ShowPdfExport = false;
        this.ExportSuccess = true;
    }
}

public class RatLitterSummary
{
    public RatLitterSummary(RatLitter litter)
    {
        this.Id = litter.Id.Value;
        this.Title = string.IsNullOrWhiteSpace(litter.PairedWith)
            ? "Paired with unknown"
            : $"Paired with {litter.PairedWith}";
        var birth = litter.DateOfBirth is { } dob
            ? $"Born {DateDisplay.FormatDate(dob)}"
            : "Birth date unknown";
        var offspring = litter.OffspringCount == 1 ? "1 offspring" : $"{litter.OffspringCount} offspring";
        this.Subtitle = $"{birth} · {offspring}";
    }

    public long Id { get; }
    public string Title { get; }
    public string Subtitle { get; }
}

public class PedigreeContext : ObservableViewModel
{
    private string? ratteryName;
    private string? footerText;
    private bool showSex;
    private PedigreeOrientation orientation = PedigreeOrientation.LeftToRight;

    public string? RatteryName
    {
        get => this.ratteryName;
        set => this.SetProperty(ref this.ratteryName, value);
    }

    public string? FooterText
    {
        get => this.footerText;
        set => this.SetProperty(ref this.footerText, value);
    }

    public bool ShowSex
    {
        get => this.showSex;
        set => this.SetProperty(ref this.showSex, value);
    }

    public PedigreeOrientation Orientation
    {
        get => this.orientation;
        set => this.SetProperty(ref this.orientation, value);
    }
}
