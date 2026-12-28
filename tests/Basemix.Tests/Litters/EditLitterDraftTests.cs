using Basemix.Lib.Litters;
using Basemix.Lib.Rats;
using Basemix.Litters;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.Litters;

public class EditLitterDraftTests
{
    private readonly Faker faker = new();

    [Fact]
    public async Task Refresh_preserving_draft_keeps_unsaved_form_fields_while_reloading_related_data()
    {
        var backplane = new MemoryPersistenceBackplane();
        var littersRepository = new MemoryLittersRepository(backplane);
        var ratsRepository = new MemoryRatsRepository(backplane);
        var nav = new TestNavigationManager();
        var litterId = new LitterIdentity(this.faker.Id());
        var litter = new Litter(
            litterId,
            dam: (new RatIdentity(this.faker.Id()), "Old Dam"),
            dateOfBirth: new DateOnly(2024, 1, 25))
        {
            Name = "Original Name",
            BredByMe = true,
            DateOfPairing = new DateOnly(2024, 1, 1),
            Stillborn = 1,
            Notes = "Original notes"
        };
        littersRepository.Seed(litter);

        var viewModel = new EditLitterViewModel
        {
            Id = litter.Id.Value,
            Repository = littersRepository,
            RatsRepository = ratsRepository,
            Nav = nav
        };
        await viewModel.InitializeAsync();

        viewModel.LitterForm.Name = "Draft Name";
        viewModel.LitterForm.Notes = "Draft notes";
        viewModel.LitterForm.DateOfPairing = new DateOnly(2024, 2, 1);
        viewModel.LitterForm.DateOfBirth = new DateOnly(2024, 2, 2);
        viewModel.LitterForm.Stillborn = 3;

        var offspringRat = this.faker.Rat(id: new RatIdentity(this.faker.Id()), name: "Baby");
        backplane.Seed(offspringRat);
        var storedLitter = littersRepository.Litters[litterId];
        await storedLitter.AddOffspring(littersRepository, offspringRat);

        await viewModel.RefreshPreservingDraftAsync();

        viewModel.LitterForm.Name.ShouldBe("Draft Name");
        viewModel.LitterForm.Notes.ShouldBe("Draft notes");
        viewModel.LitterForm.DateOfPairing.ShouldBe(new DateOnly(2024, 2, 1));
        viewModel.LitterForm.DateOfBirth.ShouldBe(new DateOnly(2024, 2, 2));
        viewModel.LitterForm.Stillborn.ShouldBe(3);
        viewModel.Litter.Name.ShouldBe("Draft Name");
        viewModel.Litter.Notes.ShouldBe("Draft notes");
        viewModel.Litter.Stillborn.ShouldBe(3);
        viewModel.OffspringItems.ShouldHaveSingleItem().Name.ShouldBe("Baby");
        viewModel.Display.ShowDam.ShouldBeTrue();
    }

    [Fact]
    public async Task Editing_form_fields_mirrors_into_litter_for_saving()
    {
        var backplane = new MemoryPersistenceBackplane();
        var littersRepository = new MemoryLittersRepository(backplane);
        var ratsRepository = new MemoryRatsRepository(backplane);
        var nav = new TestNavigationManager();
        var litter = new Litter(new LitterIdentity(this.faker.Id()));
        littersRepository.Seed(litter);
        var viewModel = new EditLitterViewModel
        {
            Id = litter.Id.Value,
            Repository = littersRepository,
            RatsRepository = ratsRepository,
            Nav = nav
        };
        await viewModel.InitializeAsync();

        viewModel.LitterForm.Name = "New Name";
        viewModel.LitterForm.BredByMe = false;
        viewModel.LitterForm.Stillborn = 4;
        viewModel.LitterForm.Notes = "New notes";

        await viewModel.Save();

        var saved = littersRepository.Litters[litter.Id];
        saved.Name.ShouldBe("New Name");
        saved.BredByMe.ShouldBeFalse();
        saved.Stillborn.ShouldBe(4);
        saved.Notes.ShouldBe("New notes");
        nav.BackCount.ShouldBe(1);
    }

    [Fact]
    public async Task Invalid_stillborn_text_blocks_save_and_reports_error()
    {
        var backplane = new MemoryPersistenceBackplane();
        var littersRepository = new MemoryLittersRepository(backplane);
        var ratsRepository = new MemoryRatsRepository(backplane);
        var nav = new TestNavigationManager();
        var litter = new Litter(new LitterIdentity(this.faker.Id())) { Stillborn = 2 };
        littersRepository.Seed(litter);
        var viewModel = new EditLitterViewModel
        {
            Id = litter.Id.Value,
            Repository = littersRepository,
            RatsRepository = ratsRepository,
            Nav = nav
        };
        await viewModel.InitializeAsync();

        viewModel.LitterForm.StillbornText = "not a number";

        viewModel.LitterForm.IsStillbornValid.ShouldBeFalse();
        await viewModel.Save();

        viewModel.ErrorMessage.ShouldNotBeNullOrWhiteSpace();
        viewModel.HasError.ShouldBeTrue();
        nav.BackCount.ShouldBe(0);
        littersRepository.Litters[litter.Id].Stillborn.ShouldBe(2);
    }

    [Fact]
    public async Task Valid_stillborn_text_can_be_saved()
    {
        var backplane = new MemoryPersistenceBackplane();
        var littersRepository = new MemoryLittersRepository(backplane);
        var ratsRepository = new MemoryRatsRepository(backplane);
        var nav = new TestNavigationManager();
        var litter = new Litter(new LitterIdentity(this.faker.Id()));
        littersRepository.Seed(litter);
        var viewModel = new EditLitterViewModel
        {
            Id = litter.Id.Value,
            Repository = littersRepository,
            RatsRepository = ratsRepository,
            Nav = nav
        };
        await viewModel.InitializeAsync();

        viewModel.LitterForm.StillbornText = "5";

        viewModel.LitterForm.IsStillbornValid.ShouldBeTrue();
        await viewModel.Save();

        viewModel.HasError.ShouldBeFalse();
        littersRepository.Litters[litter.Id].Stillborn.ShouldBe(5);
        nav.BackCount.ShouldBe(1);
    }
}
