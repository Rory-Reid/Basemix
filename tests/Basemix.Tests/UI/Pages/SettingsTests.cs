using System.Diagnostics.CodeAnalysis;
using Basemix.Lib.Pedigrees;
using Basemix.Settings;
using Basemix.Shared;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.UI.Pages;

public class SettingsTests : ViewModelTests<SettingsViewModel>
{
    private readonly Faker faker = new();
    private readonly MemoryPersistenceBackplane backplane = new();
    private MemoryProfileRepository profileRepository = null!;
    private readonly FakeUiModeStore uiModeStore = new();
    
    [SuppressMessage("Usage", "BL0005:Component parameter should not be set outside of its component.")]
    protected override SettingsViewModel CreatePage()
    {
        this.profileRepository = new MemoryProfileRepository(this.backplane);

        return new()
        {
            Repository = this.profileRepository,
            UiModeStore = this.uiModeStore,
            Nav = new TestNavigationManager(),
        };
    }

    [Fact]
    public async Task Loads_default_profile_on_parameters_set()
    {
        var defaultProfile = await this.profileRepository.GetDefaultProfile();

        await this.Page.InitializeAsync();

        this.Page.Profile.ShouldBeEquivalentTo(defaultProfile);
    }

    [Fact]
    public async Task Edits_default_profile_on_save_and_go_back()
    {
        this.Page.Profile.Name = this.faker.Hacker.Noun();
        this.Page.Profile.RatteryName = this.faker.Lorem.Sentence();
        this.Page.Profile.Pedigree.Footer = this.faker.Lorem.Sentence();
        this.Page.Profile.Pedigree.ShowSex = this.faker.Random.Bool();
        this.Page.Profile.Pedigree.Pdf.Font = this.faker.Hacker.Noun();
        this.Page.Profile.Pedigree.Pdf.Orientation = this.faker.Random.Enum<PedigreeOrientation>();
        var minBirthDaysAfterPairing = this.faker.Random.Int(19, 23);
        this.Page.Profile.LitterEstimation.MinBirthDaysAfterPairing = minBirthDaysAfterPairing;
        this.Page.Profile.LitterEstimation.MaxBirthDaysAfterPairing =
            this.faker.Random.Int(Math.Max(21, minBirthDaysAfterPairing), 25);
        var minWeaningDaysAfterBirth = this.faker.Random.Int(7 * 3, (7 * 4) + 4);
        this.Page.Profile.LitterEstimation.MinWeaningDaysAfterBirth = minWeaningDaysAfterBirth;
        this.Page.Profile.LitterEstimation.MinSeparationDaysAfterBirth =
            this.faker.Random.Int(Math.Max(7 * 4, minWeaningDaysAfterBirth), (7 * 5) + 1);
        this.Page.Profile.LitterEstimation.MinRehomeDaysAfterBirth = this.faker.Random.Int(7 * 6, 100);
        this.Page.Profile.AgeDisplay.WeeksBeforeMonths = this.faker.Random.Int(0, 999);
        
        (await this.profileRepository.GetDefaultProfile())
            .Name
            .ShouldNotBe(this.Page.Profile.Name); // Lazy basic proof of difference
        
        await this.Page.SaveAndGoBack();
        this.Page.ShowError.ShouldBeFalse();

        (await this.profileRepository.GetDefaultProfile())
            .ShouldBeEquivalentTo(this.Page.Profile);
    }

    [Theory]
    [InlineData(PedigreeOrientation.LeftToRight)]
    [InlineData(PedigreeOrientation.RightToLeft)]
    [InlineData(PedigreeOrientation.TopToBottom)]
    [InlineData(PedigreeOrientation.BottomToTop)]
    public async Task Pedigree_pdf_orientation_is_saved(PedigreeOrientation orientation)
    {
        this.Page.Profile.Pedigree.Pdf.Orientation = orientation;

        await this.Page.SaveAndGoBack();

        this.Page.ShowError.ShouldBeFalse();
        (await this.profileRepository.GetDefaultProfile())
            .Pedigree.Pdf.Orientation
            .ShouldBe(orientation);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(999)]
    [InlineData(-1)]
    public async Task Age_display_weeks_threshold_is_saved_without_validation(int weeksBeforeMonths)
    {
        this.Page.Profile.AgeDisplay.WeeksBeforeMonths = weeksBeforeMonths;

        await this.Page.SaveAndGoBack();

        this.Page.ShowError.ShouldBeFalse();
        (await this.profileRepository.GetDefaultProfile())
            .AgeDisplay.WeeksBeforeMonths
            .ShouldBe(weeksBeforeMonths);
    }

