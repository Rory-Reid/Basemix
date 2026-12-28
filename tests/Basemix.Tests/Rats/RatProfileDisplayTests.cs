using Basemix.Lib.Owners;
using Basemix.Lib.Rats;
using Basemix.Rats;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.Rats;

public class RatProfileDisplayTests
{
    private readonly Faker faker = new();

    private static RatProfileDisplay Build(
        Rat rat,
        bool hasPhoto = false,
        bool photoMissing = false,
        string? age = null,
        bool senior = false,
        bool tooOld = false,
        bool pedigreeLoaded = false,
        int litters = 0) =>
        RatProfileDisplay.Create(rat, hasPhoto, photoMissing, age, senior, tooOld, pedigreeLoaded, litters);

    [Fact]
    public void Linked_owner_text_colour_and_actions()
    {
        var rat = this.faker.Rat(owner: this.faker.Owner(this.faker.Id()));

        var display = Build(rat);

        display.OwnerText.ShouldBe(rat.OwnerName);
        display.OwnerTextColour.ShouldBe(RatProfileDisplay.OwnerLinkColour);
        display.CanOpenOwner.ShouldBeTrue();
        display.ShowOwnerUpdates.ShouldBeTrue();
    }

    [Fact]
    public void Linked_owner_without_name_falls_back_to_unnamed_owner()
    {
        var rat = new Rat(id: this.faker.Id(), name: "Test", ownerId: new OwnerIdentity(this.faker.Id()), ownerName: null);

        var display = Build(rat);

        display.OwnerText.ShouldBe("Unnamed Owner");
        display.CanOpenOwner.ShouldBeTrue();
    }

    [Theory]
    [InlineData(true, "Owned by me", false)]
    [InlineData(false, "Not owned", true)]
    public void Owner_text_and_actions_when_no_linked_owner(bool owned, string expectedText, bool showUpdates)
    {
        var rat = this.faker.Rat(owned: owned);

        var display = Build(rat);

        display.OwnerText.ShouldBe(expectedText);
        display.OwnerTextColour.ShouldBe(RatProfileDisplay.DefaultTextColour);
        display.CanOpenOwner.ShouldBeFalse();
        display.ShowOwnerUpdates.ShouldBe(showUpdates);
    }

    [Fact]
    public void Builds_detail_rows_and_empty_states()
    {
        var dob = new DateOnly(2020, 1, 2);
        var dod = new DateOnly(2022, 3, 4);
        var rat = new Rat(id: this.faker.Id(), name: "Test", sex: Sex.Doe, variety: "Blue",
            dateOfBirth: dob)
        {
            Dead = true,
            DateOfDeath = dod,
            DeathReason = new RatDeathReason(1, "Old age"),
            Notes = "Some notes",
            Owned = true
        };

        var display = Build(rat, hasPhoto: true, photoMissing: false, age: "2 years", pedigreeLoaded: true, litters: 2);

        display.HasPhoto.ShouldBeTrue();
        display.ShowMissingPhoto.ShouldBeFalse();
        display.HasSex.ShouldBeTrue();
        display.SexText.ShouldBe("Doe");
        display.HasDateOfBirth.ShouldBeTrue();
        display.DateOfBirthText.ShouldBe(dob.ToString("d MMM yyyy"));
        display.ShowAge.ShouldBeTrue();
        display.AgeText.ShouldBe("2 years");
        display.HasDateOfDeath.ShouldBeTrue();
        display.DateOfDeathText.ShouldBe(dod.ToString("d MMM yyyy"));
        display.HasCauseOfDeath.ShouldBeTrue();
        display.CauseOfDeathText.ShouldBe("Old age");
        display.HasVariety.ShouldBeTrue();
        display.VarietyText.ShouldBe("Blue");
        display.HasNotes.ShouldBeTrue();
        display.NotesText.ShouldBe("Some notes");
        display.ShowNoLitters.ShouldBeFalse();
        display.ShowNoPedigree.ShouldBeFalse();
        display.ShowPedigree.ShouldBeTrue();
    }

    [Fact]
    public void Missing_values_hide_rows_and_show_empty_states()
    {
        var rat = new Rat(id: this.faker.Id(), name: "Test") { Owned = true };

        var display = Build(rat, photoMissing: true);

        display.HasPhoto.ShouldBeFalse();
        display.ShowMissingPhoto.ShouldBeTrue();
        display.HasSex.ShouldBeFalse();
        display.HasDateOfBirth.ShouldBeFalse();
        display.ShowAge.ShouldBeFalse();
        display.HasDateOfDeath.ShouldBeFalse();
        display.HasCauseOfDeath.ShouldBeFalse();
        display.HasVariety.ShouldBeFalse();
        display.HasNotes.ShouldBeFalse();
        display.ShowNoLitters.ShouldBeTrue();
        display.ShowNoPedigree.ShouldBeTrue();
        display.ShowPedigree.ShouldBeFalse();
    }

    [Fact]
    public void Senior_age_appends_explanation()
    {
        var rat = this.faker.Rat(dateOfBirth: new DateOnly(2020, 1, 1));

        var display = Build(rat, age: "3 years, 2 days", senior: true);

        display.ShowAge.ShouldBeTrue();
        display.AgeText.ShouldBe("3 years, 2 days (age will not be calculated after 4 years unless date of death is set)");
    }

    [Fact]
    public void Too_old_age_is_hidden()
    {
        var rat = this.faker.Rat(dateOfBirth: new DateOnly(2020, 1, 1));

        var display = Build(rat, age: "5 years", tooOld: true);

        display.ShowAge.ShouldBeFalse();
        display.AgeText.ShouldBeNull();
    }
}
