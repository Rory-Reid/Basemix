using Basemix.Lib.Settings.Persistence;
using Basemix.Settings;
using Shouldly;

namespace Basemix.Tests.Settings;

public class DeathReasonRowTests
{
    [Fact]
    public void Builtin_visible_row_is_not_editable_and_offers_hide()
    {
        var source = new DeathReason(1, "builtin:aged", "Old age", isBuiltin: true, hidden: false);

        var row = new DeathReasonRow(source);

        row.Source.ShouldBeSameAs(source);
        row.Reason.ShouldBe("Old age");
        row.TypeLabel.ShouldBe("Built-in");
        row.IsHidden.ShouldBeFalse();
        row.CanRename.ShouldBeFalse();
        row.CanDelete.ShouldBeFalse();
        row.VisibilityGlyph.ShouldBe("\ue8f5");
        row.VisibilityDescription.ShouldBe("Hide reason");
    }

    [Fact]
    public void Custom_hidden_row_is_editable_and_offers_restore()
    {
        var source = new DeathReason(2, "local:1", "Accident", isBuiltin: false, hidden: true);

        var row = new DeathReasonRow(source);

        row.Reason.ShouldBe("Accident");
        row.TypeLabel.ShouldBe("Custom");
        row.IsHidden.ShouldBeTrue();
        row.CanRename.ShouldBeTrue();
        row.CanDelete.ShouldBeTrue();
        row.VisibilityGlyph.ShouldBe("\ue8f4");
        row.VisibilityDescription.ShouldBe("Restore reason");
    }
}
