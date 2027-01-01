using Basemix.Lib.Litters;
using Basemix.Lib.Rats;
using Basemix.Lib.Settings.Persistence;
using Basemix.Litters;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.Litters;

public class BulkAddOffspringViewModelTests
{
    private readonly Faker faker = new();
    private readonly MemoryPersistenceBackplane backplane = new();
    private readonly MemoryRatsRepository ratsRepository;
    private readonly MemoryLittersRepository littersRepository;
    private readonly MemoryProfileRepository profileRepository;

    public BulkAddOffspringViewModelTests()
    {
        this.ratsRepository = new MemoryRatsRepository(this.backplane);
        this.littersRepository = new MemoryLittersRepository(this.backplane);
        this.profileRepository = new MemoryProfileRepository(this.backplane);
    }

    [Fact]
    public async Task Initialize_loads_litter_and_profile_prefix_default_on()
    {
        var profile = await this.profileRepository.GetDefaultProfile();
        profile.RatteryName = "River Rats";
        await this.profileRepository.UpdateProfileSettings(profile);
        var litter = await this.SeedLitter(existingCount: 2, stillborn: 1);
        var viewModel = new BulkAddOffspringViewModel(this.littersRepository, this.profileRepository)
        {
            LitterId = litter.Id.Value
        };

        await viewModel.RunLoadAsync(viewModel.InitializeAsync);

        viewModel.LitterLoaded.ShouldBeTrue();
        viewModel.ShowContent.ShouldBeTrue();
        viewModel.LitterSummary.ShouldBe("Anonymous litter · 2 rats · 1 stillborn");
        viewModel.Form.IsUnsexedMode.ShouldBeTrue();
        viewModel.Form.UseBreederNamePrefix.ShouldBeTrue();
        viewModel.Form.HasBreederName.ShouldBeTrue();
        viewModel.Form.SummaryText.ShouldBe("Will add 1 unsexed rat.");
    }

    [Fact]
    public async Task Save_adds_sexed_rats_with_prefix_and_returns_summary()
    {
        await this.SetBreederName("River Rats");
        var litter = await this.SeedLitter(existingCount: 2, stillborn: 1);
        var viewModel = await this.CreateInitialized(litter.Id.Value);
        viewModel.Form.SelectedModeIndex = 1;
        viewModel.Form.BucksText = "1";
        viewModel.Form.DoesText = "1";
        viewModel.Form.StillbornText = "2";

        viewModel.Form.SummaryText.ShouldBe("Will add 1 buck, 1 doe and 2 stillborn.");

        var saved = await viewModel.SaveAsync();

        saved.ShouldBeTrue();
        viewModel.HasError.ShouldBeFalse();
        viewModel.StatusMessage.ShouldBe(
            "Added 1 buck, 1 doe and 2 stillborn. Litter stillborn total is now 3.");
        viewModel.LitterSummary.ShouldBe("Anonymous litter · 4 rats · 3 stillborn");

        var stored = (await this.littersRepository.GetLitter(litter.Id)).ShouldNotBeNull();
        stored.Stillborn.ShouldBe(3);
        stored.Offspring.Count.ShouldBe(4);
        stored.Offspring.Skip(2).Select(x => x.Name).ShouldBe(new[]
        {
            "River Rats Buck 3", "River Rats Doe 4"
        });
        var newRat = this.ratsRepository.Rats[stored.Offspring.First(x => x.Name == "River Rats Buck 3").Id];
        newRat.Sex.ShouldBe(Sex.Buck);
        newRat.DateOfBirth.ShouldBe(litter.DateOfBirth);
        var newDoe = this.ratsRepository.Rats[stored.Offspring.First(x => x.Name == "River Rats Doe 4").Id];
        newDoe.Sex.ShouldBe(Sex.Doe);
    }

