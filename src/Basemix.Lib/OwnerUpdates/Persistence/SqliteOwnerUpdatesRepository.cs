using Basemix.Lib.Persistence;
using Basemix.Lib.Rats;
using Dapper;

namespace Basemix.Lib.OwnerUpdates.Persistence;

public class SqliteOwnerUpdatesRepository : IOwnerUpdatesRepository
{
    private readonly GetDatabase getDatabase;

    public SqliteOwnerUpdatesRepository(GetDatabase getDatabase)
    {
        this.getDatabase = getDatabase;
    }

    public async Task<RatOwnerUpdatesResult> GetUpdatesForRat(RatIdentity ratId)
    {
        using var db = this.getDatabase();

        using var reader = await db.QueryMultipleAsync(
            """
            SELECT id, name
            FROM rat
            WHERE id=@RatId;

            SELECT id, rat_id, update_date, text
            FROM owner_update
            WHERE rat_id=@RatId
            ORDER BY (update_date IS NULL) ASC, update_date DESC, id DESC
            """,
            new { RatId = ratId.Value });

        var rat = await reader.ReadSingleOrDefaultAsync<RatRow>();
        if (rat == null)
        {
            return RatOwnerUpdatesResult.RatNotFound();
        }

        var updates = (await reader.ReadAsync<PersistedOwnerUpdate>())
            .Select(x => x.ToModelledUpdate())
            .ToList();

        return RatOwnerUpdatesResult.Found(new RatOwnerUpdates(rat.Name, updates));
    }

    public async Task<OwnerUpdate> AddUpdate(RatIdentity ratId, string text, DateOnly? date = null)
    {
        OwnerUpdate.EnsureValidText(text);

        using var db = this.getDatabase();

        var id = await db.ExecuteScalarAsync<long?>(
            """
            INSERT INTO owner_update (rat_id, update_date, text)
            SELECT @RatId, @UpdateDate, @Text
            WHERE EXISTS (SELECT 1 FROM rat WHERE id=@RatId)
            RETURNING id
            """,
            new { RatId = ratId.Value, UpdateDate = date?.ToPersistedDateTime(), Text = text });

        if (id == null)
        {
            throw new InvalidOperationException($"Rat {ratId.Value} does not exist.");
        }

        return new OwnerUpdate(new OwnerUpdateIdentity(id.Value), ratId, date, text);
    }

    public async Task SaveUpdate(OwnerUpdate update)
    {
        OwnerUpdate.EnsureValidText(update.Text);

        using var db = this.getDatabase();

        await db.ExecuteAsync(
            """
            UPDATE owner_update
            SET update_date=@UpdateDate,
                text=@Text
            WHERE id=@Id AND rat_id=@RatId
            """,
            new PersistedOwnerUpdate(update));
    }

    public async Task DeleteUpdate(OwnerUpdateIdentity id)
    {
        using var db = this.getDatabase();

        await db.ExecuteAsync(
            "DELETE FROM owner_update WHERE id=@Id",
            new { Id = id.Value });
    }

    private record RatRow(long Id, string? Name);
}
