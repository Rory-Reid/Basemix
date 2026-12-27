using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;

namespace Basemix.Tests.sdk;

public class MemoryRatsRepository : IRatsRepository
{
    private readonly MemoryPersistenceBackplane backplane;
    
    public MemoryRatsRepository(MemoryPersistenceBackplane? backplane = null)
    {
        this.backplane = backplane ?? new();
    }

    private NextId NextId => this.backplane.NextRatId.Get;
    public Dictionary<RatIdentity, Rat> Rats => this.backplane.Rats;

    public Task<long> CreateRat()
    {
        var rat = new Rat(this.NextId()) { Owned = true };
        this.Rats.Add(rat.Id, rat);
        return Task.FromResult(rat.Id.Value);
    }

    public Task<long> AddRat(Rat rat)
    {
        var id = this.NextId();
        this.Rats.Add(id, CopyOf(rat, id));
        return Task.FromResult(id);
    }

    public Task UpdateRat(Rat rat)
    {
        this.Rats[rat.Id] = CopyOf(rat, rat.Id);
        return Task.CompletedTask;
    }

    public Task<Rat?> GetRat(long id)
    {
        this.Rats.TryGetValue(id, out var rat);
        return Task.FromResult(rat);
    }

    public Task<List<Rat>> GetAll() =>
        Task.FromResult(this.Rats.Values.ToList());

    public Task DeleteRat(long id)
    {
        this.Rats.Remove(id);
        foreach (var updateId in this.backplane.OwnerUpdates
                     .Where(x => x.Value.RatId == id)
                     .Select(x => x.Key)
                     .ToList())
        {
            this.backplane.OwnerUpdates.Remove(updateId);
        }

        return Task.CompletedTask;
    }

    public Task<List<RatSearchResult>> SearchRat(string? nameSearchTerm = null, bool? deceased = null,
        bool? owned = null, Sex? sex = null, bool? isAssignedToLitter = null)
    {
        var results = this.Rats.Values.AsEnumerable();

        if (!string.IsNullOrEmpty(nameSearchTerm))
        {
            results = results.Where(r => (r.Name ?? string.Empty).ToLower().Contains(nameSearchTerm.ToLower()));
        }

        results = deceased switch
        {
            true => results.Where(r => r.DateOfDeath.HasValue),
            false => results.Where(r => !r.DateOfDeath.HasValue),
            _ => results
        };

        results = owned switch
        {
            true => results.Where(r => r.Owned),
            false => results.Where(r => !r.Owned),
            _ => results
        };

        results = sex switch
        {
            Sex.Doe => results.Where(r => r.Sex == Sex.Doe),
            Sex.Buck => results.Where(r => r.Sex == Sex.Buck),
            _ => results
        };
        
        results = isAssignedToLitter switch
        {
            true => results.Where(r => this.backplane.Litters.Any(l => l.Value.Offspring.Any(o => o.Id == r.Id))),
            false => results.Where(r => !this.backplane.Litters.Any(l => l.Value.Offspring.Any(o => o.Id == r.Id))),
            _ => results
        };

        return Task.FromResult(results.Select(r => r.ToSearchResult()).ToList());
    }

    private static Rat CopyOf(Rat rat, RatIdentity id) =>
        new(id, rat.Name, rat.Sex, rat.Variety, rat.DateOfBirth, CopyOf(rat.Litters), rat.OwnerId, rat.OwnerName)
        {
            Notes = rat.Notes,
            Owned = rat.Owned,
            Dead = rat.Dead,
            DateOfDeath = rat.DateOfDeath,
            DeathReason = rat.DeathReason,
            PhotoId = rat.PhotoId
        };

    private static List<RatLitter> CopyOf(List<RatLitter> litters) =>
        litters.Select(l => new RatLitter(l.Id, l.DateOfBirth, l.PairedWith, l.OffspringCount)).ToList();
}