    [Fact]
    public async Task Invalid_min_birth_date_should_show_error_and_not_save()
    {
        this.Page.Profile.LitterEstimation.MinBirthDaysAfterPairing = this.faker.Random.Bool()
            ? this.faker.Random.Int(24, 100)
            : this.faker.Random.Int(0, 18);
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeTrue();
        this.Page.ErrorMessages.ShouldContain("Gestation is typically 21-23 days.");
        (await this.profileRepository.GetDefaultProfile())
            .LitterEstimation.MinBirthDaysAfterPairing
            .ShouldNotBe(this.Page.Profile.LitterEstimation.MinBirthDaysAfterPairing);
    }
    
    [Fact]
    public async Task Invalid_max_birth_date_should_show_error_and_not_save()
    {
        this.Page.Profile.LitterEstimation.MaxBirthDaysAfterPairing = this.faker.Random.Bool()
            ? this.faker.Random.Int(26, 100)
            : this.faker.Random.Int(0, 20);
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeTrue();
        this.Page.ErrorMessages.ShouldContain("Gestation is typically 21-23 days.");
        (await this.profileRepository.GetDefaultProfile())
            .LitterEstimation.MaxBirthDaysAfterPairing
            .ShouldNotBe(this.Page.Profile.LitterEstimation.MaxBirthDaysAfterPairing);
    }
    
    [Fact]
    public async Task Invalid_min_weaning_date_should_show_error_and_not_save()
    {
        this.Page.Profile.LitterEstimation.MinWeaningDaysAfterBirth = this.faker.Random.Bool()
            ? this.faker.Random.Int(0, (7*3)-1)
            : this.faker.Random.Int((7*4)+5, 100);
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeTrue();
        this.Page.ErrorMessages.ShouldContain("Rats should be fully weaned around 3.5-4 weeks after birth.");
        (await this.profileRepository.GetDefaultProfile())
            .LitterEstimation.MinWeaningDaysAfterBirth
            .ShouldNotBe(this.Page.Profile.LitterEstimation.MinWeaningDaysAfterBirth);
    }
    
    [Fact]
    public async Task Invalid_min_separation_date_should_show_error_and_not_save()
    {
        this.Page.Profile.LitterEstimation.MinSeparationDaysAfterBirth = this.faker.Random.Bool()
            ? this.faker.Random.Int(0, (7*4)-2)
            : this.faker.Random.Int((7*5)+2, 100);
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeTrue();
        this.Page.ErrorMessages.ShouldContain("Rats should be separated around 4-5 weeks after birth.");
        (await this.profileRepository.GetDefaultProfile())
            .LitterEstimation.MinSeparationDaysAfterBirth
            .ShouldNotBe(this.Page.Profile.LitterEstimation.MinSeparationDaysAfterBirth);
    }
    
    [Fact]
    public async Task Invalid_min_rehome_date_should_show_error_and_not_save()
    {
        this.Page.Profile.LitterEstimation.MinRehomeDaysAfterBirth = this.faker.Random.Int(0, (7 * 6) - 1);
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeTrue();
        this.Page.ErrorMessages.ShouldContain("Rehoming should be no sooner than 6 weeks after birth.");
        (await this.profileRepository.GetDefaultProfile())
            .LitterEstimation.MinRehomeDaysAfterBirth
            .ShouldNotBe(this.Page.Profile.LitterEstimation.MinRehomeDaysAfterBirth);
    }
    
    [Fact]
    public async Task Invalid_min_birth_date_should_show_error_and_not_save_when_min_is_after_max()
    {
        this.Page.Profile.LitterEstimation.MinBirthDaysAfterPairing = this.faker.Random.Int(24, 100);
        this.Page.Profile.LitterEstimation.MaxBirthDaysAfterPairing = this.faker.Random.Int(0, 20);
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeTrue();
        this.Page.ErrorMessages.ShouldContain("Minimum DOB after pairing must be before maximum.");
        (await this.profileRepository.GetDefaultProfile()).LitterEstimation.ShouldSatisfyAllConditions(
                estimation => estimation.MinBirthDaysAfterPairing.ShouldNotBe(this.Page.Profile.LitterEstimation.MinBirthDaysAfterPairing),
                estimation => estimation.MaxBirthDaysAfterPairing.ShouldNotBe(this.Page.Profile.LitterEstimation.MaxBirthDaysAfterPairing));
    }
    
