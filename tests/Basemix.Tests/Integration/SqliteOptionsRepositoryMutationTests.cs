using Basemix.Db;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Lib.Settings.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Basemix.Tests.Integration;

public class SqliteOptionsRepositoryMutationTests : IAsyncLifetime
{
    private readonly string databasePath =
        Path.Combine(Path.GetTempPath(), $"basemix-options-{Guid.NewGuid():N}.sqlite");

    private SqliteOptionsRepository repository = null!;
    private SqliteRatsRepository ratsRepository = null!;

    public Task InitializeAsync()
    {
        var migrator = new Migrator(this.databasePath, this.databasePath, NullLogger<Migrator>.Instance);
        migrator.Start();

        SqliteConnection Connection() => new($"Data Source={this.databasePath};Pooling=false");
        this.repository = new SqliteOptionsRepository(Connection);
        this.ratsRepository = new SqliteRatsRepository(Connection);
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        File.Delete(this.databasePath);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Adds_a_custom_death_reason_with_a_unique_local_code()
    {
        var first = await this.repository.AddDeathReason("Old age");
        var second = await this.repository.AddDeathReason("Old age");

        first.ShouldSatisfyAllConditions(
            reason => reason.Id.ShouldBeGreaterThan(0),
            reason => reason.Code.ShouldStartWith("local:"),
            reason => reason.Reason.ShouldBe("Old age"),
            reason => reason.IsBuiltin.ShouldBeFalse(),
            reason => reason.Hidden.ShouldBeFalse());
        second.Code.ShouldNotBe(first.Code);

        var uuidText = first.Code["local:".Length..];
        Guid.TryParse(uuidText, out var uuid).ShouldBeTrue();
        uuid.ToString().ShouldBe(uuidText);
        uuidText[14].ShouldBe('7');

        var reasons = await this.repository.GetDeathReasons(includeHidden: true);
        reasons.ShouldContain(first);
        reasons.ShouldContain(second);
    }

    [Fact]
    public async Task Renames_a_custom_death_reason_without_changing_its_code()
    {
        var created = await this.repository.AddDeathReason("Old age");

        var result = await this.repository.RenameDeathReason(created.Id, "Age related");

        result.ShouldBe(RenameDeathReasonResult.Success);
        var updated = (await this.repository.GetDeathReasons(includeHidden: true))
            .Single(r => r.Id == created.Id);
        updated.ShouldSatisfyAllConditions(
            reason => reason.Reason.ShouldBe("Age related"),
            reason => reason.Code.ShouldBe(created.Code));
    }

    [Fact]
    public async Task Cannot_rename_a_builtin_death_reason()
    {
        var builtin = (await this.repository.GetDeathReasons()).First(r => r.IsBuiltin);

        var result = await this.repository.RenameDeathReason(builtin.Id, "Something else");

        result.ShouldBe(RenameDeathReasonResult.Builtin);
        var stored = (await this.repository.GetDeathReasons(includeHidden: true))
            .Single(r => r.Id == builtin.Id);
        stored.Reason.ShouldBe(builtin.Reason);
    }

    [Fact]
    public async Task Cannot_rename_an_unknown_death_reason()
    {
        var result = await this.repository.RenameDeathReason(long.MaxValue, "Something else");

        result.ShouldBe(RenameDeathReasonResult.NotFound);
    }

    [Fact]
    public async Task Hides_and_restores_a_death_reason()
    {
        var builtin = (await this.repository.GetDeathReasons()).First(r => r.IsBuiltin);

        (await this.repository.HideDeathReason(builtin.Id)).ShouldBe(HideDeathReasonResult.Success);

        (await this.repository.GetDeathReasons()).ShouldNotContain(r => r.Id == builtin.Id);
        (await this.repository.GetDeathReasons(includeReasonId: builtin.Id))
            .Single(r => r.Id == builtin.Id)
            .Hidden.ShouldBeTrue();
        (await this.repository.GetDeathReasons(includeHidden: true))
            .Single(r => r.Id == builtin.Id)
            .Hidden.ShouldBeTrue();

        (await this.repository.RestoreDeathReason(builtin.Id)).ShouldBe(RestoreDeathReasonResult.Success);

        (await this.repository.GetDeathReasons())
            .Single(r => r.Id == builtin.Id)
            .Hidden.ShouldBeFalse();
    }

    [Fact]
    public async Task Deletes_an_unused_custom_death_reason()
    {
        var created = await this.repository.AddDeathReason("Old age");

        var result = await this.repository.DeleteDeathReason(created.Id);

        result.ShouldBe(DeleteDeathReasonResult.Success);
        (await this.repository.GetDeathReasons(includeHidden: true)).ShouldNotContain(r => r.Id == created.Id);
    }

    [Fact]
    public async Task Cannot_delete_a_builtin_death_reason()
    {
        var builtin = (await this.repository.GetDeathReasons()).First(r => r.IsBuiltin);

        var result = await this.repository.DeleteDeathReason(builtin.Id);

        result.ShouldBe(DeleteDeathReasonResult.Builtin);
        (await this.repository.GetDeathReasons(includeHidden: true)).ShouldContain(r => r.Id == builtin.Id);
    }

    [Fact]
    public async Task Cannot_delete_a_custom_death_reason_used_by_a_rat()
    {
        var created = await this.repository.AddDeathReason("Old age");
        var rat = await Rat.Create(this.ratsRepository);
        rat.Dead = true;
        rat.DeathReason = new RatDeathReason(created.Id, created.Reason);
        await rat.Save(this.ratsRepository);

        var result = await this.repository.DeleteDeathReason(created.Id);

        result.ShouldBe(DeleteDeathReasonResult.InUse);
        (await this.repository.GetDeathReasons(includeHidden: true)).ShouldContain(r => r.Id == created.Id);
    }

    [Fact]
    public async Task Deleting_an_unknown_death_reason_reports_not_found()
    {
        var result = await this.repository.DeleteDeathReason(long.MaxValue);

        result.ShouldBe(DeleteDeathReasonResult.NotFound);
    }

    [Fact]
    public async Task Rat_records_only_load_the_death_reason_id_and_label()
    {
        var builtin = (await this.repository.GetDeathReasons()).First();
        var rat = await Rat.Create(this.ratsRepository);
        rat.Dead = true;
        rat.DeathReason = new RatDeathReason(builtin.Id, builtin.Reason);
        await rat.Save(this.ratsRepository);

        var stored = await this.ratsRepository.GetRat(rat.Id.Value);

        stored.ShouldNotBeNull().DeathReason
            .ShouldBe(new RatDeathReason(builtin.Id, builtin.Reason));
    }
}
