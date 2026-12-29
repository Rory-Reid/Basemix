using Basemix.Lib.Rats;
using Basemix.Settings;
using Basemix.Lib.Settings.Persistence;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.UI.Pages;

public class DeathReasonsTests : ViewModelTests<DeathReasonsViewModel>
{
    private readonly Faker faker = new();
    private readonly MemoryPersistenceBackplane backplane = new();
    private MemoryOptionsRepository repository = null!;

    protected override DeathReasonsViewModel CreatePage()
    {
        this.repository = new MemoryOptionsRepository(this.backplane);
        return new DeathReasonsViewModel()
        {
            Repository = this.repository
        };
    }

    [Fact]
    public async Task Loads_visible_reasons_only_until_show_hidden_is_enabled()
    {
        var visible = this.faker.DeathReason(name: "Visible", isBuiltin: true);
        var hidden = this.faker.DeathReason(name: "Hidden", hidden: true);
        this.backplane.Seed(visible);
        this.backplane.Seed(hidden);

        await this.Page.InitializeAsync();

        this.Page.Reasons.ShouldContain(visible);
        this.Page.Reasons.ShouldNotContain(hidden);

        this.Page.ShowHidden = true;
        await this.Page.LoadReasons();

        this.Page.Reasons.ShouldContain(visible);
        this.Page.Reasons.ShouldContain(hidden);
    }

    [Fact]
    public async Task Adds_a_trimmed_custom_death_reason()
    {
        this.Page.NewReason = "  Old age  ";

        await this.Page.AddReason();

        this.Page.ErrorMessage.ShouldBeNull();
        this.Page.NewReason.ShouldBeNull();
        this.Page.Reasons.ShouldContain(r =>
            r.Reason == "Old age" && !r.IsBuiltin && !r.Hidden && r.Code.StartsWith("local:"));
    }

