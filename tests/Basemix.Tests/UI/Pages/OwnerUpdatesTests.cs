using System.Diagnostics.CodeAnalysis;
using Basemix.Lib.Rats;
using Basemix.Pages;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.UI.Pages;

public class OwnerUpdatesTests : RazorPageTests<OwnerUpdates>
{
    private readonly Faker faker = new();
    private readonly MemoryPersistenceBackplane backplane = new();
    private MemoryOwnerUpdatesRepository updatesRepository = null!;
    private Rat rat = null!;

    [SuppressMessage("Usage", "BL0005:Component parameter should not be set outside of its component.")]
    protected override OwnerUpdates CreatePage()
    {
        this.updatesRepository = new MemoryOwnerUpdatesRepository(this.backplane);

        this.rat = this.faker.Rat(id: this.faker.Id());
        this.backplane.Seed(this.rat);

        return new()
        {
            RatId = this.rat.Id,
            UpdatesRepository = this.updatesRepository
        };
    }

    [Fact]
    public async Task Loads_rat_and_its_updates()
    {
        var expected = await this.updatesRepository.AddUpdate(this.rat.Id, this.faker.Lorem.Sentence());

        await RazorEngine.InvokeOnParametersSetAsync(this.Page);

        this.Page.RatLoaded.ShouldBeTrue();
        this.Page.RatName.ShouldBe(this.rat.Name);
        this.Page.Updates.ShouldHaveSingleItem().Id.ShouldBe(expected.Id);
    }

    [Fact]
    public async Task Rat_is_not_loaded_when_rat_does_not_exist()
    {
        this.backplane.Rats.Remove(this.rat.Id);

        await this.Page.LoadUpdates();

        this.Page.RatLoaded.ShouldBeFalse();
        this.Page.RatName.ShouldBeNull();
        this.Page.Updates.ShouldBeEmpty();
    }

    [Fact]
    public async Task Does_not_load_updates_for_another_rat()
    {
        var otherRat = this.faker.Rat(id: this.faker.Id());
        this.backplane.Seed(otherRat);
        await this.updatesRepository.AddUpdate(otherRat.Id, "other rat update");
        var expected = await this.updatesRepository.AddUpdate(this.rat.Id, "this rat update");

        await RazorEngine.InvokeOnParametersSetAsync(this.Page);

        this.Page.Updates.ShouldHaveSingleItem().Id.ShouldBe(expected.Id);
    }

    [Fact]
    public async Task Can_add_an_update_with_a_date()
    {
        var text = this.faker.Lorem.Paragraphs();
        var date = this.faker.Date.PastDateOnly();
        this.Page.NewUpdateText = text;
        this.Page.NewUpdateDate = date;

        await this.Page.AddUpdate();

        this.Page.ErrorMessage.ShouldBeNull();
        this.Page.NewUpdateText.ShouldBeNull();
        this.Page.NewUpdateDate.ShouldBeNull();
        var update = this.Page.Updates.ShouldHaveSingleItem();
        update.ShouldSatisfyAllConditions(
            () => update.RatId.ShouldBe(this.rat.Id),
            () => update.Text.ShouldBe(text),
            () => update.Date.ShouldBe(date));
    }

    [Fact]
    public async Task Can_add_an_update_without_a_date()
    {
        this.Page.NewUpdateText = "Email update with no date";
        this.Page.NewUpdateDate = null;

        await this.Page.AddUpdate();

        var update = this.Page.Updates.ShouldHaveSingleItem();
        update.ShouldSatisfyAllConditions(
            () => update.Date.ShouldBeNull(),
            () => update.Text.ShouldBe("Email update with no date"));
    }

    [Fact]
    public async Task Rejects_an_empty_update()
    {
        this.Page.NewUpdateText = "   ";

        await this.Page.AddUpdate();

        this.Page.ErrorMessage.ShouldBe("Enter the update text.");
        this.Page.Updates.ShouldBeEmpty();
        this.updatesRepository.Updates.ShouldBeEmpty();
    }

    [Fact]
    public async Task Updates_are_shown_in_repository_sort_order()
    {
        var earlier = await this.updatesRepository.AddUpdate(this.rat.Id, "earlier", new DateOnly(2026, 1, 1));
        var undated = await this.updatesRepository.AddUpdate(this.rat.Id, "undated");
        var later = await this.updatesRepository.AddUpdate(this.rat.Id, "later", new DateOnly(2026, 2, 1));

        await this.Page.LoadUpdates();

        this.Page.Updates.Select(x => x.Id).ShouldBe(new[] { later.Id, earlier.Id, undated.Id });
    }

