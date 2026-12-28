using System.Diagnostics.CodeAnalysis;
using Basemix.Lib.Owners;
using Basemix.Owners;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.UI.Pages.Owners;

public class EditOwnerFormTests : ViewModelTests<EditOwnerViewModel>
{
    private readonly Faker faker = new();
    private readonly MemoryPersistenceBackplane backplane = new();
    private readonly TestNavigationManager nav = new();
    private MemoryOwnersRepository ownersRepository = null!;

    [SuppressMessage("Usage", "BL0005:Component parameter should not be set outside of its component.")]
    protected override EditOwnerViewModel CreatePage()
    {
        this.ownersRepository = new MemoryOwnersRepository(this.backplane);
        return new()
        {
            Id = this.faker.Id(),
            Repository = this.ownersRepository,
            Nav = this.nav,
        };
    }

    [Fact]
    public async Task Owner_form_syncs_with_classic_owner_contract()
    {
        this.ownersRepository.Seed(this.faker.Owner(id: this.Page.Id));
        await this.Page.InitializeAsync();

        var name = this.faker.Person.FullName;
        var email = this.faker.Person.Email;
        var phone = this.faker.Person.Phone;
        var notes = this.faker.Lorem.Paragraphs();
        this.Page.OwnerForm.Name = name;
        this.Page.OwnerForm.Email = email;
        this.Page.OwnerForm.Phone = phone;
        this.Page.OwnerForm.Notes = notes;

        this.Page.Owner.ShouldSatisfyAllConditions(
            owner => owner.Name.ShouldBe(name),
            owner => owner.Email.ShouldBe(email),
            owner => owner.Phone.ShouldBe(phone),
            owner => owner.Notes.ShouldBe(notes));

        await this.Page.SaveAndGoBack();

        this.ownersRepository.Owners[this.Page.Id].ShouldSatisfyAllConditions(
            owner => owner.Name.ShouldBe(name),
            owner => owner.Email.ShouldBe(email),
            owner => owner.Phone.ShouldBe(phone),
            owner => owner.Notes.ShouldBe(notes));
    }

    [Fact]
    public async Task Owner_form_notifies_when_native_fields_change()
    {
        this.ownersRepository.Seed(this.faker.Owner(id: this.Page.Id));
        await this.Page.InitializeAsync();
        var changed = new List<string?>();
        this.Page.OwnerForm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        this.Page.OwnerForm.Name = this.faker.Person.FullName;
        this.Page.OwnerForm.Email = this.faker.Person.Email;
        this.Page.OwnerForm.Phone = this.faker.Person.Phone;
        this.Page.OwnerForm.Notes = this.faker.Lorem.Sentence();

        changed.ShouldContain(nameof(OwnerForm.Name));
        changed.ShouldContain(nameof(OwnerForm.Email));
        changed.ShouldContain(nameof(OwnerForm.Phone));
        changed.ShouldContain(nameof(OwnerForm.Notes));
    }

    [Fact]
    public async Task Refresh_preserving_draft_keeps_form_edits_and_reloads_persisted_owner()
    {
        var owner = this.faker.Owner(id: this.Page.Id);
        this.ownersRepository.Seed(owner);
        await this.Page.InitializeAsync();
        var originalOwner = this.Page.Owner;

        this.Page.OwnerForm.Name = "Draft name";
        this.Page.OwnerForm.Email = "draft@example.com";
        this.Page.OwnerForm.Phone = "Draft phone";
        this.Page.OwnerForm.Notes = "Draft notes";

        var persisted = new Owner(owner.Id)
        {
            Name = "Changed while away",
            Email = "server@example.com",
            Phone = "Server phone",
            Notes = "Server notes"
        };
        this.ownersRepository.Owners[owner.Id] = persisted;

        await this.Page.RefreshPreservingDraftAsync();

        this.Page.Owner.ShouldNotBeSameAs(originalOwner);
        this.Page.ShowOwnerContent.ShouldBeTrue();
        this.Page.OwnerForm.ShouldSatisfyAllConditions(
            form => form.Name.ShouldBe("Draft name"),
            form => form.Email.ShouldBe("draft@example.com"),
            form => form.Phone.ShouldBe("Draft phone"),
            form => form.Notes.ShouldBe("Draft notes"));
        this.Page.Owner.ShouldSatisfyAllConditions(
            refreshed => refreshed.Name.ShouldBe("Draft name"),
            refreshed => refreshed.Email.ShouldBe("draft@example.com"),
            refreshed => refreshed.Phone.ShouldBe("Draft phone"),
            refreshed => refreshed.Notes.ShouldBe("Draft notes"));
    }

    [Fact]
    public async Task Missing_owner_updates_not_found_visibility_flags()
    {
        await this.Page.InitializeAsync();

        this.Page.OwnerLoaded.ShouldBeFalse();
        this.Page.ShowOwnerContent.ShouldBeFalse();
        this.Page.ShowOwnerNotFound.ShouldBeTrue();
        this.Page.OwnerForm.Name.ShouldBeNull();
    }
}
