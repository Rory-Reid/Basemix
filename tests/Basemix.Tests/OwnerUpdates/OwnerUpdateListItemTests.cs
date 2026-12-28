using Basemix.Lib.OwnerUpdates;
using Basemix.Lib.Rats;
using Basemix.OwnerUpdates;
using Basemix.Shared;
using Shouldly;

namespace Basemix.Tests.OwnerUpdates;

public class OwnerUpdateListItemTests
{
    [Fact]
    public void Dated_update_formats_shared_display_date_and_copies_fields()
    {
        var date = new DateOnly(2026, 2, 3);
        var update = new OwnerUpdate(new OwnerUpdateIdentity(42), new RatIdentity(1), date, "Some update");

        var item = new OwnerUpdateListItem(update);

        item.Id.ShouldBe(42);
        item.DateText.ShouldBe(DateDisplay.FormatDate(date));
        item.Text.ShouldBe("Some update");
    }

    [Fact]
    public void Undated_update_uses_no_date_text()
    {
        var update = new OwnerUpdate(new OwnerUpdateIdentity(7), new RatIdentity(1), null, "Undated");

        var item = new OwnerUpdateListItem(update);

        item.Id.ShouldBe(7);
        item.DateText.ShouldBe("No date");
        item.Text.ShouldBe("Undated");
    }

    [Fact]
    public void Anonymous_update_uses_zero_id()
    {
        var update = new OwnerUpdate(ratId: new RatIdentity(1), text: "Anonymous");

        var item = new OwnerUpdateListItem(update);

        item.Id.ShouldBe(0);
        item.DateText.ShouldBe("No date");
    }

    [Fact]
    public void Format_date_returns_no_date_when_missing()
    {
        OwnerUpdateListItem.FormatDate(null).ShouldBe("No date");
        OwnerUpdateListItem.FormatDate(new DateOnly(2026, 5, 6))
            .ShouldBe(DateDisplay.FormatDate(new DateOnly(2026, 5, 6)));
    }
}
