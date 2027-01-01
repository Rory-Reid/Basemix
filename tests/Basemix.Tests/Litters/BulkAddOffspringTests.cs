using Basemix.Lib.Litters;
using Basemix.Lib.Rats;
using Basemix.Tests.sdk;
using Bogus;
using Shouldly;

namespace Basemix.Tests.Litters;

public class BulkAddOffspringTests
{
    private readonly Faker faker = new();
    private readonly MemoryPersistenceBackplane backplane = new();
    private readonly MemoryRatsRepository ratsRepository;
    private readonly MemoryLittersRepository littersRepository;

    public BulkAddOffspringTests()
    {
        this.ratsRepository = new MemoryRatsRepository(this.backplane);
        this.littersRepository = new MemoryLittersRepository(this.backplane);
    }

    [Fact]
    public async Task Unsexed_bulk_add_creates_sequential_rats_with_litter_date_of_birth()
    {
        var dateOfBirth = this.faker.Date.PastDateOnly();
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        litter.DateOfBirth = dateOfBirth;
        litter.Stillborn = 2;
        this.littersRepository.Seed(litter);
        await this.littersRepository.UpdateLitter(litter);

        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Unsexed,
            UnsexedCount = 3,
            Stillborn = 1
        });

        result.IsSuccess.ShouldBeTrue();
        result.CreatedCount.ShouldBe(3);
        result.UnsexedCount.ShouldBe(3);
        result.AddedStillborn.ShouldBe(1);
        result.TotalStillborn.ShouldBe(3);
        result.Offspring.Select(x => x.Name).ShouldBe(new[] { "Rat 1", "Rat 2", "Rat 3" });

        foreach (var offspring in result.Offspring)
        {
            var rat = this.ratsRepository.Rats[offspring.Id];
            rat.Name.ShouldBe(offspring.Name);
            rat.Sex.ShouldBeNull();
            rat.DateOfBirth.ShouldBe(dateOfBirth);
            rat.Owned.ShouldBeTrue();
        }

        litter.Stillborn.ShouldBe(3);
        litter.Offspring.Count.ShouldBe(3);
        var stored = await this.littersRepository.GetLitter(litter.Id);
        stored.ShouldNotBeNull();
        stored.Stillborn.ShouldBe(3);
        stored.Offspring.Select(x => x.Name).ShouldBe(new[] { "Rat 1", "Rat 2", "Rat 3" });
    }

    [Fact]
    public async Task Sexed_bulk_add_offsets_numbering_across_sexes_and_uses_breeder_prefix()
    {
        var existing = await this.ratsRepository.Seed(this.faker.Rat(name: "Existing One"));
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        litter.Stillborn = 2;
        this.littersRepository.Seed(litter);
        await litter.AddOffspring(this.littersRepository, existing);
        var existingBefore = this.ratsRepository.Rats[existing.Id];

        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Sexed,
            Bucks = 2,
            Does = 2,
            Stillborn = 1,
            UseBreederNamePrefix = true,
            BreederName = "Moonlight"
        });

        result.IsSuccess.ShouldBeTrue();
        result.CreatedCount.ShouldBe(4);
        result.BuckCount.ShouldBe(2);
        result.DoeCount.ShouldBe(2);
        result.Offspring.Select(x => x.Name).ShouldBe(new[]
        {
            "Moonlight Buck 2", "Moonlight Buck 3", "Moonlight Doe 4", "Moonlight Doe 5"
        });
        result.Offspring.Select(x => this.ratsRepository.Rats[x.Id].Sex).ShouldBe(new Sex?[]
        {
            Sex.Buck, Sex.Buck, Sex.Doe, Sex.Doe
        });
        result.TotalStillborn.ShouldBe(3);

        var existingAfter = this.ratsRepository.Rats[existing.Id];
        existingAfter.ShouldBeSameAs(existingBefore);
        existingAfter.Name.ShouldBe("Existing One");
        litter.Offspring.Count.ShouldBe(5);
    }

    [Fact]
    public async Task Prefix_can_be_disabled_and_is_ignored_when_no_name_is_configured()
    {
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        this.littersRepository.Seed(litter);

        var withoutPrefix = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Sexed,
            Bucks = 1,
            Does = 1,
            UseBreederNamePrefix = false,
            BreederName = "Moonlight"
        });

        withoutPrefix.Offspring.Select(x => x.Name).ShouldBe(new[] { "Buck 1", "Doe 2" });

        var noConfiguredName = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Unsexed,
            UnsexedCount = 1,
            UseBreederNamePrefix = true,
            BreederName = "  "
        });

        noConfiguredName.Offspring.ShouldHaveSingleItem().Name.ShouldBe("Rat 3");
    }

    [Fact]
    public async Task Stillborn_only_bulk_add_updates_litter_without_creating_rats()
    {
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        litter.Stillborn = 1;
        this.littersRepository.Seed(litter);
        var ratCount = this.ratsRepository.Rats.Count;

        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Stillborn = 4
        });

        result.IsSuccess.ShouldBeTrue();
        result.CreatedCount.ShouldBe(0);
        result.Offspring.ShouldBeEmpty();
        litter.Stillborn.ShouldBe(5);
        litter.Offspring.ShouldBeEmpty();
        this.ratsRepository.Rats.Count.ShouldBe(ratCount);
        (await this.littersRepository.GetLitter(litter.Id))!.Stillborn.ShouldBe(5);
    }

    [Fact]
    public async Task Bulk_add_works_for_historical_populated_and_incomplete_litters()
    {
        var dam = await this.ratsRepository.Seed(this.faker.Rat(sex: Sex.Doe, name: "Historical Dam"));
        var sire = await this.ratsRepository.Seed(this.faker.Rat(sex: Sex.Buck, name: "Historical Sire"));
        var existing = await this.ratsRepository.Seed(this.faker.Rat(name: "Old Pup"));
        var dateOfBirth = new DateOnly(2018, 4, 12);
        var historical = new Litter(
            identity: new LitterIdentity(this.faker.Id()),
            dam: (dam.Id, dam.Name),
            sire: (sire.Id, sire.Name),
            dateOfBirth: dateOfBirth);
        this.littersRepository.Seed(historical);
        await historical.AddOffspring(this.littersRepository, existing);

        var historicalResult = await historical.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Unsexed,
            UnsexedCount = 2
        });

        historicalResult.IsSuccess.ShouldBeTrue();
        historicalResult.Offspring.Select(x => x.Name).ShouldBe(new[] { "Rat 2", "Rat 3" });
        historicalResult.Offspring.All(x => this.ratsRepository.Rats[x.Id].DateOfBirth == dateOfBirth)
            .ShouldBeTrue();
        historical.DamId.ShouldBe(dam.Id);
        historical.SireId.ShouldBe(sire.Id);

        var blank = this.faker.BlankLitter(id: this.faker.Id());
        blank.DateOfBirth = null;
        this.littersRepository.Seed(blank);

        var blankResult = await blank.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Sexed,
            Bucks = 1,
            Does = 1
        });

        blankResult.IsSuccess.ShouldBeTrue();
        blankResult.Offspring.Select(x => x.Name).ShouldBe(new[] { "Buck 1", "Doe 2" });
        blankResult.Offspring.All(x => this.ratsRepository.Rats[x.Id].DateOfBirth == null).ShouldBeTrue();
    }

    [Fact]
    public async Task Bulk_add_uses_count_offset_without_name_uniqueness_checks()
    {
        var existing = await this.ratsRepository.Seed(this.faker.Rat(name: "Rat 2"));
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        this.littersRepository.Seed(litter);
        await litter.AddOffspring(this.littersRepository, existing);

        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Unsexed,
            UnsexedCount = 1
        });

        result.IsSuccess.ShouldBeTrue();
        result.Offspring.ShouldHaveSingleItem().Name.ShouldBe("Rat 2");
        this.ratsRepository.Rats.Values.Count(x => x.Name == "Rat 2").ShouldBe(2);
    }

    [Theory]
    [InlineData(BulkAddOffspringMode.Unsexed, -1, 0, 0, 0)]
    [InlineData(BulkAddOffspringMode.Unsexed, 0, 0, 0, 0)]
    [InlineData(BulkAddOffspringMode.Sexed, 0, -1, 1, 0)]
    [InlineData(BulkAddOffspringMode.Sexed, 0, 1, -1, 0)]
    [InlineData(BulkAddOffspringMode.Unsexed, 1, 0, 0, -1)]
    [InlineData(BulkAddOffspringMode.Unsexed, 101, 0, 0, 0)]
    [InlineData(BulkAddOffspringMode.Sexed, 0, 60, 41, 0)]
    public async Task Invalid_bulk_add_counts_are_rejected_without_changes(
        BulkAddOffspringMode mode, int unsexed, int bucks, int does, int stillborn)
    {
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        litter.Stillborn = 2;
        this.littersRepository.Seed(litter);
        await this.littersRepository.UpdateLitter(litter);
        var initialRats = this.ratsRepository.Rats.Count;

        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = mode,
            UnsexedCount = unsexed,
            Bucks = bucks,
            Does = does,
            Stillborn = stillborn
        });

        result.Outcome.ShouldBe(BulkAddOffspringOutcome.ValidationFailed);
        result.Errors.ShouldNotBeEmpty();
        result.Offspring.ShouldBeEmpty();
        litter.Stillborn.ShouldBe(2);
        litter.Offspring.ShouldBeEmpty();
        this.ratsRepository.Rats.Count.ShouldBe(initialRats);
        (await this.littersRepository.GetLitter(litter.Id))!.Stillborn.ShouldBe(2);
    }

    [Fact]
    public async Task Bulk_add_accepts_exactly_100_live_rats()
    {
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        this.littersRepository.Seed(litter);

        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Unsexed,
            UnsexedCount = 100
        });

        result.IsSuccess.ShouldBeTrue();
        result.CreatedCount.ShouldBe(100);
        litter.Offspring.Count.ShouldBe(100);
        this.ratsRepository.Rats.Count.ShouldBe(100);
    }

    [Fact]
    public async Task Stillborn_add_that_overflows_int_is_rejected_before_writes()
    {
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        litter.Stillborn = int.MaxValue - 1;
        this.littersRepository.Seed(litter);
        var initialRats = this.ratsRepository.Rats.Count;

        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Unsexed,
            UnsexedCount = 2,
            Stillborn = 2
        });

        result.Outcome.ShouldBe(BulkAddOffspringOutcome.ValidationFailed);
        result.Errors.ShouldContain(BulkAddOffspringValidator.StillbornTotalOverflowError);
        result.Offspring.ShouldBeEmpty();
        result.TotalStillborn.ShouldBe(int.MaxValue - 1);
        litter.Stillborn.ShouldBe(int.MaxValue - 1);
        litter.Offspring.ShouldBeEmpty();
        this.ratsRepository.Rats.Count.ShouldBe(initialRats);
        var stored = await this.littersRepository.GetLitter(litter.Id);
        stored.ShouldNotBeNull();
        stored.Stillborn.ShouldBe(int.MaxValue - 1);
        stored.Offspring.ShouldBeEmpty();
    }

    [Fact]
    public async Task Stillborn_add_can_reach_int_max()
    {
        var litter = this.faker.BlankLitter(id: this.faker.Id());
        litter.Stillborn = int.MaxValue - 2;
        this.littersRepository.Seed(litter);

        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Stillborn = 2
        });

        result.IsSuccess.ShouldBeTrue();
        result.TotalStillborn.ShouldBe(int.MaxValue);
        litter.Stillborn.ShouldBe(int.MaxValue);
        (await this.littersRepository.GetLitter(litter.Id))!.Stillborn.ShouldBe(int.MaxValue);
    }

    [Fact]
    public async Task Bulk_add_reports_missing_litter_without_changes()
    {
        var litter = new Litter(987654);

        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Unsexed,
            UnsexedCount = 1
        });

        result.Outcome.ShouldBe(BulkAddOffspringOutcome.LitterNotFound);
        litter.Offspring.ShouldBeEmpty();
        litter.Stillborn.ShouldBe(0);
        this.ratsRepository.Rats.ShouldBeEmpty();
    }
}
