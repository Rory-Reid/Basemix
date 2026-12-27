using Basemix.Lib.Persistence;
using Basemix.Lib.Rats;

namespace Basemix.Lib.OwnerUpdates.Persistence;

public record PersistedOwnerUpdate
{
    public PersistedOwnerUpdate() {}

    public PersistedOwnerUpdate(OwnerUpdate update)
    {
        this.Id = update.Id.IsAnonymous ? null : update.Id;
        this.RatId = update.RatId;
        this.UpdateDate = update.Date?.ToPersistedDateTime();
        this.Text = update.Text;
    }

    public long? Id { get; init; }
    public long? RatId { get; init; }
    public long? UpdateDate { get; init; }
    public string? Text { get; init; }

    public OwnerUpdate ToModelledUpdate() =>
        new(
            this.Id.HasValue ? new OwnerUpdateIdentity(this.Id.Value) : OwnerUpdateIdentity.Anonymous,
            this.RatId.HasValue ? new RatIdentity(this.RatId.Value) : RatIdentity.Anonymous,
            this.UpdateDate?.ToDateOnly(),
            this.Text);
}
