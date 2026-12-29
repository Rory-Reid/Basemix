using Basemix.Lib.Owners;
using Basemix.Lib.Rats;
using Basemix.Owners;
using Shouldly;

namespace Basemix.Tests.Owners;

public class OwnerProfileDisplayTests
{
    [Fact]
    public void Builds_contact_details_links_and_rats()
    {
        var owner = new Owner(new OwnerIdentity(1))
        {
            Name = "  Alice  ",
            Email = "alice@example.com",
            Phone = "0123456789",
            Notes = "Some notes"
        };
        owner.Rats.Add(new OwnedRat(new RatIdentity(10), "  Ratty  "));

        var display = OwnerProfileDisplay.Create(owner);

        display.DisplayName.ShouldBe("Alice");
        display.ShowEmailRow.ShouldBeTrue();
        display.CanEmail.ShouldBeTrue();
        display.Email.ShouldBe("alice@example.com");
        display.EmailUri.ShouldBe("mailto:alice@example.com");
        display.ShowPhoneRow.ShouldBeTrue();
        display.CanCall.ShouldBeTrue();
        display.Phone.ShouldBe("0123456789");
        display.PhoneUri.ShouldBe("tel:0123456789");
        display.ShowNotesRow.ShouldBeTrue();
        display.Notes.ShouldBe("Some notes");
        display.ShowNoContact.ShouldBeFalse();
        display.ShowNoRats.ShouldBeFalse();
        display.Rats.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            rat => rat.Id.ShouldBe(10),
            rat => rat.DisplayName.ShouldBe("Ratty"));
    }

    [Fact]
    public void Missing_contact_details_hide_rows_and_show_no_contact_flag()
    {
        var owner = new Owner(new OwnerIdentity(1));

        var display = OwnerProfileDisplay.Create(owner);

        display.EmailUri.ShouldBeNull();
        display.PhoneUri.ShouldBeNull();
        display.ShowEmailRow.ShouldBeFalse();
        display.CanEmail.ShouldBeFalse();
        display.ShowPhoneRow.ShouldBeFalse();
        display.CanCall.ShouldBeFalse();
        display.ShowNotesRow.ShouldBeFalse();
        display.ShowNoContact.ShouldBeTrue();
        display.ShowNoRats.ShouldBeTrue();
    }

    [Fact]
    public void Blank_names_fall_back_to_unnamed_labels()
    {
        var owner = new Owner(new OwnerIdentity(1)) { Name = "   " };
        owner.Rats.Add(new OwnedRat(new RatIdentity(10), null));

        var display = OwnerProfileDisplay.Create(owner);

        display.DisplayName.ShouldBe("Unnamed owner");
        display.Rats.ShouldHaveSingleItem().DisplayName.ShouldBe("Unnamed rat");
    }

    [Fact]
    public void Empty_display_has_no_rows_or_rats()
    {
        var display = OwnerProfileDisplay.Empty;

        display.DisplayName.ShouldBe(string.Empty);
        display.ShowNoContact.ShouldBeTrue();
        display.ShowNoRats.ShouldBeTrue();
        display.EmailUri.ShouldBeNull();
        display.PhoneUri.ShouldBeNull();
    }
}
