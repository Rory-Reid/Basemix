using System.Diagnostics.CodeAnalysis;
using Basemix.Lib;
using Basemix.Lib.Media;
using Basemix.Lib.Owners;
using Basemix.Lib.Rats;
using Basemix.Rats;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.UI.Pages;

public class EditRatTests : ViewModelTests<EditRatViewModel>
{
    private readonly Faker faker = new();
    private readonly MemoryPersistenceBackplane backplane = new();
    private readonly TestNavigationManager nav = new();
    private MemoryRatsRepository ratsRepository = null!;
    private MemoryLittersRepository littersRepository = null!;
    private MemoryOwnersRepository ownersRepository = null!;
    private MemoryOptionsRepository optionsRepository = null!;
    private MemoryProfileRepository profileRepository = null!;
    private MemoryMediaRepository mediaRepository = null!;
    private NullPhotoPicker photoPicker = null!;

    [SuppressMessage("Usage", "BL0005:Component parameter should not be set outside of its component.")]
    protected override EditRatViewModel CreatePage()
    {
        this.ratsRepository = new MemoryRatsRepository(this.backplane);
        this.littersRepository = new MemoryLittersRepository(this.backplane);
        this.ownersRepository = new MemoryOwnersRepository(this.backplane);
        this.optionsRepository = new MemoryOptionsRepository(this.backplane);
        this.profileRepository = new MemoryProfileRepository(this.backplane);
        this.mediaRepository = new MemoryMediaRepository();
        this.photoPicker = new NullPhotoPicker();

        // TODO - edit rat shouldn't crash without a rat
        var rat = this.faker.Rat(id: this.faker.Id());
        this.ratsRepository.Rats[rat.Id] = rat;

        return new()
        {
            Id = rat.Id,
            Repository = this.ratsRepository,
            LittersRepository = this.littersRepository,
            OwnersRepository = this.ownersRepository,
            OptionsRepository = this.optionsRepository,
            ProfileRepository = this.profileRepository,
            MediaRepository = this.mediaRepository,
            PhotoPicker = this.photoPicker,
            ErrorContext = new ErrorContext(),
            Nav = this.nav
        };
    }

    [Fact]
    public async Task Loads_rat_into_form_on_parameters_set()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;

        await this.Page.InitializeAsync();
        
