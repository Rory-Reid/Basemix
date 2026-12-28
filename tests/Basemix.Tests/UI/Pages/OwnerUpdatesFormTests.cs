using System.Diagnostics.CodeAnalysis;
using Basemix.Lib.Rats;
using Basemix.OwnerUpdates;
using Basemix.Shared;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.UI.Pages;

public class OwnerUpdatesFormTests : ViewModelTests<OwnerUpdatesViewModel>
{
    private readonly Faker faker = new();
    private readonly MemoryPersistenceBackplane backplane = new();
    private MemoryOwnerUpdatesRepository updatesRepository = null!;
    private Rat rat = null!;

    [SuppressMessage("Usage", "BL0005:Component parameter should not be set outside of its component.")]
    protected override OwnerUpdatesViewModel CreatePage()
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
    public async Task Validation_failure_keeps_add_form_text_and_date()
    {
        var date = new DateOnly(2026, 4, 5);
        this.Page.FormText = "   ";
        this.Page.FormDate = date;

        await this.Page.AddUpdate();

        this.Page.ErrorMessage.ShouldBe("Enter the update text.");
        this.Page.HasError.ShouldBeTrue();
        this.Page.FormText.ShouldBe("   ");
        this.Page.FormDate.ShouldBe(date);
        this.Page.UpdateItems.ShouldBeEmpty();
        this.Page.ShowNoUpdates.ShouldBeTrue();
    }

    [Fact]
    public async Task Form_state_switches_between_add_and_edit_modes()
    {
        var update = await this.updatesRepository.AddUpdate(
            this.rat.Id, "original", new DateOnly(2026, 1, 1));
        await this.Page.InitializeAsync();

        this.Page.FormText = "draft add";
        this.Page.FormDate = new DateOnly(2026, 2, 2);
        this.Page.ShouldSatisfyAllConditions(
            page => page.IsEditing.ShouldBeFalse(),
            page => page.FormHeader.ShouldBe("Add an update"),
            page => page.SaveButtonText.ShouldBe("Add update"),
            page => page.ShowCancelEdit.ShouldBeFalse(),
            page => page.FormText.ShouldBe("draft add"),
            page => page.FormDate.ShouldBe(new DateOnly(2026, 2, 2)));

        this.Page.BeginEdit(update);

        this.Page.ShouldSatisfyAllConditions(
            page => page.IsEditing.ShouldBeTrue(),
            page => page.FormHeader.ShouldBe("Edit update"),
            page => page.SaveButtonText.ShouldBe("Save update"),
            page => page.ShowCancelEdit.ShouldBeTrue(),
            page => page.FormText.ShouldBe("original"),
            page => page.FormDate.ShouldBe(new DateOnly(2026, 1, 1)));

        this.Page.FormText = "edited";
        this.Page.FormDate = new DateOnly(2026, 3, 4);
        this.Page.EditingUpdateText.ShouldBe("edited");
        this.Page.EditingUpdateDate.ShouldBe(new DateOnly(2026, 3, 4));

        this.Page.CancelEdit();

        this.Page.ShouldSatisfyAllConditions(
            page => page.IsEditing.ShouldBeFalse(),
            page => page.FormHeader.ShouldBe("Add an update"),
            page => page.SaveButtonText.ShouldBe("Add update"),
            page => page.ShowCancelEdit.ShouldBeFalse(),
            page => page.FormText.ShouldBe("draft add"),
            page => page.FormDate.ShouldBe(new DateOnly(2026, 2, 2)),
            page => page.EditingUpdateText.ShouldBeNull(),
            page => page.EditingUpdateDate.ShouldBeNull());
    }

    [Fact]
    public async Task Load_updates_builds_formatted_display_items()
    {
        var dated = await this.updatesRepository.AddUpdate(
            this.rat.Id, "dated", new DateOnly(2026, 1, 2));
        var undated = await this.updatesRepository.AddUpdate(this.rat.Id, "undated");

        await this.Page.InitializeAsync();

        this.Page.UpdateItems.Select(item => item.Id).ShouldBe(new[] { dated.Id.Value, undated.Id.Value });
        this.Page.UpdateItems[0].ShouldSatisfyAllConditions(
            item => item.Text.ShouldBe("dated"),
            item => item.DateText.ShouldBe(DateDisplay.FormatDate(new DateOnly(2026, 1, 2))));
        this.Page.UpdateItems[1].ShouldSatisfyAllConditions(
            item => item.Text.ShouldBe("undated"),
            item => item.DateText.ShouldBe("No date"));
        this.Page.ShowNoUpdates.ShouldBeFalse();
    }

