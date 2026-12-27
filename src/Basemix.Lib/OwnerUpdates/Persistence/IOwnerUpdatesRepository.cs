using Basemix.Lib.Rats;

namespace Basemix.Lib.OwnerUpdates.Persistence;

public interface IOwnerUpdatesRepository
{
    /// <summary>
    /// Returns the rat's name and its updates, ordered newest first by update date with undated updates last, then by
    /// insertion order (most recently added first).
    /// </summary>
    Task<RatOwnerUpdatesResult> GetUpdatesForRat(RatIdentity ratId);

    Task<OwnerUpdate> AddUpdate(RatIdentity ratId, string text, DateOnly? date = null);
    Task SaveUpdate(OwnerUpdate update);
    Task DeleteUpdate(OwnerUpdateIdentity id);
}
