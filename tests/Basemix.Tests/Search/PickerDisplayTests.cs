using Basemix.Lib.Owners;
using Basemix.Lib.Rats;
using Basemix.Search;
using Shouldly;

namespace Basemix.Tests.Search;

public class PickerDisplayTests
{
    [Fact]
    public void Rat_picker_item_formats_name_sex_and_birth_date()
    {
        var result = new RatSearchResult(
            new RatIdentity(12),
            "  Pepper  ",
            Sex.Doe,
            new DateOnly(2020, 1, 2));

        var item = new RatPickerItem(result);

        item.Result.ShouldBeSameAs(result);
        item.Name.ShouldBe("Pepper");
        item.SexText.ShouldBe("Doe");
        item.HasSex.ShouldBeTrue();
        item.DateOfBirthText.ShouldBe("Born 2 Jan 2020");
        item.HasDateOfBirth.ShouldBeTrue();
    }

    [Fact]
    public void Rat_picker_item_handles_missing_name_sex_and_birth_date()
    {
        var result = new RatSearchResult(new RatIdentity(12), null, null, null);

        var item = new RatPickerItem(result);

        item.Name.ShouldBe("Unnamed rat");
        item.SexText.ShouldBeNull();
        item.HasSex.ShouldBeFalse();
        item.DateOfBirthText.ShouldBeNull();
        item.HasDateOfBirth.ShouldBeFalse();
    }

    [Fact]
    public void Owner_picker_item_trims_name_and_falls_back_when_missing()
    {
        var named = new OwnerSearchResult(new OwnerIdentity(4), "  Rory Reid  ");
        var unnamed = new OwnerSearchResult(new OwnerIdentity(5), "   ");

        var namedItem = new OwnerPickerItem(named);
        var unnamedItem = new OwnerPickerItem(unnamed);

        namedItem.Result.ShouldBeSameAs(named);
        namedItem.Name.ShouldBe("Rory Reid");
        unnamedItem.Result.ShouldBeSameAs(unnamed);
        unnamedItem.Name.ShouldBe("Unnamed owner");
    }
}
