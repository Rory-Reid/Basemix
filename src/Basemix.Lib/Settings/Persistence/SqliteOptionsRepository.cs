using Dapper;

namespace Basemix.Lib.Settings.Persistence;


public interface IOptionsRepository
{
    Task<List<DeathReason>> GetDeathReasons(bool includeHidden = false, long? includeReasonId = null);
    Task<DeathReason> AddDeathReason(string reason);
    Task<RenameDeathReasonResult> RenameDeathReason(long id, string reason);
    Task<HideDeathReasonResult> HideDeathReason(long id);
    Task<RestoreDeathReasonResult> RestoreDeathReason(long id);
    Task<DeleteDeathReasonResult> DeleteDeathReason(long id);
}

public class SqliteOptionsRepository : IOptionsRepository
{
    private readonly GetDatabase getDatabase;

    public SqliteOptionsRepository(GetDatabase getDatabase)
    {
        this.getDatabase = getDatabase;
    }
    
    public async Task<List<DeathReason>> GetDeathReasons(bool includeHidden = false, long? includeReasonId = null)
    {
        using var db = this.getDatabase();

        var reasons = await db.QueryAsync<DeathReason>(
            """
            SELECT id, code, reason, is_builtin, hidden
            FROM death_reason
            WHERE @IncludeHidden OR hidden = FALSE OR id = @IncludeReasonId
            ORDER BY reason
            """,
            new { IncludeHidden = includeHidden, IncludeReasonId = includeReasonId });

        return reasons.ToList();
    }

    public async Task<DeathReason> AddDeathReason(string reason)
    {
        using var db = this.getDatabase();

        return await db.QuerySingleAsync<DeathReason>(
            """
            INSERT INTO death_reason (code, reason, is_builtin, hidden)
            VALUES (@Code, @Reason, FALSE, FALSE)
            RETURNING id, code, reason, is_builtin, hidden
            """,
            new { Code = $"local:{Guid.CreateVersion7()}", Reason = reason });
    }

    public async Task<RenameDeathReasonResult> RenameDeathReason(long id, string reason)
    {
        using var db = this.getDatabase();

        var isBuiltin = await db.QuerySingleOrDefaultAsync<bool?>(
            "SELECT is_builtin FROM death_reason WHERE id = @Id", new { Id = id });
        if (isBuiltin == null)
        {
            return RenameDeathReasonResult.NotFound;
        }

        if (isBuiltin.Value)
        {
            return RenameDeathReasonResult.Builtin;
        }

        await db.ExecuteAsync(
            "UPDATE death_reason SET reason = @Reason WHERE id = @Id",
            new { Id = id, Reason = reason });
        return RenameDeathReasonResult.Success;
    }

    public async Task<HideDeathReasonResult> HideDeathReason(long id) =>
        await this.SetHidden(id, true)
            ? HideDeathReasonResult.Success
            : HideDeathReasonResult.NotFound;

    public async Task<RestoreDeathReasonResult> RestoreDeathReason(long id) =>
        await this.SetHidden(id, false)
            ? RestoreDeathReasonResult.Success
            : RestoreDeathReasonResult.NotFound;

    private async Task<bool> SetHidden(long id, bool hidden)
    {
        using var db = this.getDatabase();

        var affected = await db.ExecuteAsync(
            "UPDATE death_reason SET hidden = @Hidden WHERE id = @Id",
            new { Id = id, Hidden = hidden });
        return affected > 0;
    }

    public async Task<DeleteDeathReasonResult> DeleteDeathReason(long id)
    {
        using var db = this.getDatabase();

        var isBuiltin = await db.QuerySingleOrDefaultAsync<bool?>(
            "SELECT is_builtin FROM death_reason WHERE id = @Id", new { Id = id });
        if (isBuiltin == null)
        {
            return DeleteDeathReasonResult.NotFound;
        }

        if (isBuiltin.Value)
        {
            return DeleteDeathReasonResult.Builtin;
        }

        var usage = await db.ExecuteScalarAsync<long>(
            "SELECT COUNT(1) FROM rat WHERE death_reason_id = @Id", new { Id = id });
        if (usage > 0)
        {
            return DeleteDeathReasonResult.InUse;
        }

        await db.ExecuteAsync("DELETE FROM death_reason WHERE id = @Id", new { Id = id });
        return DeleteDeathReasonResult.Success;
    }
}

public record DeathReason
{
    public DeathReason() {}

    public DeathReason(long id, string code, string reason, bool isBuiltin, bool hidden)
    {
        this.Id = id;
        this.Code = code;
        this.Reason = reason;
        this.IsBuiltin = isBuiltin;
        this.Hidden = hidden;
    }

    public long Id { get; init; }
    public string Code { get; init; } = null!;
    public string Reason { get; init; } = null!;
    public bool IsBuiltin { get; init; }
    public bool Hidden { get; init; }
}

public enum RenameDeathReasonResult
{
    Error = default,
    Success,
    NotFound,
    Builtin
}

public enum HideDeathReasonResult
{
    Error = default,
    Success,
    NotFound
}

public enum RestoreDeathReasonResult
{
    Error = default,
    Success,
    NotFound
}

public enum DeleteDeathReasonResult
{
    Error = default,
    Success,
    NotFound,
    Builtin,
    InUse
}