    [Fact]
    public async Task Invalid_min_weaning_date_should_show_error_and_not_save_when_min_is_after_separation()
    {
        this.Page.Profile.LitterEstimation.MinWeaningDaysAfterBirth = this.faker.Random.Int(30, 100);
        this.Page.Profile.LitterEstimation.MinSeparationDaysAfterBirth = this.faker.Random.Int(0, 29);
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeTrue();
        this.Page.ErrorMessages.ShouldContain("Rats should be weaned before they are separated.");
        (await this.profileRepository.GetDefaultProfile()).LitterEstimation.ShouldSatisfyAllConditions(
            estimation => estimation.MinWeaningDaysAfterBirth.ShouldNotBe(this.Page.Profile.LitterEstimation.MinWeaningDaysAfterBirth),
            estimation => estimation.MinSeparationDaysAfterBirth.ShouldNotBe(this.Page.Profile.LitterEstimation.MinSeparationDaysAfterBirth));
    }
    
    [Fact]
    public async Task Photo_resolution_too_low_should_show_error_and_not_save()
    {
        this.Page.Profile.Photo.MaxResolution = this.faker.Random.Int(0, 99);
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeTrue();
        this.Page.ErrorMessages.ShouldContain("Photo max resolution must be between 100 and 4320 pixels.");
        (await this.profileRepository.GetDefaultProfile())
            .Photo.MaxResolution
            .ShouldNotBe(this.Page.Profile.Photo.MaxResolution);
    }
    
    [Fact]
    public async Task Photo_resolution_too_high_should_show_error_and_not_save()
    {
        this.Page.Profile.Photo.MaxResolution = this.faker.Random.Int(4321, 10000);
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeTrue();
        this.Page.ErrorMessages.ShouldContain("Photo max resolution must be between 100 and 4320 pixels.");
        (await this.profileRepository.GetDefaultProfile())
            .Photo.MaxResolution
            .ShouldNotBe(this.Page.Profile.Photo.MaxResolution);
    }
    
    [Fact]
    public async Task Can_save_photo_resolution_and_compression_settings()
    {
        var expectedResolution = this.faker.Random.Int(100, 4320);
        var expectedCompression = this.faker.Random.Bool();
        
        this.Page.Profile.Photo.MaxResolution = expectedResolution;
        this.Page.Profile.Photo.CompressionEnabled = expectedCompression;
        
        await this.Page.SaveAndGoBack();
        
        this.Page.ShowError.ShouldBeFalse();
        
        var savedProfile = await this.profileRepository.GetDefaultProfile();
        savedProfile.Photo.MaxResolution.ShouldBe(expectedResolution);
        savedProfile.Photo.CompressionEnabled.ShouldBe(expectedCompression);
    }

    [Fact]
    public async Task Toggling_new_ui_requires_confirmation_and_applies_on_next_launch()
    {
        await this.Page.InitializeAsync();

        this.Page.RequestToggleUi();

        this.Page.PendingConfirmation.ShouldNotBeNull();
        this.Page.PendingConfirmation.Title.ShouldBe("Switch to the new interface?");
        this.uiModeStore.Mode.ShouldBe(UiMode.Classic);

        await this.Page.ConfirmPendingAction();

        this.Page.PendingConfirmation.ShouldBeNull();
        this.uiModeStore.Mode.ShouldBe(UiMode.Native);
        this.Page.UsingNewUi.ShouldBeTrue();
        this.Page.UiChangeMessage.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Cancelling_interface_toggle_keeps_current_interface()
    {
        await this.Page.InitializeAsync();

        this.Page.RequestToggleUi();
        this.Page.CancelPendingAction();

        this.uiModeStore.Mode.ShouldBe(UiMode.Classic);
        this.Page.UsingNewUi.ShouldBeFalse();
        this.Page.UiChangeMessage.ShouldBeNull();
    }

    [Fact]
    public async Task Refresh_preserving_draft_reloads_profile_without_replacing_draft_form()
    {
        await this.Page.InitializeAsync();
        var persisted = await this.profileRepository.GetDefaultProfile();
        persisted.RatteryName = "Persisted Name";
        await this.profileRepository.UpdateProfileSettings(persisted);

        this.Page.Form.RatteryName = "Draft Name";
        var formBefore = this.Page.Form;

        await this.Page.RefreshPreservingDraftAsync();

        this.Page.Form.ShouldBeSameAs(formBefore);
        this.Page.Form.RatteryName.ShouldBe("Draft Name");
        this.Page.Profile.RatteryName.ShouldBe("Persisted Name");
        this.Page.SettingsLoaded.ShouldBeTrue();
    }
}