        this.Page.ShouldSatisfyAllConditions(
            page => page.Rat.ShouldBe(rat),
            page => page.RatForm.ShouldSatisfyAllConditions(
                form => form.Name.ShouldBe(rat.Name),
                form => form.Sex.ShouldBe(rat.Sex?.ToString()),
                form => form.DateOfBirth.ShouldBe(rat.DateOfBirth),
                form => form.Notes.ShouldBe(rat.Notes)));
    }

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, true)]
    public void Disables_create_litter_button_based_on_form_input(bool nameSet, bool sexSet, bool expectedDisabled) // TODO - wrong, why is this on notes?
    {
        this.Page.RatForm.Name = nameSet ? this.faker.Lorem.Word() : null;
        this.Page.RatForm.Sex = sexSet ? this.faker.PickNonDefault<Sex>().ToString() : null;
        
        this.Page.DisableCreateLitter.ShouldBe(expectedDisabled);
    }

    [Fact]
    public async Task Save_rat_button_saves()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        var newSex = this.faker.PickNonDefault<Sex>();
        this.Page.RatForm.Name = this.faker.Lorem.Word();
        this.Page.RatForm.Sex = newSex.ToString();
        this.Page.RatForm.DateOfBirth = this.faker.Date.PastDateOnly();
        this.Page.RatForm.Notes = this.faker.Lorem.Paragraphs();
        await this.Page.SaveAndGoBack();
        
        rat.ShouldSatisfyAllConditions(
            () => rat.Name.ShouldBe(this.Page.RatForm.Name),
            () => rat.Sex.ShouldBe(newSex),
            () => rat.DateOfBirth.ShouldBe(this.Page.RatForm.DateOfBirth),
            () => rat.Notes.ShouldBe(this.Page.RatForm.Notes));
    }
    
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task New_litter_button_does_nothing_if_sex_or_name_missing(bool sexMissing, bool nameMissing)
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        if (nameMissing)
        {
            this.Page.RatForm.Name = null;
        }

        if (sexMissing)
        {
            this.Page.RatForm.Sex = null;
        }

        await this.Page.NewLitter();
        rat.ShouldSatisfyAllConditions(
            () => rat.Name.ShouldNotBeNullOrEmpty(),
            () => rat.Sex.ShouldNotBeNull());
        this.littersRepository.Litters.Values
            .ShouldSatisfyAllConditions(
                litters => litters.ShouldNotContain(x => x.DamId == rat.Id),
                litters => litters.ShouldNotContain(x => x.SireId == rat.Id));
    }

    [Fact]
    public async Task New_litter_button_saves_rat_edits()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();
        
        var newSex = this.faker.PickNonDefault<Sex>();
        this.Page.RatForm.Name = this.faker.Lorem.Word();
        this.Page.RatForm.Sex = newSex.ToString();
        this.Page.RatForm.DateOfBirth = this.faker.Date.PastDateOnly();
        this.Page.RatForm.Notes = this.faker.Lorem.Paragraphs();

        await this.Page.NewLitter();
        
        rat.ShouldSatisfyAllConditions(
            () => rat.Name.ShouldBe(this.Page.RatForm.Name),
            () => rat.Sex.ShouldBe(newSex),
            () => rat.DateOfBirth.ShouldBe(this.Page.RatForm.DateOfBirth),
            () => rat.Notes.ShouldBe(this.Page.RatForm.Notes));
    }

    [Fact]
    public async Task New_litter_button_creates_with_dam_and_navigates()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();
        
        this.Page.RatForm.Sex = Sex.Doe.ToString();
        await this.Page.NewLitter();
        
        var litter = this.littersRepository.Litters.ShouldHaveSingleItem().Value;
        litter.ShouldSatisfyAllConditions(
            () => litter.DamId.ShouldBe(rat.Id),
            () => litter.DamName.ShouldBe(rat.Name));
        this.nav.CurrentUri.ShouldBe($"/litters/{litter.Id.Value}/edit");
        
    }

    [Fact]
    public async Task New_litter_button_creates_with_sire_and_navigates()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();
        
        this.Page.RatForm.Sex = Sex.Buck.ToString();
        await this.Page.NewLitter();
        
        var litter = this.littersRepository.Litters.ShouldHaveSingleItem().Value;
        litter.ShouldSatisfyAllConditions(
            () => litter.SireId.ShouldBe(rat.Id),
            () => litter.SireName.ShouldBe(rat.Name));
        this.nav.CurrentUri.ShouldBe($"/litters/{litter.Id.Value}/edit");
    }

    [Fact]
    public async Task Delete_rat_removes_from_repo_and_navigates_to_rats_page()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        await this.Page.DeleteRat();
        
        this.ratsRepository.Rats.ShouldNotContainKey(rat.Id);
        this.nav.CurrentUri.ShouldBe("/rats");
    }

    [Fact]
    public async Task Requesting_delete_rat_requires_confirmation_before_deleting()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        this.Page.RequestDeleteRat();

        this.Page.PendingConfirmation.ShouldNotBeNull();
        this.Page.PendingConfirmation.Title.ShouldBe("Delete rat?");
        this.Page.PendingConfirmation.Message.ShouldContain(rat.Name!);
        this.Page.PendingConfirmation.Message.ShouldContain("cannot be undone");
        this.ratsRepository.Rats.ShouldContainKey(rat.Id);
        this.nav.CurrentUri.ShouldBeNullOrEmpty();

        await this.Page.ConfirmPendingAction();

        this.Page.PendingConfirmation.ShouldBeNull();
        this.ratsRepository.Rats.ShouldNotContainKey(rat.Id);
        this.nav.CurrentUri.ShouldBe("/rats");
    }

    [Fact]
    public async Task Cancelling_delete_rat_leaves_rat_in_place()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        this.Page.RequestDeleteRat();
        this.Page.CancelPendingAction();

        this.Page.PendingConfirmation.ShouldBeNull();
        this.ratsRepository.Rats.ShouldContainKey(rat.Id);
        this.nav.CurrentUri.ShouldBeNullOrEmpty();
    }

    [Fact]
    public async Task Deleting_rat_removes_its_photo()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        var photoId = MediaIds.RatProfilePhoto(rat.Id);
        rat.PhotoId = photoId;
        this.ratsRepository.Rats[rat.Id] = rat;
        this.mediaRepository.Photos[photoId] = new RatPhoto
        {
            Id = photoId,
            ImageFormat = "jpeg",
            StoredWidth = 100,
            StoredHeight = 100,
            Data = new byte[] { 0xFF, 0xD8, 0xFF }
        };
        await this.Page.InitializeAsync();

        this.Page.RequestDeleteRat();
        await this.Page.ConfirmPendingAction();

        this.ratsRepository.Rats.ShouldNotContainKey(rat.Id);
        this.mediaRepository.Photos.ShouldNotContainKey(photoId);
    }

    [Fact]
    public async Task Requesting_remove_owner_requires_confirmation_before_removing()
    {
        var owner = this.faker.Owner(this.faker.Id());
        this.backplane.Seed(owner);
        var rat = this.faker.Rat(id: this.Page.Id, owner: owner);
        this.ratsRepository.Rats[this.Page.Id] = rat;
        await this.Page.InitializeAsync();

        this.Page.RequestRemoveOwner();

        this.Page.PendingConfirmation.ShouldNotBeNull();
        this.Page.PendingConfirmation.Title.ShouldBe("Remove owner?");
        this.Page.PendingConfirmation.Message.ShouldContain(owner.Name!);
        this.ratsRepository.Rats[this.Page.Id].OwnerId.ShouldBe(owner.Id);

        await this.Page.ConfirmPendingAction();

        this.ratsRepository.Rats[this.Page.Id].OwnerId.ShouldBeNull();
    }

    [Fact]
    public async Task Requesting_delete_photo_requires_confirmation_before_removing()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        var photoId = MediaIds.RatProfilePhoto(rat.Id);
        rat.PhotoId = photoId;
        this.ratsRepository.Rats[rat.Id] = rat;
        this.mediaRepository.Photos[photoId] = new RatPhoto
        {
            Id = photoId,
            ImageFormat = "jpeg",
            StoredWidth = 100,
            StoredHeight = 100,
            Data = new byte[] { 0xFF, 0xD8, 0xFF }
        };
        await this.Page.InitializeAsync();

        this.Page.RequestDeletePhoto();

        this.Page.PendingConfirmation.ShouldNotBeNull();
        this.mediaRepository.Photos.ShouldContainKey(photoId);
        this.ratsRepository.Rats[rat.Id].PhotoId.ShouldBe(photoId);

        await this.Page.ConfirmPendingAction();

        this.mediaRepository.Photos.ShouldNotContainKey(photoId);
        this.ratsRepository.Rats[rat.Id].PhotoId.ShouldBeNull();
    }
    
    [Fact]
    public void Edit_litter_navigates_to_litter_edit()
    {
        var id = this.faker.Id();
        
        this.Page.EditLitter(id);
        
        this.nav.CurrentUri.ShouldBe($"/litters/{id}/edit");
    }

    [Fact]
    public void Open_owner_search_clears_existing_search_props_and_shows_search()
    {
        this.Page.OwnerSearchTerm = this.faker.Lorem.Sentence();
        this.Page.OwnerSearchResults.Add(new OwnerSearchResult(this.faker.Id(), this.faker.Person.FullName));
        this.Page.ShowOwnerSearch = false;
        
        this.Page.OpenOwnerSearch();
        
        this.Page.ShouldSatisfyAllConditions(
            page => page.OwnerSearchTerm.ShouldBeNullOrEmpty(),
            page => page.OwnerSearchResults.ShouldBeEmpty(),
            page => page.ShowOwnerSearch.ShouldBeTrue());
    }

    [Fact]
    public async Task Can_search_for_owner()
    {
        var ownerMatch = this.faker.Owner(id: this.faker.Id());
        var otherOwner = this.faker.Owner(id: this.faker.Id());
        
        this.ownersRepository.Seed(ownerMatch);
        this.ownersRepository.Seed(otherOwner);
        
        this.Page.OpenOwnerSearch();
        this.Page.OwnerSearchTerm = ownerMatch.Name;
        
        await this.Page.SearchOwner();
        
        this.Page.OwnerSearchResults.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            result => result.Id.ShouldBe(ownerMatch.Id),
            result => result.Name.ShouldBe(ownerMatch.Name));
    }

    [Fact]
    public async Task Setting_owner_from_search_updates_rat_owner()
    {
        var rat = this.faker.Rat(id: this.Page.Id, owned: false);
        this.ratsRepository.Rats[rat.Id] = rat; // TODO replace with ratrepository.seed
        
        var owner = this.faker.Owner(this.faker.Id());
        this.ownersRepository.Seed(owner);

        await this.Page.InitializeAsync();
        
        this.Page.OpenOwnerSearch();
        this.Page.OwnerSearchTerm = owner.Name;
        await this.Page.SearchOwner();
        await this.Page.SetResult(new OwnerSearchResult(owner.Id, owner.Name));
        
        this.ratsRepository.Rats[this.Page.Id].Owned.ShouldBe(false);
        this.ratsRepository.Rats[this.Page.Id].OwnerId.ShouldBe(owner.Id);
    }

    /// <summary>
    /// It's important that we save the rat before adding an owner because we intend to navigate away to the owner after
    /// </summary>
    [Fact]
    public async Task Add_owner_saves_rat()
    {
        var rat = this.faker.Rat(id: this.Page.Id, owned: true);
        this.ratsRepository.Rats[rat.Id] = rat; // TODO replace with ratrepository.seed

        await this.Page.InitializeAsync();

        this.Page.RatForm.Owned = false; // Edit rat
        await this.Page.AddOwner();

        this.ratsRepository.Rats[this.Page.Id].Owned.ShouldBeFalse();
    }

    [Fact]
    public async Task Add_owner_creates_linked_owner_and_navigates()
    {
        var rat = this.faker.Rat(id: this.Page.Id, owned: false);
        this.ratsRepository.Rats[rat.Id] = rat; // TODO replace with ratrepository.seed
        
        await this.Page.InitializeAsync();

        await this.Page.AddOwner();

        var ownerId = this.ratsRepository.Rats[this.Page.Id].OwnerId.ShouldNotBeNull();
        this.nav.CurrentUri.ShouldBe($"/owners/{ownerId.Value}/edit");
    }

    [Fact]
    public async Task Remove_owner_removes_from_rat_and_saves()
    {
        var owner = this.faker.Owner(this.faker.Id());
        this.backplane.Seed(owner);
        var rat = this.faker.Rat(id: this.Page.Id, owner: owner);
        this.ratsRepository.Rats[this.Page.Id] = rat; // TODO replace with ratrepository.seed
        
        await this.Page.InitializeAsync();
        this.Page.Rat.ShouldSatisfyAllConditions(
            loadedRat => loadedRat.OwnerId.ShouldBe(owner.Id),
            loadedRat => loadedRat.OwnerName.ShouldBe(owner.Name),
            loadedRat => loadedRat.Owned.ShouldBe(false));
        this.Page.RatForm.ShouldSatisfyAllConditions(
            form => form.Owned.ShouldBeFalse());
        
        await this.Page.RemoveOwner();
        
        this.Page.Rat.ShouldSatisfyAllConditions(
            loadedRat => loadedRat.OwnerId.ShouldBeNull(),
            loadedRat => loadedRat.OwnerName.ShouldBeNull(),
            loadedRat => loadedRat.Owned.ShouldBe(false));
        this.Page.RatForm.ShouldSatisfyAllConditions(
            form => form.Owned.ShouldBeFalse());
        this.ratsRepository.Rats[this.Page.Id].ShouldSatisfyAllConditions(
            storedRat => storedRat.OwnerId.ShouldBeNull(),
            storedRat => storedRat.OwnerName.ShouldBeNull());
    }

    [Fact]
    public async Task Loads_death_reason_on_parameters_set()
    {
        var deathReason = this.faker.DeathReason();
        this.backplane.Seed(deathReason);
        
        await this.Page.InitializeAsync();

        this.Page.DeathReasonOptions.ShouldContain(deathReason);
    }

    [Fact]
    public async Task Does_not_load_hidden_death_reasons_into_options()
    {
        var visible = this.faker.DeathReason(name: "Visible");
        var hidden = this.faker.DeathReason(name: "Hidden", hidden: true);
        this.backplane.Seed(visible);
        this.backplane.Seed(hidden);

        await this.Page.InitializeAsync();

        this.Page.DeathReasonOptions.ShouldContain(visible);
        this.Page.DeathReasonOptions.ShouldNotContain(hidden);
    }

    [Fact]
    public async Task Keeps_a_hidden_death_reason_that_is_already_set_on_the_rat()
    {
        var hidden = this.faker.DeathReason(name: "Hidden", hidden: true);
        this.backplane.Seed(hidden);
        var rat = this.faker.Rat(id: this.Page.Id, dead: true, dateOfDeath: this.faker.Date.PastDateOnly());
        rat.DeathReason = new RatDeathReason(hidden.Id, hidden.Reason);
        this.ratsRepository.Rats[rat.Id] = rat;

        await this.Page.InitializeAsync();

        this.Page.DeathReasonOptions.ShouldContain(hidden);
        this.Page.RatForm.DeathReasonId.ShouldBe(hidden.Id);

        await this.Page.SaveAndGoBack();

        this.ratsRepository.Rats[rat.Id].DeathReason
            .ShouldBe(new RatDeathReason(hidden.Id, hidden.Reason));
    }

    [Fact]
    public async Task Can_set_rat_is_dead()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;

        await this.Page.InitializeAsync();

        this.Page.RatForm.Dead = true;
        await this.Page.SaveAndGoBack();
        
        this.ratsRepository.Rats[rat.Id].Dead.ShouldBeTrue();
    }

    [Fact]
    public async Task Can_set_rat_death_reason_from_list()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;

        for (var i = 0; i < 10; i++)
        {
            this.backplane.Seed(this.faker.DeathReason());
        }

        await this.Page.InitializeAsync();

        var selectedReason = this.faker.PickRandom(this.Page.DeathReasonOptions);
        this.Page.RatForm.Dead = true;
        this.Page.RatForm.DeathReasonId = selectedReason.Id;
        await this.Page.SaveAndGoBack();
        
        this.ratsRepository.Rats[rat.Id].ShouldSatisfyAllConditions(
            storedRat => storedRat.Dead.ShouldBeTrue(),
            storedRat => storedRat.DeathReason
                .ShouldBe(new RatDeathReason(selectedReason.Id, selectedReason.Reason)));
    }

    [Fact]
    public async Task Rat_without_photo_id_does_not_set_photo_or_photo_missing()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        rat.PhotoId = null;
        this.ratsRepository.Rats[rat.Id] = rat;

        await this.Page.InitializeAsync();

        this.Page.Photo.ShouldBeNull();
        this.Page.PhotoMissing.ShouldBeFalse();
    }

    [Fact]
    public async Task Rat_with_photo_id_loads_photo()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        var expectedPhotoId = MediaIds.RatProfilePhoto(rat.Id);
        rat.PhotoId = expectedPhotoId;
        this.ratsRepository.Rats[rat.Id] = rat;

        this.mediaRepository.Photos[expectedPhotoId] = new RatPhoto
        {
            Id = expectedPhotoId,
            ImageFormat = "jpeg",
            StoredWidth = 100,
            StoredHeight = 100,
            Data = new byte[] { 0xFF, 0xD8, 0xFF }
        };

        await this.Page.InitializeAsync();

        this.Page.Photo.ShouldNotBeNull();
        this.Page.Photo.Id.ShouldBe(expectedPhotoId);
        this.Page.PhotoMissing.ShouldBeFalse();
    }

    [Fact]
    public async Task Rat_with_photo_id_sets_photo_missing_when_photo_not_found()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        rat.PhotoId = MediaIds.RatProfilePhoto(rat.Id);
        this.ratsRepository.Rats[rat.Id] = rat;

        await this.Page.InitializeAsync();

        this.Page.Photo.ShouldBeNull();
        this.Page.PhotoMissing.ShouldBeTrue();
    }

    [Fact]
    public void Rat_photo_id_generates_correct_composite_id()
    {
        var someId = this.faker.Id();

        var result = MediaIds.RatProfilePhoto(someId);

        result.ShouldBe($"rat:{someId}:profile");
    }

    [Fact]
    public async Task Upload_photo_generates_correct_photo_id()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        this.photoPicker.NextResult = new PhotoPickResult
        {
            Stream = new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF }),
            FileName = "test.jpg"
        };

        await this.Page.UploadPhoto();

        this.Page.Rat.PhotoId.ShouldBe(MediaIds.RatProfilePhoto(this.Page.Rat.Id));
    }

    [Fact]
    public async Task Upload_photo_saves_to_rat_and_media_repository()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        this.photoPicker.NextResult = new PhotoPickResult
        {
            Stream = new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF }),
            FileName = "test.jpg"
        };

        await this.Page.UploadPhoto();

        var expectedPhotoId = MediaIds.RatProfilePhoto(this.Page.Id);
        this.ratsRepository.Rats[this.Page.Id].PhotoId.ShouldBe(expectedPhotoId);
        this.mediaRepository.Photos.ShouldContainKey(expectedPhotoId);
    }

    [Fact]
    public async Task Upload_photo_uses_profile_settings_for_resolution_and_compression()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        var profile = await this.profileRepository.GetDefaultProfile();
        profile.Photo.MaxResolution = 500;
        profile.Photo.CompressionEnabled = false;
        await this.profileRepository.UpdateProfileSettings(profile);

        this.photoPicker.NextResult = new PhotoPickResult
        {
            Stream = new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF }),
            FileName = "test.jpg"
        };

        await this.Page.UploadPhoto();

        var expectedPhotoId = MediaIds.RatProfilePhoto(this.Page.Id);
        var storedPhoto = this.mediaRepository.Photos[expectedPhotoId];
        storedPhoto.ShouldSatisfyAllConditions(
            photo => photo.StoredWidth.ShouldBe(500),
            photo => photo.StoredHeight.ShouldBe(500));
    }

    [Fact]
    public async Task Upload_photo_sets_page_photo_property()
    {
        var rat = this.faker.Rat(id: this.Page.Id);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        this.photoPicker.NextResult = new PhotoPickResult
        {
            Stream = new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF }),
            FileName = "test.jpg"
        };

        await this.Page.UploadPhoto();

        this.Page.Photo.ShouldNotBeNull();
    }

    [Fact]
    public async Task Refresh_preserving_draft_keeps_form_edits_and_reloads_related_data()
    {
        var rat = this.faker.Rat(id: this.Page.Id, name: "Server name");
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        this.Page.RatForm.Name = "Draft name";
        this.Page.RatForm.Sex = "Doe";
        this.Page.RatForm.Notes = "Draft notes";
        this.Page.RatForm.Owned = false;

        var refreshed = this.faker.Rat(id: this.Page.Id, name: "Changed while away");
        var photoId = MediaIds.RatProfilePhoto(rat.Id);
        refreshed.PhotoId = photoId;
        this.mediaRepository.Photos[photoId] = new RatPhoto
        {
            Id = photoId,
            ImageFormat = "jpeg",
            StoredWidth = 100,
            StoredHeight = 100,
            Data = new byte[] { 0xFF, 0xD8, 0xFF }
        };
        this.ratsRepository.Rats[rat.Id] = refreshed;

        await this.Page.RefreshPreservingDraftAsync();

        this.Page.Rat.ShouldBe(refreshed);
        this.Page.Photo.ShouldNotBeNull();
        this.Page.RatForm.ShouldSatisfyAllConditions(
            form => form.Name.ShouldBe("Draft name"),
            form => form.Sex.ShouldBe("Doe"),
            form => form.Notes.ShouldBe("Draft notes"),
            form => form.Owned.ShouldBeFalse());
        this.Page.SelectedSexIndex.ShouldBe(2);
    }

    [Fact]
    public async Task Sex_options_and_selected_index_map_to_form()
    {
        var rat = this.faker.Rat(id: this.Page.Id, sex: Sex.Buck);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        this.Page.SexOptions.ToArray().ShouldBe(new[] { "-", "Buck", "Doe" });
        this.Page.SelectedSexIndex.ShouldBe(1);
        this.Page.SelectedSex.ShouldBe("Buck");

        this.Page.SelectedSexIndex = 2;
        this.Page.RatForm.Sex.ShouldBe("Doe");
        this.Page.SelectedSex.ShouldBe("Doe");

        this.Page.SelectedSexIndex = 0;
        this.Page.RatForm.Sex.ShouldBe("-");

        this.Page.SelectedSexIndex = -1;
        this.Page.RatForm.Sex.ShouldBe("-");
    }

    [Fact]
    public async Task Death_reason_picker_options_include_none_and_map_selected_index()
    {
        var reason = this.faker.DeathReason(name: "Old age");
        this.backplane.Seed(reason);
        var rat = this.faker.Rat(id: this.Page.Id, dead: true, dateOfDeath: this.faker.Date.PastDateOnly());
        rat.DeathReason = new RatDeathReason(reason.Id, reason.Reason);
        this.ratsRepository.Rats[rat.Id] = rat;
        await this.Page.InitializeAsync();

        this.Page.DeathReasonPickerOptions.ToArray().ShouldBe(new[] { "-", "Old age" });
        this.Page.SelectedDeathReasonIndex.ShouldBe(1);
        this.Page.SelectedDeathReasonId.ShouldBe(reason.Id);
        this.Page.RatForm.DeathReasonId.ShouldBe(reason.Id);

        this.Page.SelectedDeathReasonIndex = 0;
        this.Page.RatForm.DeathReasonId.ShouldBeNull();
        this.Page.SelectedDeathReasonId.ShouldBeNull();

        this.Page.SelectedDeathReasonIndex = 1;
        this.Page.RatForm.DeathReasonId.ShouldBe(reason.Id);

        this.Page.SelectedDeathReasonIndex = -1;
        this.Page.RatForm.DeathReasonId.ShouldBe(reason.Id);
    }
}