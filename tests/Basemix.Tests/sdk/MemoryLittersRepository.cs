using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Rats;

namespace Basemix.Tests.sdk;

public class MemoryLittersRepository : ILittersRepository
{
    private readonly MemoryPersistenceBackplane backplane;

    public MemoryLittersRepository(MemoryPersistenceBackplane? backplane = null)
    {
        this.backplane = backplane ?? new();
    }
    
    private NextId NextId => this.backplane.NextLitterId.Get;
    public Dictionary<LitterIdentity, Litter> Litters => this.backplane.Litters;
    
    public Task<Litter?> GetLitter(long id)
    {
        return this.Litters.TryGetValue(id, out var litter)
            ? Task.FromResult(CopyOf(litter, this.UpdateNames(litter.Offspring)).AsNullable())
            : Task.FromResult((Litter?)null);
    }

    public Task<List<LitterOverview>> SearchLitters(bool? bredByMe = null)
    {
        var results = this.Litters.Values.AsEnumerable();
        
        results = bredByMe switch
        {
            true => results.Where(x => x.BredByMe),
            false => results.Where(x => !x.BredByMe),
            _ => results
        };
            
        return Task.FromResult(results.Select(x => new LitterOverview(x.Id)
        {
            Name = x.Name,
            DateOfBirth = x.DateOfBirth,
            Dam = x.DamName,
            Sire = x.SireName,
            OffspringCount = x.Offspring.Count
        }).ToList());
    }

    public Task<long> CreateLitter(RatIdentity? damId = null, RatIdentity? sireId = null)
    {
        var id = this.NextId();

        (RatIdentity Id, string? Name)? dam = null;
        (RatIdentity Id, string? Name)? sire = null;
        
        if (damId != null)
        {
            if (!this.backplane.Rats.TryGetValue(damId, out var damRat))
            {
                throw new Exception("Dam Id not found");
            }

            dam = new(damId, damRat.Name);
        }

        if (sireId != null)
        {
            if (!this.backplane.Rats.TryGetValue(sireId, out var sireRat))
            {
                throw new Exception("Sire Id not found");
            }

            sire = new(sireId, sireRat.Name);
        }
        
        this.Litters.Add(id, new Litter(id, dam: dam, sire: sire) {BredByMe = true});
        return Task.FromResult(id);
    }

    public Task UpdateLitter(Litter litter)
    {
        if (this.Litters.ContainsKey(litter.Id))
        {
            this.Litters[litter.Id] = CopyOf(litter);
        }
        else
        {
            throw new Exception($"Litter {litter.Id} not found!");
        }

        return Task.CompletedTask;
    }

    public Task<AddOffspringResult> AddOffspring(LitterIdentity id, RatIdentity ratId)
    {
        if (this.backplane.Rats.TryGetValue(ratId, out var rat) &&
            this.Litters.TryGetValue(id, out var litter))
        {
            var offspring = litter.Offspring.ToList();
            offspring.Add(new Offspring(ratId, rat.Name));
            this.Litters[id] = CopyOf(litter, offspring);
            
            return Task.FromResult(AddOffspringResult.Success);
        }

        return Task.FromResult(AddOffspringResult.NonExistantRatOrLitter);
    }

    public Task<BulkAddOffspringResult> BulkAddOffspring(LitterIdentity id, BulkAddOffspringRequest request)
    {
        var errors = BulkAddOffspringValidator.Validate(request);
        if (errors.Count > 0)
        {
            return Task.FromResult(new BulkAddOffspringResult
            {
                Outcome = BulkAddOffspringOutcome.ValidationFailed,
                Errors = errors,
                AddedStillborn = request.Stillborn
            });
        }

        if (!this.Litters.TryGetValue(id, out var litter))
        {
            return Task.FromResult(new BulkAddOffspringResult
            {
                Outcome = BulkAddOffspringOutcome.LitterNotFound,
                AddedStillborn = request.Stillborn
            });
        }

        var stillbornError = BulkAddOffspringValidator.ValidateStillbornTotal(litter.Stillborn, request.Stillborn);
        if (stillbornError != null)
        {
            return Task.FromResult(new BulkAddOffspringResult
            {
                Outcome = BulkAddOffspringOutcome.ValidationFailed,
                Errors = new[] { stillbornError },
                AddedStillborn = request.Stillborn,
                TotalStillborn = litter.Stillborn
            });
        }

        var items = BulkAddOffspringNaming.Build(request, litter.Offspring.Count);
        var newRats = new List<(RatIdentity Id, Rat Rat)>();
        foreach (var item in items)
        {
            var ratId = new RatIdentity(this.backplane.NextRatId.Get());
            newRats.Add((ratId, new Rat(ratId, item.Name, item.Sex, dateOfBirth: litter.DateOfBirth)
            {
                Owned = true
            }));
        }

        var created = newRats.Select(x => new Offspring(x.Id, x.Rat.Name)).ToList();
        foreach (var (ratId, rat) in newRats)
        {
            this.backplane.Rats.Add(ratId, rat);
        }

        var updatedLitter = CopyOf(litter, litter.Offspring.Concat(created).ToList());
        updatedLitter.Stillborn = litter.Stillborn + request.Stillborn;
        this.Litters[id] = updatedLitter;

        return Task.FromResult(new BulkAddOffspringResult
        {
            Outcome = BulkAddOffspringOutcome.Success,
            Offspring = created,
            UnsexedCount = request.Mode == BulkAddOffspringMode.Unsexed ? request.UnsexedCount : 0,
            BuckCount = request.Mode == BulkAddOffspringMode.Sexed ? request.Bucks : 0,
            DoeCount = request.Mode == BulkAddOffspringMode.Sexed ? request.Does : 0,
            AddedStillborn = request.Stillborn,
            TotalStillborn = updatedLitter.Stillborn
        });
    }

    public Task<RemoveOffspringResult> RemoveOffspring(LitterIdentity id, RatIdentity ratId)
    {
        var litter = this.Litters[id];
        var rat = litter.Offspring.SingleOrDefault(x => x.Id == ratId);
        if (rat == null)
        {
            return Task.FromResult(RemoveOffspringResult.NothingToRemove);
        }
        
        var offspring = litter.Offspring.ToList();
        offspring.Remove(rat);
        this.Litters[id] = CopyOf(litter, offspring);
        return Task.FromResult(RemoveOffspringResult.Success);

    }

    public Task DeleteLitter(LitterIdentity id)
    {
        this.Litters.Remove(id);
        return Task.CompletedTask;
    }

    public void Seed(Litter litter) => this.backplane.Seed(litter);

    private List<Offspring> UpdateNames(IEnumerable<Offspring> offspring) =>
        offspring.Select(x => x with {Name = this.backplane.Rats[x.Id].Name}).ToList();
    
    private static Litter CopyOf(Litter litter, List<Offspring>? newOffspring = null) =>
        new(
            litter.Id,
            litter.DamId == null
                ? null
                : (litter.DamId, litter.DamName!),
            litter.SireId == null
                ? null
                : (litter.SireId, litter.SireName!),
            litter.DateOfBirth,
            newOffspring ?? litter.Offspring.ToList())
        {
            Name = litter.Name,
            BredByMe = litter.BredByMe,
            DateOfPairing = litter.DateOfPairing,
            Notes = litter.Notes,
            Stillborn = litter.Stillborn
        };
}