    [Fact]
    public async Task Can_edit_update_text_and_date()
    {
        var update = await this.updatesRepository.AddUpdate(this.rat.Id, "original", new DateOnly(2026, 1, 1));
        await RazorEngine.InvokeOnParametersSetAsync(this.Page);

        this.Page.BeginEdit(this.Page.Updates.ShouldHaveSingleItem());
        this.Page.EditingUpdateText.ShouldBe("original");
        this.Page.EditingUpdateDate.ShouldBe(new DateOnly(2026, 1, 1));

        this.Page.EditingUpdateText = "edited";
        this.Page.EditingUpdateDate = new DateOnly(2026, 3, 4);
        await this.Page.SaveEdit();

        this.Page.ErrorMessage.ShouldBeNull();
        this.Page.EditingUpdateId.ShouldBeNull();
        this.Page.Updates.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            x => x.Id.ShouldBe(update.Id),
            x => x.Text.ShouldBe("edited"),
            x => x.Date.ShouldBe(new DateOnly(2026, 3, 4)));
    }

    [Fact]
    public async Task Can_remove_an_updates_date_while_editing()
    {
        await this.updatesRepository.AddUpdate(this.rat.Id, "original", new DateOnly(2026, 1, 1));
        await RazorEngine.InvokeOnParametersSetAsync(this.Page);

        this.Page.BeginEdit(this.Page.Updates.ShouldHaveSingleItem());
        this.Page.EditingUpdateDate = null;
        await this.Page.SaveEdit();

        this.Page.Updates.ShouldHaveSingleItem().Date.ShouldBeNull();
    }

    [Fact]
    public async Task Rejects_empty_text_while_editing()
    {
        await this.updatesRepository.AddUpdate(this.rat.Id, "original", new DateOnly(2026, 1, 1));
        await RazorEngine.InvokeOnParametersSetAsync(this.Page);

        this.Page.BeginEdit(this.Page.Updates.ShouldHaveSingleItem());
        this.Page.EditingUpdateText = "   ";
        await this.Page.SaveEdit();

        this.Page.ErrorMessage.ShouldBe("Enter the update text.");
        this.Page.EditingUpdateId.ShouldNotBeNull();
        this.Page.Updates.ShouldHaveSingleItem().Text.ShouldBe("original");
    }

    [Fact]
    public async Task Cancelling_edit_leaves_update_unchanged()
    {
        await this.updatesRepository.AddUpdate(this.rat.Id, "original", new DateOnly(2026, 1, 1));
        await RazorEngine.InvokeOnParametersSetAsync(this.Page);

        this.Page.BeginEdit(this.Page.Updates.ShouldHaveSingleItem());
        this.Page.EditingUpdateText = "changed";
        this.Page.CancelEdit();

        this.Page.EditingUpdateId.ShouldBeNull();
        this.Page.EditingUpdateText.ShouldBeNull();
        this.Page.EditingUpdateDate.ShouldBeNull();
        this.Page.Updates.ShouldHaveSingleItem().Text.ShouldBe("original");
    }

    [Fact]
    public async Task Can_delete_update()
    {
        await this.updatesRepository.AddUpdate(this.rat.Id, "delete me");
        await RazorEngine.InvokeOnParametersSetAsync(this.Page);
        var update = this.Page.Updates.ShouldHaveSingleItem();

        await this.Page.DeleteUpdate(update);

        this.Page.Updates.ShouldBeEmpty();
        this.updatesRepository.Updates.ShouldBeEmpty();
    }

    [Fact]
    public async Task Requesting_delete_update_requires_confirmation_before_deleting()
    {
        await this.updatesRepository.AddUpdate(this.rat.Id, "delete me", new DateOnly(2026, 2, 3));
        await RazorEngine.InvokeOnParametersSetAsync(this.Page);
        var update = this.Page.Updates.ShouldHaveSingleItem();

        this.Page.RequestDeleteUpdate(update);

        this.Page.PendingConfirmation.ShouldNotBeNull();
        this.Page.PendingConfirmation.Title.ShouldBe("Delete update?");
        this.Page.PendingConfirmation.Message.ShouldContain("2026");
        this.updatesRepository.Updates.ShouldContainKey(update.Id);

        await this.Page.ConfirmPendingAction();

        this.Page.PendingConfirmation.ShouldBeNull();
        this.Page.Updates.ShouldBeEmpty();
        this.updatesRepository.Updates.ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancelling_delete_update_leaves_update_in_place()
    {
        await this.updatesRepository.AddUpdate(this.rat.Id, "keep me");
        await RazorEngine.InvokeOnParametersSetAsync(this.Page);
        var update = this.Page.Updates.ShouldHaveSingleItem();

        this.Page.RequestDeleteUpdate(update);
        this.Page.CancelPendingAction();

        this.Page.PendingConfirmation.ShouldBeNull();
        this.updatesRepository.Updates.ShouldContainKey(update.Id);
    }
}