    [Fact]
    public async Task Rejects_an_empty_death_reason()
    {
        this.Page.NewReason = "   ";

        await this.Page.AddReason();

        this.Page.ErrorMessage.ShouldBe("Enter a name for the death reason.");
        this.backplane.DeathReasons.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rejects_a_duplicate_death_reason()
    {
        var existing = this.faker.DeathReason(name: "Accident");
        this.backplane.Seed(existing);
        await this.Page.InitializeAsync();

        this.Page.NewReason = " accident ";
        await this.Page.AddReason();

        this.Page.ErrorMessage.ShouldBe("A death reason with this name already exists.");
        this.backplane.DeathReasons.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Tells_the_user_about_a_hidden_duplicate_death_reason()
    {
        var existing = this.faker.DeathReason(name: "Accident", hidden: true);
        this.backplane.Seed(existing);
        await this.Page.InitializeAsync();

        this.Page.NewReason = "Accident";
        await this.Page.AddReason();

        this.Page.ErrorMessage.ShouldBe(
            "A hidden death reason with this name already exists. Show hidden reasons to restore it.");
        this.backplane.DeathReasons.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Renames_a_custom_death_reason_keeping_its_code()
    {
        var reason = this.faker.DeathReason(name: "Old age");
        this.backplane.Seed(reason);
        await this.Page.InitializeAsync();

        this.Page.BeginRename(reason);
        this.Page.EditingReason.ShouldBe(reason.Reason);
        this.Page.EditingReason = "  Age related  ";
        await this.Page.SaveRename();

        this.Page.ErrorMessage.ShouldBeNull();
        this.Page.EditingReasonId.ShouldBeNull();
        this.backplane.DeathReasons[reason.Id].ShouldSatisfyAllConditions(
            stored => stored.Reason.ShouldBe("Age related"),
            stored => stored.Code.ShouldBe(reason.Code));
    }

    [Fact]
    public async Task Cancelling_a_rename_leaves_the_reason_unchanged_and_exits_edit_mode()
    {
        var reason = this.faker.DeathReason(name: "Old age");
        this.backplane.Seed(reason);
        await this.Page.InitializeAsync();

        this.Page.BeginRename(reason);
        this.Page.EditingReason = "Age related";
        this.Page.CancelRename();

        this.Page.EditingReasonId.ShouldBeNull();
        this.Page.EditingReason.ShouldBeNull();
        this.backplane.DeathReasons[reason.Id].Reason.ShouldBe("Old age");
    }

    [Fact]
    public async Task Cannot_start_renaming_a_builtin_death_reason()
    {
        var reason = this.faker.DeathReason(name: "Accident", isBuiltin: true);
        this.backplane.Seed(reason);
        await this.Page.InitializeAsync();

        this.Page.BeginRename(reason);

        this.Page.EditingReasonId.ShouldBeNull();
        this.Page.EditingReason.ShouldBeNull();
    }

    [Fact]
    public async Task Rejects_renaming_to_an_existing_name()
    {
        var first = this.faker.DeathReason(name: "Old age");
        var second = this.faker.DeathReason(name: "Other");
        this.backplane.Seed(first);
        this.backplane.Seed(second);
        await this.Page.InitializeAsync();

        this.Page.BeginRename(first);
        this.Page.EditingReason = "other";
        await this.Page.SaveRename();

        this.Page.ErrorMessage.ShouldBe("A death reason with this name already exists.");
        this.backplane.DeathReasons[first.Id].Reason.ShouldBe("Old age");
    }

    [Fact]
    public async Task Hides_and_restores_a_death_reason()
    {
        var reason = this.faker.DeathReason(name: "Accident", isBuiltin: true);
        this.backplane.Seed(reason);
        await this.Page.InitializeAsync();

        await this.Page.HideReason(reason);

        this.Page.Reasons.ShouldBeEmpty();
        this.Page.ShowEmpty.ShouldBeTrue();
        this.backplane.DeathReasons[reason.Id].Hidden.ShouldBeTrue();

        this.Page.ShowHidden = true;
        await this.Page.LoadReasons();
        this.Page.ShowEmpty.ShouldBeFalse();
        await this.Page.RestoreReason(this.Page.Reasons.ShouldHaveSingleItem());

        this.backplane.DeathReasons[reason.Id].Hidden.ShouldBeFalse();
    }

    [Fact]
    public async Task Deletes_an_unused_custom_death_reason()
    {
        var reason = this.faker.DeathReason(name: "Old age");
        this.backplane.Seed(reason);
        await this.Page.InitializeAsync();

        await this.Page.DeleteReason(reason);

        this.Page.ErrorMessage.ShouldBeNull();
        this.Page.StatusMessage.ShouldBe("Deleted \"Old age\".");
        this.backplane.DeathReasons.ShouldNotContainKey(reason.Id);
    }

    [Fact]
    public async Task Requesting_delete_death_reason_requires_confirmation_before_deleting()
    {
        var reason = this.faker.DeathReason(name: "Old age");
        this.backplane.Seed(reason);
        await this.Page.InitializeAsync();

        this.Page.RequestDeleteReason(reason);

        this.Page.PendingConfirmation.ShouldNotBeNull();
        this.Page.PendingConfirmation.Title.ShouldBe("Delete death reason?");
        this.Page.PendingConfirmation.Message.ShouldContain("Old age");
        this.backplane.DeathReasons.ShouldContainKey(reason.Id);

        await this.Page.ConfirmPendingAction();

        this.Page.PendingConfirmation.ShouldBeNull();
        this.Page.StatusMessage.ShouldBe("Deleted \"Old age\".");
        this.backplane.DeathReasons.ShouldNotContainKey(reason.Id);
    }

    [Fact]
    public async Task Cancelling_delete_death_reason_leaves_reason_in_place()
    {
        var reason = this.faker.DeathReason(name: "Old age");
        this.backplane.Seed(reason);
        await this.Page.InitializeAsync();

        this.Page.RequestDeleteReason(reason);
        this.Page.CancelPendingAction();

        this.Page.PendingConfirmation.ShouldBeNull();
        this.backplane.DeathReasons.ShouldContainKey(reason.Id);
    }

    [Fact]
    public async Task Requesting_delete_of_builtin_death_reason_does_nothing()
    {
        var reason = this.faker.DeathReason(name: "Accident", isBuiltin: true);
        this.backplane.Seed(reason);
        await this.Page.InitializeAsync();

        this.Page.RequestDeleteReason(reason);

        this.Page.PendingConfirmation.ShouldBeNull();
        this.backplane.DeathReasons.ShouldContainKey(reason.Id);
    }

    [Fact]
    public async Task Cannot_delete_a_builtin_death_reason()
    {
        var reason = this.faker.DeathReason(name: "Accident", isBuiltin: true);
        this.backplane.Seed(reason);
        await this.Page.InitializeAsync();

        await this.Page.DeleteReason(reason);

        this.Page.ErrorMessage.ShouldBe("Built-in death reasons cannot be deleted. Hide it instead.");
        this.backplane.DeathReasons.ShouldContainKey(reason.Id);
    }

    [Fact]
    public async Task Cannot_delete_a_custom_death_reason_used_by_a_rat()
    {
        var reason = this.faker.DeathReason(name: "Old age");
        this.backplane.Seed(reason);
        var rat = this.faker.Rat();
        rat.DeathReason = new RatDeathReason(reason.Id, reason.Reason);
        this.backplane.Seed(rat);
        await this.Page.InitializeAsync();

        await this.Page.DeleteReason(reason);

        this.Page.ErrorMessage.ShouldBe(
            "\"Old age\" is used by at least one rat and cannot be deleted. Hide it instead.");
        this.backplane.DeathReasons.ShouldContainKey(reason.Id);
    }

    [Fact]
    public async Task Hiding_and_restoring_updates_the_existing_row_when_hidden_rows_are_shown()
    {
        var reason = this.faker.DeathReason(name: "Accident", isBuiltin: true);
        this.backplane.Seed(reason);
        this.Page.ShowHidden = true;
        await this.Page.InitializeAsync();
        var row = this.Page.Rows.ShouldHaveSingleItem();

        await this.Page.HideReason(row.Source);

        this.Page.Rows.ShouldHaveSingleItem().ShouldBeSameAs(row);
        row.IsHidden.ShouldBeTrue();
        row.Source.Hidden.ShouldBeTrue();
        this.Page.Reasons.ShouldHaveSingleItem().Hidden.ShouldBeTrue();

        await this.Page.RestoreReason(row.Source);

        this.Page.Rows.ShouldHaveSingleItem().ShouldBeSameAs(row);
        row.IsHidden.ShouldBeFalse();
        row.Source.Hidden.ShouldBeFalse();
        this.Page.Reasons.ShouldHaveSingleItem().Hidden.ShouldBeFalse();
    }
}