    [Fact]
    public async Task Successful_add_resets_form_and_exposes_status_for_toast()
    {
        var date = new DateOnly(2026, 3, 4);
        this.Page.FormText = "new update";
        this.Page.FormDate = date;

        await this.Page.SaveForm();

        this.Page.ShouldSatisfyAllConditions(
            page => page.ErrorMessage.ShouldBeNull(),
            page => page.HasError.ShouldBeFalse(),
            page => page.FormText.ShouldBeNull(),
            page => page.FormDate.ShouldBeNull(),
            page => page.StatusMessage.ShouldBe("Update added."),
            page => page.ShowNoUpdates.ShouldBeFalse());
        this.Page.UpdateItems.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            item => item.Text.ShouldBe("new update"),
            item => item.DateText.ShouldBe(DateDisplay.FormatDate(date)));
    }

    [Fact]
    public async Task Successful_edit_returns_to_add_mode_and_exposes_status_for_toast()
    {
        await this.updatesRepository.AddUpdate(this.rat.Id, "original", new DateOnly(2026, 1, 1));
        await this.Page.InitializeAsync();

        this.Page.BeginEdit(this.Page.Updates.ShouldHaveSingleItem());
        this.Page.FormText = "edited";
        this.Page.FormDate = new DateOnly(2026, 3, 4);
        await this.Page.SaveForm();

        this.Page.ShouldSatisfyAllConditions(
            page => page.ErrorMessage.ShouldBeNull(),
            page => page.IsEditing.ShouldBeFalse(),
            page => page.FormHeader.ShouldBe("Add an update"),
            page => page.FormText.ShouldBeNull(),
            page => page.FormDate.ShouldBeNull(),
            page => page.StatusMessage.ShouldBe("Update saved."));
        this.Page.UpdateItems.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            item => item.Text.ShouldBe("edited"),
            item => item.DateText.ShouldBe(DateDisplay.FormatDate(new DateOnly(2026, 3, 4))));
    }

    [Fact]
    public async Task Delete_update_exposes_status_and_empty_state()
    {
        await this.updatesRepository.AddUpdate(this.rat.Id, "delete me");
        await this.Page.InitializeAsync();
        var update = this.Page.Updates.ShouldHaveSingleItem();

        await this.Page.DeleteUpdate(update);

        this.Page.StatusMessage.ShouldBe("Update deleted.");
        this.Page.UpdateItems.ShouldBeEmpty();
        this.Page.ShowNoUpdates.ShouldBeTrue();
        this.Page.ShowUpdatesContent.ShouldBeTrue();
    }

    [Fact]
    public async Task Refresh_preserving_draft_keeps_typed_form_state()
    {
        await this.Page.InitializeAsync();
        this.Page.FormText = "Draft update";
        this.Page.FormDate = new DateOnly(2026, 5, 6);

        await this.Page.RefreshPreservingDraftAsync();

        this.Page.RatLoaded.ShouldBeTrue();
        this.Page.FormText.ShouldBe("Draft update");
        this.Page.FormDate.ShouldBe(new DateOnly(2026, 5, 6));
    }

    [Fact]
    public async Task Recreated_view_model_restores_draft_from_draft_store()
    {
        var store = new OwnerUpdatesDraftStore();
        var first = new OwnerUpdatesViewModel
        {
            RatId = this.rat.Id,
            UpdatesRepository = this.updatesRepository,
            DraftStore = store
        };
        await first.InitializeAsync();
        first.FormText = "Unsent draft";
        first.FormDate = new DateOnly(2026, 7, 8);

        var recreated = new OwnerUpdatesViewModel
        {
            RatId = this.rat.Id,
            UpdatesRepository = this.updatesRepository,
            DraftStore = store
        };
        await recreated.InitializeAsync();

        recreated.FormText.ShouldBe("Unsent draft");
        recreated.FormDate.ShouldBe(new DateOnly(2026, 7, 8));
    }
}
