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
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Rats;

public class RatProfileViewModel : ObservableObject, IInitializableViewModel
{
    public IRatsRepository Repository { get; set; } = null!;
    public ILittersRepository LittersRepository { get; set; } = null!;
    public IPedigreeRepository PedigreeRepository { get; set; } = null!;
    public IProfileRepository ProfileRepository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;
    public PedigreeSvgGenerator SvgGenerator { get; set; } = null!;
    public DateSpanToString DateSpanToString { get; set; } = null!;
    public RatAgeToString RatAgeToString { get; set; } = null!;
    public NowDateOnly NowDateOnly { get; set; } = null!;
    public ErrorContext ErrorContext { get; set; } = null!;
    public IHtmlPrinter HtmlPrinter { get; set; } = null!;
    public IMediaRepository MediaRepository { get; set; } = null!;

    public long Id { get; set; }

    public bool RatLoaded { get; private set; }
    public bool PedigreeLoaded { get; private set; }
    public bool ShowPdfExport { get; set; }

    public Rat Rat { get; private set; } = null!;
    public RatPhoto? Photo { get; private set; }
    public bool PhotoMissing { get; private set; }
    public Node Pedigree { get; private set; } = null!;
    public PedigreeAccordionViewModel PedigreeTree { get; } = new();
    public PedigreeContext PedigreeContext { get; set; } = null!;
    public int WeeksBeforeMonths { get; set; }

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
            return;
        }

        this.RatLoaded = true;
        this.Rat = rat;

        var profile = await this.ProfileRepository.GetDefaultProfile();
        this.WeeksBeforeMonths = profile.AgeDisplay.WeeksBeforeMonths;

        if (rat.PhotoId != null)
        {
            this.Photo = await this.MediaRepository.GetPhoto(rat.PhotoId);
            this.PhotoMissing = this.Photo == null;
        }

        var pedigree = await this.PedigreeRepository.GetPedigree(this.Id);
        if (pedigree == null)
        {
            return;
        }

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

        this.PedigreeContext = new PedigreeContext
        {
            RatteryName = profile.RatteryName,
            FooterText = profile.Pedigree.Footer,
            ShowSex = profile.Pedigree.ShowSex,
            Orientation = profile.Pedigree.Pdf.Orientation
        };
    }

    public void Edit()
    {
        this.Nav.NavigateTo($"/rats/{this.Id}/edit");
    }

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

        this.Nav.NavigateTo($"/litters/{litter.Id.Value}/edit");
    }

    public void OpenLitterProfile(long litterId)
    {
        this.Nav.NavigateTo($"/litters/{litterId}");
    }

    public void OpenOwnerProfile()
    {
        if (this.Rat?.OwnerId is { } ownerId)
        {
            this.Nav.NavigateTo($"/owners/{ownerId.Value}");
        }
    }

    public void OpenOwnerUpdates()
    {
        this.Nav.NavigateTo($"/rats/{this.Id}/updates");
    }

    public void OpenRatProfile(long ratId)
    {
        this.Nav.NavigateTo($"/rats/{ratId}");
    }

    public void TogglePedigreeRow(string path) => this.PedigreeTree.Toggle(path);

    public void ExpandAllPedigree() => this.PedigreeTree.ExpandAll();

    public void CollapseAllPedigree() => this.PedigreeTree.CollapseAll();

    public string? LitterName { get; set; }

    public bool? ExportSuccess { get; set; }

    public List<RatLitterSummary> LitterSummaries =>
        this.RatLoaded && this.Rat != null
            ? this.Rat.Litters.Select(litter => new RatLitterSummary(litter)).ToList()
            : new List<RatLitterSummary>();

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
            ? $"Born {dob:d MMM yyyy}"
            : "Birth date unknown";
        var offspring = litter.OffspringCount == 1 ? "1 offspring" : $"{litter.OffspringCount} offspring";
        this.Subtitle = $"{birth} · {offspring}";
    }

    public long Id { get; }
    public string Title { get; }
    public string Subtitle { get; }
}

public class PedigreeContext
{
    public string? RatteryName { get; set; }
    public string? FooterText { get; set; }
    public bool ShowSex { get; set; }
    public PedigreeOrientation Orientation { get; set; } = PedigreeOrientation.LeftToRight;
}
