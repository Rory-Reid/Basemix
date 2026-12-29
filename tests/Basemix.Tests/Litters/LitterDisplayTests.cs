using Basemix.Lib.Litters;
using Basemix.Lib.Rats;
using Basemix.Litters;
using Shouldly;

namespace Basemix.Tests.Litters;

public class LitterDisplayTests
{
    private static readonly DateOnly Pairing = new(2024, 1, 2);
    private static readonly DateOnly Birth = new(2024, 1, 25);

    [Fact]
    public void Profile_display_formats_parents_details_and_estimates()
    {
        var litter = new Litter(
            new LitterIdentity(10),
            dam: (new RatIdentity(1), "Alice"),
            sire: (new RatIdentity(2), "Bob"),
            dateOfBirth: Birth)
        {
            Name = "Spring Litter",
            DateOfPairing = Pairing,
            Stillborn = 2,
            Notes = "Some notes"
        };
        var estimates = new Estimation
        {
            EarliestDateOfBirth = new DateOnly(2024, 1, 23),
            LatestDateOfBirth = new DateOnly(2024, 1, 25),
            EarliestFullyWeanedDate = new DateOnly(2024, 2, 21),
            EarliestSeparateSexesDate = new DateOnly(2024, 2, 24),
            EarliestRehomeDate = new DateOnly(2024, 3, 8)
        };

        var display = LitterProfileDisplay.Create(litter, estimates, showEstimates: true, offspringCount: 1);

        display.ShowContent.ShouldBeTrue();
        display.ShowNotFound.ShouldBeFalse();
        display.Title.ShouldBe("Spring Litter");
        display.DamText.ShouldBe("Alice");
        display.ShowDam.ShouldBeTrue();
        display.ShowDamActions.ShouldBeFalse();
        display.SireText.ShouldBe("Bob");
        display.ShowSire.ShouldBeTrue();
        display.ShowSireActions.ShouldBeFalse();
        display.PairingText.ShouldBe("2 Jan 2024");
        display.BirthText.ShouldBe("25 Jan 2024");
        display.StillbornText.ShouldBe("2");
        display.ShowStillborn.ShouldBeTrue();
        display.NotesText.ShouldBe("Some notes");
        display.ShowNotes.ShouldBeTrue();
        display.ShowEstimates.ShouldBeTrue();
        display.EarliestBirthText.ShouldBe("23 Jan 2024");
        display.ShowEarliestBirth.ShouldBeTrue();
        display.LatestBirthText.ShouldBe("25 Jan 2024");
        display.ShowLatestBirth.ShouldBeTrue();
        display.WeanedText.ShouldBe("21 Feb 2024");
        display.ShowWeaned.ShouldBeTrue();
        display.SeparateSexesText.ShouldBe("24 Feb 2024");
        display.ShowSeparateSexes.ShouldBeTrue();
        display.RehomeText.ShouldBe("8 Mar 2024");
        display.ShowRehome.ShouldBeTrue();
        display.ShowNoOffspring.ShouldBeFalse();
    }

    [Fact]
    public void Profile_display_uses_fallbacks_and_empty_state_flags()
    {
        var litter = new Litter(new LitterIdentity(11));

        var display = LitterProfileDisplay.Create(litter, new Estimation(), showEstimates: false, offspringCount: 0);

        display.ShowContent.ShouldBeTrue();
        display.Title.ShouldBe("Anonymous litter");
        display.ShowDam.ShouldBeFalse();
        display.ShowDamActions.ShouldBeTrue();
        display.ShowSire.ShouldBeFalse();
        display.ShowSireActions.ShouldBeTrue();
        display.PairingText.ShouldBe("Not set");
        display.BirthText.ShouldBe("Not set");
        display.ShowStillborn.ShouldBeFalse();
        display.ShowNotes.ShouldBeFalse();
        display.ShowEstimates.ShouldBeFalse();
        display.ShowEarliestBirth.ShouldBeFalse();
        display.ShowLatestBirth.ShouldBeFalse();
        display.ShowWeaned.ShouldBeFalse();
        display.ShowSeparateSexes.ShouldBeFalse();
        display.ShowRehome.ShouldBeFalse();
        display.ShowNoOffspring.ShouldBeTrue();
    }

    [Fact]
    public void Profile_display_handles_unnamed_parents()
    {
        var litter = new Litter(
            new LitterIdentity(12),
            dam: (new RatIdentity(1), null),
            sire: (new RatIdentity(2), null));

        var display = LitterProfileDisplay.Create(litter, new Estimation(), showEstimates: false, offspringCount: 0);

        display.DamText.ShouldBe("Unnamed Dam");
        display.SireText.ShouldBe("Unnamed Sire");
        display.ShowDam.ShouldBeTrue();
        display.ShowSire.ShouldBeTrue();
    }

    [Fact]
    public void NotFound_display_sets_not_found_flags()
    {
        var display = LitterProfileDisplay.NotFound;

        display.ShowNotFound.ShouldBeTrue();
        display.ShowContent.ShouldBeFalse();
    }

    [Fact]
    public void Edit_display_reflects_parent_presence_and_actions()
    {
        var litter = new Litter(
            new LitterIdentity(20),
            dam: (new RatIdentity(1), "Alice"));

        var display = EditLitterDisplay.Create(litter);

        display.DamText.ShouldBe("Alice");
        display.ShowDam.ShouldBeTrue();
        display.ShowDamActions.ShouldBeFalse();
        display.SireText.ShouldBe(string.Empty);
        display.ShowSire.ShouldBeFalse();
        display.ShowSireActions.ShouldBeTrue();
    }

    [Fact]
    public void Edit_display_falls_back_to_unnamed_parents()
    {
        var litter = new Litter(
            new LitterIdentity(21),
            dam: (new RatIdentity(1), null),
            sire: (new RatIdentity(2), null));

        var display = EditLitterDisplay.Create(litter);

        display.DamText.ShouldBe("Unnamed Dam");
        display.SireText.ShouldBe("Unnamed Sire");
    }
}