    [Fact]
    public async Task Prefix_can_be_turned_off_and_is_ignored_without_configured_name()
    {
        await this.SetBreederName("River Rats");
        var litter = await this.SeedLitter(existingCount: 0, stillborn: 0);
        var viewModel = await this.CreateInitialized(litter.Id.Value);
        viewModel.Form.UseBreederNamePrefix = false;
        viewModel.Form.UnsexedCountText = "2";

        (await viewModel.SaveAsync()).ShouldBeTrue();

        var stored = (await this.littersRepository.GetLitter(litter.Id)).ShouldNotBeNull();
        stored.Offspring.Select(x => x.Name).ShouldBe(new[] { "Rat 1", "Rat 2" });

        await this.SetBreederName("");
        var secondLitter = await this.SeedLitter(existingCount: 0, stillborn: 0);
        var secondViewModel = await this.CreateInitialized(secondLitter.Id.Value);
        secondViewModel.Form.UseBreederNamePrefix.ShouldBeTrue();
        secondViewModel.Form.HasBreederName.ShouldBeFalse();
        secondViewModel.Form.SelectedModeIndex = 1;
        secondViewModel.Form.BucksText = "1";
        secondViewModel.Form.DoesText = "0";

        (await secondViewModel.SaveAsync()).ShouldBeTrue();
        var secondStored = (await this.littersRepository.GetLitter(secondLitter.Id)).ShouldNotBeNull();
        secondStored.Offspring.ShouldHaveSingleItem().Name.ShouldBe("Buck 1");
    }

