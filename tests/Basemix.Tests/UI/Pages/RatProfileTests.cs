using System.Diagnostics.CodeAnalysis;
using Basemix.Lib;
using Basemix.Lib.Media;
using Basemix.Lib.Pedigrees;
using Basemix.Lib.Rats;
using Basemix.Rats;
using Basemix.Tests.sdk;
using Bogus;
using Bogus.DataSets;
using Shouldly;

namespace Basemix.Tests.UI.Pages;

public class RatProfileTests : ViewModelTests<RatProfileViewModel>
{
    private readonly Faker faker = new();
    private readonly TestNavigationManager nav = new();
    private MemoryRatsRepository repository = null!;
    private MemoryLittersRepository littersRepository = null!;
    private MemoryPedigreesRepository pedigreesRepository = null!;
    private MemoryProfileRepository profileRepository = null!;
    private MemoryMediaRepository mediaRepository = null!;

    [SuppressMessage("Usage", "BL0005:Component parameter should not be set outside of its component.")]
    protected override RatProfileViewModel CreatePage()
    {
        var backplane = new MemoryPersistenceBackplane();
        this.repository = new MemoryRatsRepository(backplane);
        this.littersRepository = new MemoryLittersRepository(backplane);
        this.pedigreesRepository = new MemoryPedigreesRepository(backplane);
        this.profileRepository = new MemoryProfileRepository(backplane);
        this.mediaRepository = new MemoryMediaRepository();
        return new RatProfileViewModel(
            this.repository,
            this.littersRepository,
            this.pedigreesRepository,
            this.profileRepository,
            this.nav,
            new PedigreeSvgGenerator(),
            Delegates.HumaniseDateSpan,
            Delegates.HumaniseDateSpan,
            () => this.Now,
            new ErrorContext(),
            new NullHtmlPrinter(),
            this.mediaRepository)
        {
            Id = this.faker.Id()
        };
    }

    public DateOnly Now { get; set; } = DateOnly.MaxValue;
    
    [Fact]
    public async Task Loads_rat_from_repository_on_parameters_set()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.repository.Rats[this.Page.Id] = rat;

        await this.Page.InitializeAsync();
        
