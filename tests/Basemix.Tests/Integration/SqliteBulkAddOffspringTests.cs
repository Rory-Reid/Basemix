using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Persistence;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Tests.sdk;
using Bogus;
using Dapper;
using Microsoft.Data.Sqlite;
using Shouldly;

namespace Basemix.Tests.Integration;

public class SqliteBulkAddOffspringTests : SqliteIntegration
{
    private readonly Faker faker = new();
    private readonly SqliteFixture fixture;
    private readonly SqliteLittersRepository littersRepository;
    private readonly SqliteRatsRepository ratsRepository;

    public SqliteBulkAddOffspringTests(SqliteFixture fixture) : base(fixture)
    {
        this.fixture = fixture;
        this.littersRepository = new SqliteLittersRepository(fixture.GetConnection);
        this.ratsRepository = new SqliteRatsRepository(fixture.GetConnection);
    }

    [Fact]
    public async Task Bulk_add_inserts_rats_inherits_dob_and_updates_stillborn_atomically()
    {
        var dam = await this.fixture.Seed(this.faker.Rat(sex: Sex.Doe));
        var sire = await this.fixture.Seed(this.faker.Rat(sex: Sex.Buck));
        var existing = await this.fixture.Seed(this.faker.Rat(name: "Existing Rat"));
        var litterId = await this.littersRepository.CreateLitter();
        var dateOfBirth = new DateOnly(2019, 6, 3);
        var litter = new Litter(litterId, dam: (dam.Id, dam.Name), sire: (sire.Id, sire.Name),
            dateOfBirth: dateOfBirth)
        {
            Name = "Historical litter",
            BredByMe = true,
            DateOfPairing = dateOfBirth.AddDays(-22),
            Notes = "Historical notes",
            Stillborn = 2
        };
        await this.littersRepository.UpdateLitter(litter);
        await this.littersRepository.AddOffspring(litterId, existing.Id);
        await using var db = new SqliteConnection($"Data Source={this.fixture.Database};Pooling=false");
        var existingRowBefore = await db.QuerySingleAsync<RatRow>(
            "SELECT * FROM rat WHERE id=@Id", new { Id = existing.Id.Value });

        litter = (await this.littersRepository.GetLitter(litterId))!;
        var result = await litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Sexed,
            Bucks = 2,
            Does = 1,
            Stillborn = 3,
            UseBreederNamePrefix = true,
            BreederName = "Oakwood"
        });

        result.IsSuccess.ShouldBeTrue();
        result.Offspring.Select(x => x.Name).ShouldBe(new[]
        {
            "Oakwood Buck 2", "Oakwood Buck 3", "Oakwood Doe 4"
        });
        result.TotalStillborn.ShouldBe(5);

        var reloaded = (await this.littersRepository.GetLitter(litterId)).ShouldNotBeNull();
        reloaded.ShouldSatisfyAllConditions(
            () => reloaded.Stillborn.ShouldBe(5),
            () => reloaded.DamId.ShouldBe(dam.Id),
            () => reloaded.SireId.ShouldBe(sire.Id),
            () => reloaded.DateOfBirth.ShouldBe(dateOfBirth),
            () => reloaded.DateOfPairing.ShouldBe(dateOfBirth.AddDays(-22)),
            () => reloaded.Name.ShouldBe("Historical litter"),
            () => reloaded.Notes.ShouldBe("Historical notes"),
            () => reloaded.Offspring.Count.ShouldBe(4));

        var rows = (await db.QueryAsync<RatRow>(
            "SELECT * FROM rat WHERE litter_id=@Id ORDER BY id", new { Id = litterId })).ToList();
        rows.Count.ShouldBe(4);
        rows[0].id.ShouldBe(existing.Id.Value);
        rows[0].ShouldBe(existingRowBefore);
        rows.Skip(1).Select(x => x.name).ShouldBe(new[]
        {
            "Oakwood Buck 2", "Oakwood Buck 3", "Oakwood Doe 4"
        });
        rows.Skip(1).Select(x => x.sex).ShouldBe(new[] { "Buck", "Buck", "Doe" });
        rows.Skip(1).All(x => x.date_of_birth == dateOfBirth.ToPersistedDateTime()).ShouldBeTrue();
        rows.Skip(1).All(x => x.owned == 1).ShouldBeTrue();
        rows.Skip(1).All(x => x.litter_id == litterId).ShouldBeTrue();
    }

    [Fact]
    public async Task Bulk_add_rolls_back_everything_when_a_rat_insert_fails()
    {
        var litterId = await this.littersRepository.CreateLitter();
        var litter = (await this.littersRepository.GetLitter(litterId))!;
        litter.Stillborn = 1;
        await this.littersRepository.UpdateLitter(litter);
        litter = (await this.littersRepository.GetLitter(litterId))!;
        await using var db = new SqliteConnection($"Data Source={this.fixture.Database};Pooling=false");
        var triggerName = $"bulk_fail_{Guid.NewGuid():N}";
        await db.ExecuteAsync(
            $"""
            CREATE TRIGGER {triggerName}
            BEFORE INSERT ON rat
            WHEN NEW.name = 'Rollback Buck 2'
            BEGIN
                SELECT RAISE(ABORT, 'boom');
            END;
            """);
        try
        {
            await Should.ThrowAsync<SqliteException>(() =>
                litter.BulkAddOffspring(this.littersRepository, new BulkAddOffspringRequest
                {
                    Mode = BulkAddOffspringMode.Sexed,
                    Bucks = 2,
                    Does = 1,
                    Stillborn = 4,
                    UseBreederNamePrefix = true,
                    BreederName = "Rollback"
                }));

            var ratCount = await db.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM rat WHERE litter_id=@Id", new { Id = litterId });
            var stillborn = await db.ExecuteScalarAsync<int>(
                "SELECT stillborn FROM litter WHERE id=@Id", new { Id = litterId });
            ratCount.ShouldBe(0);
            stillborn.ShouldBe(1);
            litter.Offspring.ShouldBeEmpty();
            litter.Stillborn.ShouldBe(1);
        }
        finally
        {
            await db.ExecuteAsync($"DROP TRIGGER IF EXISTS {triggerName}");
        }
    }

    [Fact]
    public async Task Bulk_add_rejects_stillborn_total_overflow_before_writes()
    {
        var litterId = await this.littersRepository.CreateLitter();
        var litter = (await this.littersRepository.GetLitter(litterId))!;
        litter.Stillborn = int.MaxValue - 1;
        await this.littersRepository.UpdateLitter(litter);

        var result = await this.littersRepository.BulkAddOffspring(litterId, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Unsexed,
            UnsexedCount = 2,
            Stillborn = 2
        });

        result.Outcome.ShouldBe(BulkAddOffspringOutcome.ValidationFailed);
        result.Errors.ShouldContain(BulkAddOffspringValidator.StillbornTotalOverflowError);
        result.Offspring.ShouldBeEmpty();
        result.TotalStillborn.ShouldBe(int.MaxValue - 1);

        var reloaded = (await this.littersRepository.GetLitter(litterId)).ShouldNotBeNull();
        reloaded.Stillborn.ShouldBe(int.MaxValue - 1);
        reloaded.Offspring.ShouldBeEmpty();
        await using var db = new SqliteConnection($"Data Source={this.fixture.Database};Pooling=false");
        var ratCount = await db.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM rat WHERE litter_id=@Id", new { Id = litterId });
        ratCount.ShouldBe(0);
    }

    [Fact]
    public async Task Bulk_add_allows_stillborn_total_at_int_max()
    {
        var litterId = await this.littersRepository.CreateLitter();
        var litter = (await this.littersRepository.GetLitter(litterId))!;
        litter.Stillborn = int.MaxValue - 2;
        await this.littersRepository.UpdateLitter(litter);

        var result = await this.littersRepository.BulkAddOffspring(litterId, new BulkAddOffspringRequest
        {
            Stillborn = 2
        });

        result.IsSuccess.ShouldBeTrue();
        result.TotalStillborn.ShouldBe(int.MaxValue);
        var reloaded = (await this.littersRepository.GetLitter(litterId)).ShouldNotBeNull();
        reloaded.Stillborn.ShouldBe(int.MaxValue);
    }

    [Fact]
    public async Task Bulk_add_returns_not_found_for_missing_litter_and_writes_nothing()
    {
        await using var db = new SqliteConnection($"Data Source={this.fixture.Database};Pooling=false");
        var ratCountBefore = await db.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM rat");

        var result = await this.littersRepository.BulkAddOffspring(long.MaxValue, new BulkAddOffspringRequest
        {
            Mode = BulkAddOffspringMode.Unsexed,
            UnsexedCount = 2,
            Stillborn = 1
        });

        result.Outcome.ShouldBe(BulkAddOffspringOutcome.LitterNotFound);
        (await db.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM rat")).ShouldBe(ratCountBefore);
    }

    private record RatRow(
        long id,
        string? name,
        string? sex,
        string? variety,
        long? date_of_birth,
        string? notes,
        long? litter_id,
        long? date_of_death,
        long? owned,
        long? owner_id,
        long? dead,
        long? death_reason_id,
        string? photo_id);
}
