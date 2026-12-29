namespace Basemix.OwnerUpdates;

public sealed record OwnerUpdatesDraft(
    string? NewUpdateText,
    DateOnly? NewUpdateDate,
    Lib.OwnerUpdates.OwnerUpdateIdentity? EditingUpdateId,
    string? EditingUpdateText,
    DateOnly? EditingUpdateDate);

/// <summary>
/// In-memory, session-scoped draft store for the owner-updates form. Shell flyout navigation
/// recreates detail pages, so the page's VM cannot retain an unsent add/edit draft by itself.
/// Drafts are cleared after successful mutations or explicit cancellation.
/// </summary>
public sealed class OwnerUpdatesDraftStore
{
    private readonly Dictionary<long, OwnerUpdatesDraft> drafts = new();
    private readonly object gate = new();

    public void Save(long ratId, OwnerUpdatesDraft draft)
    {
        lock (this.gate)
        {
            this.drafts[ratId] = draft;
        }
    }

    public bool TryGet(long ratId, out OwnerUpdatesDraft draft)
    {
        lock (this.gate)
        {
            return this.drafts.TryGetValue(ratId, out draft!);
        }
    }

    public void Clear(long ratId)
    {
        lock (this.gate)
        {
            this.drafts.Remove(ratId);
        }
    }
}
