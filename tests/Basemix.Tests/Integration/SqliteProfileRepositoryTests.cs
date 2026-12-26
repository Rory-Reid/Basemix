using Basemix.Lib.Pedigrees;
using Basemix.Lib.Settings.Persistence;
using Basemix.Tests.sdk;
using Bogus;
using Dapper;
using Shouldly;

namespace Basemix.Tests.Integration;

public class SqliteProfileRepositoryTests : SqliteIntegration
{
    private Faker faker = new();
    private SqliteFixture fixture;
    private SqliteProfileRepository repository;
    
    public SqliteProfileRepositoryTests(SqliteFixture fixture) : base(fixture)
    {
        this.fixture = fixture;
        this.repository = new SqliteProfileRepository(fixture.GetConnection);
    }

    [Fact]
    public async Task Returns_default_settings()
    {
        var profile = await this.repository.GetDefaultProfile();
        
        profile.ShouldSatisfyAllConditions(
            () => profile.Id.ShouldBe(1),
            () => profile.Name.ShouldBe("Default"),
            () => profile.RatteryName.ShouldBeNull(),
            () => profile.Pedigree.Footer.ShouldBeNull(),
            () => profile.Pedigree.ShowSex.ShouldBeTrue(),
            () => profile.Pedigree.Pdf.Font.ShouldBe("Carlito"),
            () => profile.Pedigree.Pdf.PageMargin.ShouldBe(25),
            () => profile.Pedigree.Pdf.FontSize.ShouldBe(10),
            () => profile.Pedigree.Pdf.FooterFontSize.ShouldBe(10),
            () => profile.Pedigree.Pdf.HeaderFontSize.ShouldBe(36),
            () => profile.Pedigree.Pdf.SubheaderFontSize.ShouldBe(26),
            () => profile.Pedigree.Pdf.Orientation.ShouldBe(PedigreeOrientation.LeftToRight),
            () => profile.LitterEstimation.MinBirthDaysAfterPairing.ShouldBe(21),
            () => profile.LitterEstimation.MaxBirthDaysAfterPairing.ShouldBe(23),
            () => profile.LitterEstimation.MinWeaningDaysAfterBirth.ShouldBe(25),
            () => profile.LitterEstimation.MinSeparationDaysAfterBirth.ShouldBe(31),
            () => profile.LitterEstimation.MinRehomeDaysAfterBirth.ShouldBe(42),
            () => profile.Photo.MaxResolution.ShouldBe(1080),
            () => profile.Photo.CompressionEnabled.ShouldBeTrue(),
            () => profile.AgeDisplay.WeeksBeforeMonths.ShouldBe(0));
    }

    [Theory]
    [InlineData(PedigreeOrientation.LeftToRight, "LeftToRight")]
    [InlineData(PedigreeOrientation.RightToLeft, "RightToLeft")]
    [InlineData(PedigreeOrientation.TopToBottom, "TopToBottom")]
    [InlineData(PedigreeOrientation.BottomToTop, "BottomToTop")]
    public async Task Stores_orientation_as_enum_name(
        PedigreeOrientation orientation,
        string expectedPersistedValue)
    {
        var profile = await this.repository.GetDefaultProfile();
        profile.Pedigree.Pdf.Orientation = orientation;

        await this.repository.UpdateProfileSettings(profile);

        using var connection = this.fixture.GetConnection();
        var storedValue = await connection.QuerySingleAsync<string>(
            "SELECT pedigree_pdf_orientation FROM settings_profile WHERE id = 1");
        storedValue.ShouldBe(expectedPersistedValue);
        (await this.repository.GetDefaultProfile()).Pedigree.Pdf.Orientation.ShouldBe(orientation);

        await this.repository.ResetProfileDefaults(profile.Id);
    }

    [Fact]
    public async Task Resets_orientation_to_left_to_right_default()
    {
        var profile = await this.repository.GetDefaultProfile();
        profile.Pedigree.Pdf.Orientation = PedigreeOrientation.BottomToTop;
        await this.repository.UpdateProfileSettings(profile);

        await this.repository.ResetProfileDefaults(profile.Id);

        using var connection = this.fixture.GetConnection();
        var storedValue = await connection.QuerySingleAsync<string>(
            "SELECT pedigree_pdf_orientation FROM settings_profile WHERE id = 1");
        storedValue.ShouldBe("LeftToRight");
        (await this.repository.GetDefaultProfile()).Pedigree.Pdf.Orientation
            .ShouldBe(PedigreeOrientation.LeftToRight);
    }

    [Fact]
    public async Task Can_save_changes_and_reset_to_defaults()
    {
        var defaultProfile = await this.repository.GetDefaultProfile();
        var profile = await this.repository.GetDefaultProfile();
        profile.RatteryName = this.faker.Hacker.Noun() + " Rattery";
        profile.Pedigree.Footer = this.faker.Internet.Url();
        profile.Pedigree.ShowSex = false;
        profile.Pedigree.Pdf.Font = this.faker.Lorem.Word();
        profile.Pedigree.Pdf.PageMargin = this.faker.Random.Int(0, 100);
        profile.Pedigree.Pdf.FontSize = this.faker.Random.Int(0, 100);
        profile.Pedigree.Pdf.FooterFontSize = this.faker.Random.Int(0, 100);
        profile.Pedigree.Pdf.HeaderFontSize = this.faker.Random.Int(0, 100);
        profile.Pedigree.Pdf.SubheaderFontSize = this.faker.Random.Int(0, 100);
        profile.Pedigree.Pdf.Orientation = this.faker.Random.Enum<PedigreeOrientation>();
        profile.LitterEstimation.MinBirthDaysAfterPairing = this.faker.Random.Int(0, 100);
        profile.LitterEstimation.MaxBirthDaysAfterPairing = this.faker.Random.Int(0, 100);
        profile.LitterEstimation.MinWeaningDaysAfterBirth = this.faker.Random.Int(0, 100);
        profile.LitterEstimation.MinSeparationDaysAfterBirth = this.faker.Random.Int(0, 100);
        profile.LitterEstimation.MinRehomeDaysAfterBirth = this.faker.Random.Int(0, 100);
        profile.Photo.MaxResolution = this.faker.Random.Int(100, 4320);
        profile.Photo.CompressionEnabled = this.faker.Random.Bool();
        profile.AgeDisplay.WeeksBeforeMonths = this.faker.Random.Int(0, 999);
        
        await this.repository.UpdateProfileSettings(profile);
        var updatedProfile = await this.repository.GetDefaultProfile();
        updatedProfile.ShouldBeEquivalentTo(profile);
        
        await this.repository.ResetProfileDefaults(profile.Id);
        var resetProfile = await this.repository.GetDefaultProfile();
        resetProfile.ShouldBeEquivalentTo(defaultProfile);
    }
}