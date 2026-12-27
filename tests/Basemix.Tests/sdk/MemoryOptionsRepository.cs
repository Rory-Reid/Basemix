using Basemix.Lib.Settings.Persistence;

namespace Basemix.Tests.sdk;

public class MemoryOptionsRepository : IOptionsRepository
{
    private readonly MemoryPersistenceBackplane backplane;
    
    public MemoryOptionsRepository(MemoryPersistenceBackplane? backplane = null)
    {
        this.backplane = backplane ?? new();
    }

    public Task<List<DeathReason>> GetDeathReasons(bool includeHidden = false, long? includeReasonId = null)
    {
        var reasons = this.backplane.DeathReasons.Values
            .Where(r => includeHidden || !r.Hidden || r.Id == includeReasonId)
            .OrderBy(r => r.Reason, StringComparer.Ordinal)
            .ToList();
        return Task.FromResult(reasons);
    }

    public Task<DeathReason> AddDeathReason(string reason)
    {
        var id = this.backplane.NextDeathReasonId.Get();
        while (this.backplane.DeathReasons.ContainsKey(id))
        {
            id = this.backplane.NextDeathReasonId.Get();
        }

        var deathReason = new DeathReason(id, $"local:{Guid.CreateVersion7()}", reason, false, false);
        this.backplane.DeathReasons.Add(id, deathReason);
        return Task.FromResult(deathReason);
    }

    public Task<RenameDeathReasonResult> RenameDeathReason(long id, string reason)
    {
        if (!this.backplane.DeathReasons.TryGetValue(id, out var deathReason))
        {
            return Task.FromResult(RenameDeathReasonResult.NotFound);
        }

        if (deathReason.IsBuiltin)
        {
            return Task.FromResult(RenameDeathReasonResult.Builtin);
        }

        this.backplane.DeathReasons[id] = deathReason with { Reason = reason };
        return Task.FromResult(RenameDeathReasonResult.Success);
    }

    public Task<HideDeathReasonResult> HideDeathReason(long id)
    {
        if (!this.backplane.DeathReasons.TryGetValue(id, out var deathReason))
        {
            return Task.FromResult(HideDeathReasonResult.NotFound);
        }

        this.backplane.DeathReasons[id] = deathReason with { Hidden = true };
        return Task.FromResult(HideDeathReasonResult.Success);
    }

    public Task<RestoreDeathReasonResult> RestoreDeathReason(long id)
    {
        if (!this.backplane.DeathReasons.TryGetValue(id, out var deathReason))
        {
            return Task.FromResult(RestoreDeathReasonResult.NotFound);
        }

        this.backplane.DeathReasons[id] = deathReason with { Hidden = false };
        return Task.FromResult(RestoreDeathReasonResult.Success);
    }

    public Task<DeleteDeathReasonResult> DeleteDeathReason(long id)
    {
        if (!this.backplane.DeathReasons.TryGetValue(id, out var deathReason))
        {
            return Task.FromResult(DeleteDeathReasonResult.NotFound);
        }

        if (deathReason.IsBuiltin)
        {
            return Task.FromResult(DeleteDeathReasonResult.Builtin);
        }

        if (this.backplane.Rats.Values.Any(r => r.DeathReason?.Id == id))
        {
            return Task.FromResult(DeleteDeathReasonResult.InUse);
        }

        this.backplane.DeathReasons.Remove(id);
        return Task.FromResult(DeleteDeathReasonResult.Success);
    }
}
