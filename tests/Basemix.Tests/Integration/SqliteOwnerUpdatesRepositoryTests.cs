using Basemix.Lib.OwnerUpdates;
using Basemix.Lib.OwnerUpdates.Persistence;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Tests.sdk;
using Bogus;
using Dapper;
using Shouldly;

namespace Basemix.Tests.Integration;

public class SqliteOwnerUpdatesRepositoryTests : SqliteIntegration
{
    private readonly Faker faker = new();
    private readonly SqliteFixture fixture;
    private readonly SqliteOwnerUpdatesRepository repository;
    private readonly SqliteRatsRepository ratsRepository;

    public SqliteOwnerUpdatesRepositoryTests(SqliteFixture fixture) : base(fixture)
    {
        this.fixture = fixture;
        this.repository = new SqliteOwnerUpdatesRepository(this.fixture.GetConnection);
        this.ratsRepository = new SqliteRatsRepository(this.fixture.GetConnection);
    }

    [Fact]
    public async Task Can_add_update()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());
        var date = this.faker.Date.PastDateOnly();
        var text = this.faker.Lorem.Paragraphs();

        var added = await this.repository.AddUpdate(rat.Id, text, date);
        var stored = (await this.GetUpdates(rat.Id)).ShouldHaveSingleItem();

        stored.ShouldSatisfyAllConditions(
            () => stored.Id.ShouldBe(added.Id),
            () => stored.RatId.ShouldBe(rat.Id),
            () => stored.Date.ShouldBe(date),
            () => stored.Text.ShouldBe(text));
    }

    [Fact]
    public async Task Date_is_optional()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());

        var added = await this.repository.AddUpdate(rat.Id, this.faker.Lorem.Sentence());
        var stored = (await this.GetUpdates(rat.Id)).ShouldHaveSingleItem();

        stored.ShouldSatisfyAllConditions(
            () => stored.Date.ShouldBeNull(),
            () => stored.Text.ShouldBe(added.Text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t  \n")]
    public async Task Rejects_updates_without_text(string text)
    {
        var rat = await this.fixture.Seed(this.faker.Rat());

        await Should.ThrowAsync<ArgumentException>(() => this.repository.AddUpdate(rat.Id, text));
        (await this.GetUpdates(rat.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Rejects_saving_an_update_without_text()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());
        var originalText = this.faker.Lorem.Sentence();
        var added = await this.repository.AddUpdate(rat.Id, originalText);
        added.Text = "   ";

        await Should.ThrowAsync<ArgumentException>(() => added.Save(this.repository));

        var stored = (await this.GetUpdates(rat.Id)).ShouldHaveSingleItem();
        stored.Text.ShouldBe(originalText);
    }

    [Fact]
    public async Task Updates_are_sorted_by_date_then_insert_order_with_undated_last()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());
        var otherRat = await this.fixture.Seed(this.faker.Rat());

        var earlierJan = await this.repository.AddUpdate(rat.Id, "earlier Jan", new DateOnly(2026, 1, 10));
        var undatedFirst = await this.repository.AddUpdate(rat.Id, "undated first");
        var march = await this.repository.AddUpdate(rat.Id, "March", new DateOnly(2026, 3, 1));
        var laterJan = await this.repository.AddUpdate(rat.Id, "later Jan", new DateOnly(2026, 1, 10));
        var feb = await this.repository.AddUpdate(rat.Id, "Feb", new DateOnly(2026, 2, 1));
        await this.repository.AddUpdate(otherRat.Id, "other rat", new DateOnly(2026, 5, 1));
        var undatedSecond = await this.repository.AddUpdate(rat.Id, "undated second");

        var result = await this.repository.GetUpdatesForRat(rat.Id);

        result.Result.ShouldBe(GetRatOwnerUpdatesResult.Success);
        result.OwnerUpdates.ShouldNotBeNull().Updates.Select(x => x.Id).ShouldBe(new[]
        {
            march.Id,
            feb.Id,
            laterJan.Id,
            earlierJan.Id,
            undatedSecond.Id,
            undatedFirst.Id,
        });
    }

    [Fact]
    public async Task Get_updates_returns_rat_not_found_for_missing_rat()
    {
        var result = await this.repository.GetUpdatesForRat(long.MaxValue);

        result.Result.ShouldBe(GetRatOwnerUpdatesResult.RatNotFound);
        result.OwnerUpdates.ShouldBeNull();
    }

    [Fact]
    public async Task Get_updates_includes_rat_name()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());
        await this.repository.AddUpdate(rat.Id, "An update");

        var result = await this.repository.GetUpdatesForRat(rat.Id);

        result.OwnerUpdates.ShouldNotBeNull().RatName.ShouldBe(rat.Name);
    }

    [Fact]
    public async Task Adding_an_update_for_a_missing_rat_fails()
    {
        await Should.ThrowAsync<InvalidOperationException>(() =>
            this.repository.AddUpdate(long.MaxValue, "Orphaned update"));
    }

    [Fact]
    public async Task Can_update_text_and_date()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());
        var added = await this.repository.AddUpdate(rat.Id, this.faker.Lorem.Sentence(), new DateOnly(2025, 5, 1));
        var newDate = new DateOnly(2026, 6, 2);
        var newText = this.faker.Lorem.Paragraphs();

        added.Date = newDate;
        added.Text = newText;
        await added.Save(this.repository);

        var stored = (await this.GetUpdates(rat.Id)).ShouldHaveSingleItem();
        stored.ShouldSatisfyAllConditions(
            () => stored.Id.ShouldBe(added.Id),
            () => stored.Date.ShouldBe(newDate),
            () => stored.Text.ShouldBe(newText));
    }

    [Fact]
    public async Task Can_remove_date_from_update()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());
        var added = await this.repository.AddUpdate(rat.Id, this.faker.Lorem.Sentence(), new DateOnly(2026, 1, 1));

        added.Date = null;
        added.Text = "Still here";
        await added.Save(this.repository);

        var stored = (await this.GetUpdates(rat.Id)).ShouldHaveSingleItem();
        stored.ShouldSatisfyAllConditions(
            () => stored.Date.ShouldBeNull(),
            () => stored.Text.ShouldBe("Still here"));
    }

    [Fact]
    public async Task Can_delete_update()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());
        var added = await this.repository.AddUpdate(rat.Id, this.faker.Lorem.Sentence());

        await this.repository.DeleteUpdate(added.Id);

        (await this.GetUpdates(rat.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Deleting_a_rat_deletes_its_updates()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());
        var otherRat = await this.fixture.Seed(this.faker.Rat());
        await this.repository.AddUpdate(rat.Id, "Delete me");
        var otherUpdate = await this.repository.AddUpdate(otherRat.Id, "Keep me");

        await this.ratsRepository.DeleteRat(rat.Id);

        (await this.repository.GetUpdatesForRat(rat.Id)).Result.ShouldBe(GetRatOwnerUpdatesResult.RatNotFound);
        (await this.GetUpdates(otherRat.Id)).ShouldContain(x => x.Id == otherUpdate.Id);
    }

    [Fact]
    public async Task Database_rejects_blank_update_text()
    {
        var rat = await this.fixture.Seed(this.faker.Rat());

        using var db = this.fixture.GetConnection();
        await Should.ThrowAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
            db.ExecuteAsync(
                "INSERT INTO owner_update (rat_id, text) VALUES (@RatId, @Text)",
                new { RatId = rat.Id.Value, Text = "   " }));
    }

    private async Task<List<OwnerUpdate>> GetUpdates(RatIdentity ratId)
    {
        var result = await this.repository.GetUpdatesForRat(ratId);
        result.Result.ShouldBe(GetRatOwnerUpdatesResult.Success);
        return result.OwnerUpdates.ShouldNotBeNull().Updates;
    }
}
