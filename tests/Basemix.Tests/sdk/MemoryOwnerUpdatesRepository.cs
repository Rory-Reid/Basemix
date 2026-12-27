using Basemix.Lib.OwnerUpdates;
using Basemix.Lib.OwnerUpdates.Persistence;
using Basemix.Lib.Rats;

namespace Basemix.Tests.sdk;

public class MemoryOwnerUpdatesRepository : IOwnerUpdatesRepository
{
    private readonly MemoryPersistenceBackplane backplane;

    public MemoryOwnerUpdatesRepository(MemoryPersistenceBackplane? backplane = null)
    {
        this.backplane = backplane ?? new();
    }

    private NextId NextId => this.backplane.NextOwnerUpdateId.Get;
    public Dictionary<OwnerUpdateIdentity, OwnerUpdate> Updates => this.backplane.OwnerUpdates;

    public Task<RatOwnerUpdatesResult> GetUpdatesForRat(RatIdentity ratId)
    {
        if (!this.backplane.Rats.TryGetValue(ratId, out var rat))
        {
            return Task.FromResult(RatOwnerUpdatesResult.RatNotFound());
        }

        var updates = this.Updates.Values
            .Where(x => x.RatId == ratId)
            .OrderBy(x => x.Date is null ? 1 : 0)
            .ThenByDescending(x => x.Date)
            .ThenByDescending(x => x.Id.Value)
            .Select(CopyOf)
            .ToList();

        return Task.FromResult(RatOwnerUpdatesResult.Found(new RatOwnerUpdates(rat.Name, updates)));
    }

    public Task<OwnerUpdate> AddUpdate(RatIdentity ratId, string text, DateOnly? date = null)
    {
        OwnerUpdate.EnsureValidText(text);

        if (!this.backplane.Rats.ContainsKey(ratId))
        {
            throw new InvalidOperationException($"Rat {ratId.Value} does not exist.");
        }

        var update = new OwnerUpdate(this.NextId(), ratId, date, text);
        this.Updates.Add(update.Id, update);
        return Task.FromResult(CopyOf(update));
    }

    public Task SaveUpdate(OwnerUpdate update)
    {
        OwnerUpdate.EnsureValidText(update.Text);

        if (!this.Updates.ContainsKey(update.Id))
        {
            throw new Exception($"Owner update {update.Id} not found!");
        }

        this.Updates[update.Id] = CopyOf(update);
        return Task.CompletedTask;
    }

    public Task DeleteUpdate(OwnerUpdateIdentity id)
    {
        this.Updates.Remove(id);
        return Task.CompletedTask;
    }

    private static OwnerUpdate CopyOf(OwnerUpdate update) =>
        new(update.Id, update.RatId, update.Date, update.Text);
}
