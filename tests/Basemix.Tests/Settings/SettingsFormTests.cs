using Basemix.Lib.Pedigrees;
using Basemix.Lib.Settings;
using Basemix.Settings;
using Shouldly;

namespace Basemix.Tests.Settings;

public class SettingsFormTests
{
    private static Profile BuildProfile() => new()
    {
        Id = 1,
        Name = "Default",
        RatteryName = "My Rattery",
        AgeDisplay = new() { WeeksBeforeMonths = 14 },
        Pedigree = new()
        {
            Footer = "Footer text",
            ShowSex = true,
            Pdf = new()
            {
                Font = "Carlito",
                Orientation = PedigreeOrientation.BottomToTop
            }
        },
        Photo = new()
        {
            MaxResolution = 1920,
            CompressionEnabled = false
        },
        LitterEstimation = new()
        {
            MinBirthDaysAfterPairing = 21,
            MaxBirthDaysAfterPairing = 23,
            MinWeaningDaysAfterBirth = 25,
            MinSeparationDaysAfterBirth = 30,
            MinRehomeDaysAfterBirth = 42
        }
    };

    [Fact]
    public void From_profile_populates_observable_fields_and_picker_state()
    {
        var profile = BuildProfile();

        var form = SettingsForm.FromProfile(profile);

        form.RatteryName.ShouldBe("My Rattery");
        form.AgeWeeksBeforeMonths.ShouldBe("14");
        form.PedigreeFooter.ShouldBe("Footer text");
        form.ShowRatSex.ShouldBeTrue();
        form.SelectedOrientationIndex.ShouldBe(3);
        form.OrientationOptions.ToArray().ShouldBe(SettingsForm.OrientationLabels);
        form.FontLabel.ShouldBe("Font family: Carlito (currently fixed)");
        form.PhotoMaxResolution.ShouldBe("1920");
        form.CompressPhotos.ShouldBeFalse();
        form.MinBirthDaysAfterPairing.ShouldBe("21");
        form.MaxBirthDaysAfterPairing.ShouldBe("23");
        form.MinWeaningDaysAfterBirth.ShouldBe("25");
        form.MinSeparationDaysAfterBirth.ShouldBe("30");
        form.MinRehomeDaysAfterBirth.ShouldBe("42");
    }

    [Fact]
    public void Unknown_profile_orientation_falls_back_to_first_picker_option()
    {
        var profile = BuildProfile();
        profile.Pedigree.Pdf.Orientation = (PedigreeOrientation)99;

        var form = SettingsForm.FromProfile(profile);

        form.SelectedOrientationIndex.ShouldBe(0);
    }

    [Fact]
    public void Try_apply_parses_numeric_fields_and_updates_profile()
    {
        var profile = BuildProfile();
        var form = SettingsForm.FromProfile(profile);
        form.RatteryName = "New Rattery";
        form.AgeWeeksBeforeMonths = " 7 ";
        form.PedigreeFooter = "New footer";
        form.ShowRatSex = false;
        form.SelectedOrientationIndex = 1;
        form.PhotoMaxResolution = "2048";
        form.CompressPhotos = true;
        form.MinBirthDaysAfterPairing = "20";
        form.MaxBirthDaysAfterPairing = "24";
        form.MinWeaningDaysAfterBirth = "24";
        form.MinSeparationDaysAfterBirth = "29";
        form.MinRehomeDaysAfterBirth = "45";

        var applied = form.TryApplyTo(profile, out var errors);

        applied.ShouldBeTrue();
        errors.ShouldBeEmpty();
        profile.RatteryName.ShouldBe("New Rattery");
        profile.AgeDisplay.WeeksBeforeMonths.ShouldBe(7);
        profile.Pedigree.Footer.ShouldBe("New footer");
        profile.Pedigree.ShowSex.ShouldBeFalse();
        profile.Pedigree.Pdf.Orientation.ShouldBe(PedigreeOrientation.RightToLeft);
        profile.Photo.MaxResolution.ShouldBe(2048);
        profile.Photo.CompressionEnabled.ShouldBeTrue();
        profile.LitterEstimation.MinBirthDaysAfterPairing.ShouldBe(20);
        profile.LitterEstimation.MaxBirthDaysAfterPairing.ShouldBe(24);
        profile.LitterEstimation.MinWeaningDaysAfterBirth.ShouldBe(24);
        profile.LitterEstimation.MinSeparationDaysAfterBirth.ShouldBe(29);
        profile.LitterEstimation.MinRehomeDaysAfterBirth.ShouldBe(45);
    }

    [Fact]
    public void Try_apply_reports_invalid_numbers_without_mutating_profile()
    {
        var profile = BuildProfile();
        var form = SettingsForm.FromProfile(profile);
        form.RatteryName = "Should not be saved";
        form.PhotoMaxResolution = "not a number";

        var applied = form.TryApplyTo(profile, out var errors);

        applied.ShouldBeFalse();
        errors.ToArray().ShouldBe(new[] { SettingsForm.InvalidNumbersMessage });
        profile.RatteryName.ShouldBe("My Rattery");
        profile.Photo.MaxResolution.ShouldBe(1920);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Orientation_picker_index_rejects_out_of_range_values(int index)
    {
        var form = new SettingsForm { SelectedOrientationIndex = 2 };

        form.SelectedOrientationIndex = index;

        form.SelectedOrientationIndex.ShouldBe(2);
    }
}