        this.Page.Rat.ShouldBe(rat);
    }

    [Fact]
    public async Task New_litter_button_creates_new_litter_sets_dam_and_navigates_to_edit_litter()
    {
        var rat = this.faker.Rat(id: this.Page.Id, sex: Sex.Doe);
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        await this.Page.NewLitter();
        
        var litter = this.littersRepository.Litters.ShouldHaveSingleItem().Value;
        litter.ShouldSatisfyAllConditions(
                () => litter.DamId.ShouldBe(rat.Id),
                () => litter.DamName.ShouldBe(rat.Name));
        this.nav.CurrentUri.ShouldBe($"/litters/{litter.Id.Value}/edit");
    }

    [Fact]
    public async Task New_litter_button_creates_new_litter_sets_sire_and_navigates_to_edit_litter()
    {
        var rat = this.faker.Rat(id: this.Page.Id, sex: Sex.Buck);
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        await this.Page.NewLitter();
        
        var litter = this.littersRepository.Litters.ShouldHaveSingleItem().Value;
        litter.ShouldSatisfyAllConditions(
            () => litter.SireId.ShouldBe(rat.Id),
            () => litter.SireName.ShouldBe(rat.Name));
        this.nav.CurrentUri.ShouldBe($"/litters/{litter.Id.Value}/edit");
    }

    [Fact]
    public void Open_litter_profile_navigates_to_litter()
    {
        var litterId = this.faker.Id();
        
        this.Page.OpenLitterProfile(litterId);
        
        this.nav.CurrentUri.ShouldBe($"/litters/{litterId}");
    }

    [Fact]
    public async Task Rat_age_displays_stringified_age_to_date()
    {
        var dob = new DateOnly(2000, 1, 1);
        this.Now = new DateOnly(2001, 2, 2);
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob);
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        this.Page.RatAge.ShouldBe(Delegates.HumaniseDateSpan(dob, this.Now));
    }

    [Fact]
    public async Task Rat_age_uses_weeks_up_to_configured_age_and_months_after()
    {
        var profile = await this.profileRepository.GetDefaultProfile();
        profile.AgeDisplay.WeeksBeforeMonths = 14;
        await this.profileRepository.UpdateProfileSettings(profile);
        var dob = new DateOnly(2001, 1, 1);
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob);
        this.repository.Rats[this.Page.Id] = rat;
        this.pedigreesRepository.Pedigrees[this.Page.Id] = new Node();
        await this.Page.InitializeAsync();

        this.Now = dob.AddDays(14 * 7);
        this.Page.RatAge.ShouldBe("14 weeks, 0 days");

        this.Now = dob.AddDays((14 * 7) + 1);
        this.Page.RatAge.ShouldBe("3 months, 9 days");
    }

    [Fact]
    public async Task Rat_age_uses_weeks_for_entire_life_when_configured_high()
    {
        var profile = await this.profileRepository.GetDefaultProfile();
        profile.AgeDisplay.WeeksBeforeMonths = 999;
        await this.profileRepository.UpdateProfileSettings(profile);
        var dob = new DateOnly(2001, 1, 1);
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob);
        this.repository.Rats[this.Page.Id] = rat;
        this.pedigreesRepository.Pedigrees[this.Page.Id] = new Node();
        await this.Page.InitializeAsync();

        this.Now = dob.AddYears(5);
        this.Page.RatAge.ShouldBe("260 weeks, 6 days");
    }

    [Fact]
    public async Task Rat_age_uses_date_of_death_if_set_instead_of_now()
    {
        var dob = new DateOnly(2000, 1, 1);
        var dod = new DateOnly(2001, 2, 2);
        this.Now = new DateOnly(2023, 4, 8);
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob, dateOfDeath: dod);
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        this.Page.RatAge.ShouldBe(Delegates.HumaniseDateSpan(dob, dod));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public async Task Rat_is_senior_if_rat_is_between_3_and_4_years_old(int years)
    {
        var dob = this.faker.Date.PastDateOnly();
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob);
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        this.Now = dob.AddYears(years);
        this.Page.RatIsSenior.ShouldBeTrue($"Rat dob: {dob}, now: {this.Now}");
    }

    [Fact]
    public async Task Rat_is_not_senior_if_under_3_years_old()
    {
        var dob = this.faker.Date.PastDateOnly();
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob);
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        this.Now = dob.AddYears(3).AddDays(-1);
        this.Page.RatIsSenior.ShouldBeFalse();
    }
    
    /// <summary>
    /// This bool just serves as an indicator for _calculated age to date_ - if a user has told us the exact age of a
    /// rat at time of death then we don't want to display tooltips indicating the rat is getting questionably old.
    /// </summary>
    [Fact]
    public async Task Rat_is_not_senior_if_rat_is_between_3_and_4_at_time_of_death()
    {
        var dob = this.faker.Date.PastDateOnly();
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob, dateOfDeath: dob.AddYears(3));
        this.Now = dob.AddYears(3).AddMonths(6); // 6 months after death
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();
            
        this.Page.RatIsSenior.ShouldBeFalse();
    }

    [Fact]
    public async Task Rat_is_too_old_if_over_4_years()
    {
        var dob = this.faker.Date.PastDateOnly();
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob);
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        this.Now = dob.AddYears(4).AddDays(1);
        this.Page.RatTooOld.ShouldBeTrue();
    }

    [Fact]
    public async Task Rat_is_not_too_old_if_4_years_or_under()
    {
        var dob = this.faker.Date.PastDateOnly();
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob);
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        this.Now = dob.AddYears(4).AddDays(-1);
        this.Page.RatTooOld.ShouldBeFalse();
    }
    
    /// <summary>
    /// Again this is an indicator for _calculated age to date_ - if a user has told us the exact age of a rat by filling
    /// in their date of death, we accept that as fact. This bool only serves to inform the UI if we can trust the age
    /// when rendering things.
    /// </summary>
    [Fact]
    public async Task Rat_is_not_too_old_if_over_4_years_at_time_of_death()
    {
        var dob = this.faker.Date.PastDateOnly();
        this.Now = dob.AddYears(10);
        var rat = this.faker.Rat(id: this.Page.Id, dateOfBirth: dob, dateOfDeath: dob.AddYears(4).AddDays(1));
        this.repository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        this.Page.RatTooOld.ShouldBeFalse();
    }

    [Fact]
    public async Task Litter_name_is_pulled_from_named_litter_in_pedigree()
    {
        var litterName = $"{this.faker.Hacker.Phrase()} Litter";
        var rat = this.faker.Rat(id: this.Page.Id);
        this.repository.Rats[this.Page.Id] = rat;
        this.pedigreesRepository.Pedigrees[this.Page.Id] = new Node
        {
            LitterName = litterName,
        };
        await this.Page.InitializeAsync();
        
        this.Page.LitterName.ShouldBe(litterName);
    }

    [Fact]
    public async Task Litter_name_generates_from_parents_if_rat_is_not_from_named_litter()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.repository.Rats[this.Page.Id] = rat;
        var familyTree = new Node
        {
            Dam = new Node
            {
                Name = this.faker.Name.FirstName(Name.Gender.Female)
            },
            Sire = new Node
            {
                Name = this.faker.Name.FirstName(Name.Gender.Male)
            }
        };
        this.pedigreesRepository.Pedigrees[this.Page.Id] = familyTree;
        await this.Page.InitializeAsync();
        
        this.Page.LitterName.ShouldBe($"{familyTree.Dam.Name} & {familyTree.Sire.Name}'s litter");
    }
    
    [Theory]
    [InlineData(true)] // We've got a dad but they don't have a name
    [InlineData(false)] // No dad
    public async Task Litter_name_generates_from_dam_only_if_rat_is_not_from_named_litter(bool hasSire)
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.repository.Rats[this.Page.Id] = rat;
        var familyTree = new Node
        {
            Dam = new Node
            {
                Name = this.faker.Name.FirstName(Name.Gender.Female)
            },
            Sire = hasSire ? new Node {Name = string.Empty} : null
        };
        this.pedigreesRepository.Pedigrees[this.Page.Id] = familyTree;
        await this.Page.InitializeAsync();
        
        this.Page.LitterName.ShouldBe($"{familyTree.Dam.Name} & Unknown Sire's litter");
    }    
    
    [Theory]
    [InlineData(true)] // We've got a mum but they don't have a name
    [InlineData(false)] // No dad
    public async Task Litter_name_generates_from_sire_only_if_rat_is_not_from_named_litter(bool hasDam)
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.repository.Rats[this.Page.Id] = rat;
        var familyTree = new Node
        {
            Sire = new Node
            {
                Name = this.faker.Name.FirstName(Name.Gender.Female)
            },
            Dam = hasDam ? new Node {Name = string.Empty} : null
        };
        this.pedigreesRepository.Pedigrees[this.Page.Id] = familyTree;
        await this.Page.InitializeAsync();
        
        this.Page.LitterName.ShouldBe($"{familyTree.Sire.Name} & Unknown Dam's litter");
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task Litter_name_is_empty_if_rat_has_no_named_parents_and_is_not_from_named_litter(bool hasDam, bool hasSire)
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.repository.Rats[this.Page.Id] = rat;
        var familyTree = new Node
        {
            LitterName = this.faker.Random.Bool() ? string.Empty : null, 
            Dam = hasDam ? new Node {Name = string.Empty} : null,
            Sire = hasSire ? new Node {Name = string.Empty} : null
        };
        this.pedigreesRepository.Pedigrees[this.Page.Id] = familyTree;
        await this.Page.InitializeAsync();
        
        this.Page.LitterName.ShouldBeNull();
        
    }

    [Theory]
    [InlineData(PedigreeOrientation.LeftToRight)]
    [InlineData(PedigreeOrientation.RightToLeft)]
    [InlineData(PedigreeOrientation.TopToBottom)]
    [InlineData(PedigreeOrientation.BottomToTop)]
    public async Task Pedigree_context_uses_configured_pdf_orientation(PedigreeOrientation orientation)
    {
        var profile = await this.profileRepository.GetDefaultProfile();
        profile.Pedigree.Pdf.Orientation = orientation;
        await this.profileRepository.UpdateProfileSettings(profile);
        var rat = this.faker.Rat(id: this.Page.Id);
        this.repository.Rats[this.Page.Id] = rat;
        this.pedigreesRepository.Pedigrees[this.Page.Id] = new Node();
        await this.Page.InitializeAsync();

        this.Page.PedigreeContext.Orientation.ShouldBe(orientation);
    }

    [Fact]
    public async Task Rat_without_photo_id_does_not_set_photo_or_photo_missing()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.repository.Rats[this.Page.Id] = rat;

        await this.Page.InitializeAsync();

        this.Page.Photo.ShouldBeNull();
        this.Page.PhotoMissing.ShouldBeFalse();
    }

    [Fact]
    public async Task Rat_with_photo_id_loads_photo()
    {
        var photoId = MediaIds.RatProfilePhoto(this.Page.Id);
        var rat = this.faker.Rat(id: this.Page.Id);
        rat.PhotoId = photoId;
        this.repository.Rats[this.Page.Id] = rat;
        this.mediaRepository.Photos[photoId] = new RatPhoto
        {
            Id = photoId,
            ImageFormat = "jpeg",
            StoredWidth = 100,
            StoredHeight = 100,
            Data = new byte[] { 1, 2, 3 }
        };

        await this.Page.InitializeAsync();

        this.Page.Photo.ShouldNotBeNull();
        this.Page.Photo.Id.ShouldBe(photoId);
        this.Page.PhotoMissing.ShouldBeFalse();
    }

    [Fact]
    public async Task Rat_with_photo_id_sets_photo_missing_when_photo_not_found()
    {
        var photoId = MediaIds.RatProfilePhoto(this.Page.Id);
        var rat = this.faker.Rat(id: this.Page.Id);
        rat.PhotoId = photoId;
        this.repository.Rats[this.Page.Id] = rat;

        await this.Page.InitializeAsync();

        this.Page.Photo.ShouldBeNull();
        this.Page.PhotoMissing.ShouldBeTrue();
    }

    [Fact]
    public async Task Rat_loaded_is_published_after_all_profile_state_is_ready()
    {
        var photoId = MediaIds.RatProfilePhoto(this.Page.Id);
        var photo = new RatPhoto
        {
            Id = photoId,
            ImageFormat = "jpeg",
            StoredWidth = 100,
            StoredHeight = 100,
            Data = new byte[] { 1, 2, 3 }
        };
        var rat = this.faker.Rat(id: this.Page.Id);
        rat.PhotoId = photoId;
        rat.Litters.Add(this.faker.RatLitter());
        this.repository.Rats[this.Page.Id] = rat;
        this.pedigreesRepository.Pedigrees[this.Page.Id] = new Node();
        this.mediaRepository.Photos[photoId] = photo;
        var loadedNotifications = 0;
        this.Page.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(this.Page.RatLoaded) || !this.Page.RatLoaded)
            {
                return;
            }

            loadedNotifications++;
            this.Page.Photo.ShouldBeSameAs(photo);
            this.Page.PedigreeLoaded.ShouldBeTrue();
            this.Page.PedigreeContext.ShouldNotBeNull();
            this.Page.LitterSummaries.ShouldHaveSingleItem();
            this.Page.Display.ShowPedigree.ShouldBeTrue();
        };

        await this.Page.InitializeAsync();

        loadedNotifications.ShouldBe(1);
    }

    private sealed class NullHtmlPrinter : IHtmlPrinter
    {
        public Task PrintHtmlAsync(string html, string jobName) => Task.CompletedTask;
    }
}