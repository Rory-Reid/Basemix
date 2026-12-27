using Basemix.Lib.Identity;
using Basemix.Lib.OwnerUpdates.Persistence;
using Basemix.Lib.Rats;

namespace Basemix.Lib.OwnerUpdates;

/// <summary>
/// A freeform update supplied by a rat's owner with optional update date for organisation
/// </summary>
public class OwnerUpdate
{
    public OwnerUpdate(OwnerUpdateIdentity? id = null,
        RatIdentity? ratId = null,
        DateOnly? date = null,
        string? text = null)
    {
        this.Id = id ?? OwnerUpdateIdentity.Anonymous;
        this.RatId = ratId ?? RatIdentity.Anonymous;
        this.Date = date;
        this.Text = text ?? string.Empty;
    }

    public OwnerUpdateIdentity Id { get; }
    public RatIdentity RatId { get; }
    public DateOnly? Date { get; set; }
    public string Text { get; set; }

    public Task Save(IOwnerUpdatesRepository repository)
    {
        EnsureValidText(this.Text);
        return repository.SaveUpdate(this);
    }

    public static Task<OwnerUpdate> Create(IOwnerUpdatesRepository repository, RatIdentity ratId, string text,
        DateOnly? date = null)
    {
        EnsureValidText(text);
        return repository.AddUpdate(ratId, text, date);
    }

    public static void EnsureValidText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Update text is required.", nameof(text));
        }
    }
}

public class OwnerUpdateIdentity
{
    private OwnerUpdateIdentity() {}
    public OwnerUpdateIdentity(long id)
    {
        if (id <= 0)
        {
            throw new InvalidIdentityException($"Id must be a positive number, not negative or zero. {id} is invalid");
        }

        this.idValue = id;
    }

    private readonly long? idValue = null;

    public long Value
    {
        get
        {
            if (this.idValue == null)
            {
                throw new NoIdentityException("Anonymous ID cannot be retrieved");
            }

            return this.idValue.Value;
        }
    }

    public bool IsAnonymous => this.idValue == null;

    public override bool Equals(object? obj)
    {
        if (obj is OwnerUpdateIdentity id)
        {
            return this.Value == id.Value;
        }

        return false;
    }

    public override int GetHashCode()
    {
        return this.idValue.GetHashCode();
    }

    public static implicit operator long(OwnerUpdateIdentity id) => id.Value;
    public static implicit operator OwnerUpdateIdentity(long id) => new(id);
    public static implicit operator long?(OwnerUpdateIdentity? id) => id?.Value;
    public static implicit operator OwnerUpdateIdentity?(long? id) => id == null ? null : new(id.Value);
    public static bool operator ==(OwnerUpdateIdentity? lhs, OwnerUpdateIdentity? rhs) =>
        (lhs is null || rhs is null)
            ? lhs is null && rhs is null
            : lhs.Equals(rhs);

    public static bool operator !=(OwnerUpdateIdentity? lhs, OwnerUpdateIdentity? rhs) =>
        (lhs is null || rhs is null)
            ? !(lhs is null && rhs is null)
            : !lhs.Equals(rhs);

    public static OwnerUpdateIdentity Anonymous => new();
}