    [Theory]
    [InlineData("Unsexed", "-1", "0", "0", "0")]
    [InlineData("Unsexed", "0", "0", "0", "0")]
    [InlineData("Unsexed", "abc", "0", "0", "0")]
    [InlineData("Sexed", "0", "-1", "0", "0")]
    [InlineData("Sexed", "0", "0", "xyz", "0")]
    [InlineData("Unsexed", "1", "0", "0", "-1")]
    public async Task Save_validates_counts_and_leaves_litter_unchanged(
        string mode, string unsexed, string bucks, string does, string stillborn)
    {
        var litter = await this.SeedLitter(existingCount: 1, stillborn: 1);
        var viewModel = await this.CreateInitialized(litter.Id.Value);
        viewModel.Form.SelectedModeIndex = mode == "Sexed" ? 1 : 0;
        viewModel.Form.UnsexedCountText = unsexed;
        viewModel.Form.BucksText = bucks;
        viewModel.Form.DoesText = does;
        viewModel.Form.StillbornText = stillborn;

        var saved = await viewModel.SaveAsync();

        saved.ShouldBeFalse();
        viewModel.HasError.ShouldBeTrue();
        viewModel.StatusMessage.ShouldBeNull();
        var stored = (await this.littersRepository.GetLitter(litter.Id)).ShouldNotBeNull();
        stored.Stillborn.ShouldBe(1);
        stored.Offspring.ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData("Unsexed", "101", "0", "0")]
    [InlineData("Sexed", "0", "60", "41")]
    public async Task Form_rejects_more_than_100_live_rats_before_saving(
        string mode, string unsexed, string bucks, string does)
    {
        var litter = await this.SeedLitter(existingCount: 1, stillborn: 1);
        var viewModel = await this.CreateInitialized(litter.Id.Value);
        viewModel.Form.SelectedModeIndex = mode == "Sexed" ? 1 : 0;
        viewModel.Form.UnsexedCountText = unsexed;
        viewModel.Form.BucksText = bucks;
        viewModel.Form.DoesText = does;

        viewModel.Form.SummaryText.ShouldBe("Enter valid counts to see a summary.");
        viewModel.Form.TryBuildRequest(out _, out var errors).ShouldBeFalse();
        errors.ShouldContain(BulkAddOffspringValidator.TooManyLiveRatsError);

        (await viewModel.SaveAsync()).ShouldBeFalse();
        viewModel.HasError.ShouldBeTrue();
        viewModel.ErrorMessage.ShouldNotBeNull().ShouldContain(BulkAddOffspringValidator.TooManyLiveRatsError);
        viewModel.StatusMessage.ShouldBeNull();
        var stored = (await this.littersRepository.GetLitter(litter.Id)).ShouldNotBeNull();
        stored.Stillborn.ShouldBe(1);
        stored.Offspring.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Stillborn_only_save_is_allowed()
    {
        var litter = await this.SeedLitter(existingCount: 1, stillborn: 1);
        var viewModel = await this.CreateInitialized(litter.Id.Value);
        viewModel.Form.UnsexedCountText = "0";
        viewModel.Form.StillbornText = "2";

        (await viewModel.SaveAsync()).ShouldBeTrue();

        viewModel.StatusMessage.ShouldBe(
            "Added 2 stillborn. Litter stillborn total is now 3.");
        var stored = (await this.littersRepository.GetLitter(litter.Id)).ShouldNotBeNull();
        stored.Stillborn.ShouldBe(3);
        stored.Offspring.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Reloading_litter_after_save_refreshes_offspring_and_stillborn()
    {
        var litter = await this.SeedLitter(existingCount: 0, stillborn: 0);
        var profile = await this.profileRepository.GetDefaultProfile();
        profile.RatteryName = "River Rats";
        await this.profileRepository.UpdateProfileSettings(profile);
        var profileViewModel = new LitterProfileViewModel(
            this.littersRepository,
            this.ratsRepository,
            new TestNavigationManager(),
            () => DateOnly.FromDateTime(DateTime.Now),
            new LitterEstimator(() => EstimationParameters.Standard))
        {
            Id = litter.Id.Value
        };
        await profileViewModel.RunLoadAsync(profileViewModel.InitializeAsync);
        profileViewModel.OffspringItems.ShouldBeEmpty();

        var bulkViewModel = await this.CreateInitialized(litter.Id.Value);
        bulkViewModel.Form.SelectedModeIndex = 1;
        bulkViewModel.Form.BucksText = "1";
        bulkViewModel.Form.DoesText = "1";
        bulkViewModel.Form.StillbornText = "1";
        (await bulkViewModel.SaveAsync()).ShouldBeTrue();

        await profileViewModel.RunLoadAsync(profileViewModel.InitializeAsync);

        profileViewModel.OffspringItems.Select(x => x.Name).ShouldBe(new[]
        {
            "River Rats Buck 1", "River Rats Doe 2"
        });
        profileViewModel.Litter.Stillborn.ShouldBe(1);
        profileViewModel.Display.StillbornText.ShouldBe("1");
    }

    [Fact]
    public async Task Initialize_handles_missing_litter()
    {
        var viewModel = new BulkAddOffspringViewModel(this.littersRepository, this.profileRepository)
        {
            LitterId = this.faker.Id()
        };

        await viewModel.RunLoadAsync(viewModel.InitializeAsync);

        viewModel.LitterLoaded.ShouldBeFalse();
        viewModel.ShowNotFound.ShouldBeTrue();
        (await viewModel.SaveAsync()).ShouldBeFalse();
    }

    private async Task<Litter> SeedLitter(int existingCount, int stillborn)
    {
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        litter.DateOfBirth = this.faker.Date.PastDateOnly();
        litter.Stillborn = stillborn;
        this.littersRepository.Seed(litter);
        await this.littersRepository.UpdateLitter(litter);
        for (var i = 0; i < existingCount; i++)
        {
            var rat = await this.ratsRepository.Seed(
                this.faker.Rat(name: $"Existing {i + 1}", dateOfBirth: litter.DateOfBirth));
            await litter.AddOffspring(this.littersRepository, rat);
        }

        return litter;
    }

    private async Task SetBreederName(string name)
    {
        var profile = await this.profileRepository.GetDefaultProfile();
        profile.RatteryName = name;
        await this.profileRepository.UpdateProfileSettings(profile);
    }

    private async Task<BulkAddOffspringViewModel> CreateInitialized(long litterId)
    {
        var viewModel = new BulkAddOffspringViewModel(this.littersRepository, this.profileRepository)
        {
            LitterId = litterId
        };
        await viewModel.RunLoadAsync(viewModel.InitializeAsync);
        return viewModel;
    }
}
