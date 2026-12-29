using Basemix.Lib.Owners;

namespace Basemix.Owners;

/// <summary>
/// Pure display model for the owner profile page. Owns formatting and visibility rules so native
/// pages can bind directly without computing text or flags in code-behind.
/// </summary>
public sealed record OwnerProfileDisplay
{
    public static OwnerProfileDisplay Empty { get; } = new();

    public string DisplayName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Notes { get; init; }
    public IReadOnlyList<OwnerRatDisplayItem> Rats { get; init; } = Array.Empty<OwnerRatDisplayItem>();

    public bool ShowEmailRow => !string.IsNullOrWhiteSpace(this.Email);
    public bool CanEmail => this.ShowEmailRow;
    public string? EmailUri => this.ShowEmailRow ? $"mailto:{this.Email}" : null;

    public bool ShowPhoneRow => !string.IsNullOrWhiteSpace(this.Phone);
    public bool CanCall => this.ShowPhoneRow;
    public string? PhoneUri => this.ShowPhoneRow ? $"tel:{this.Phone}" : null;

    public bool ShowNotesRow => !string.IsNullOrWhiteSpace(this.Notes);
    public bool ShowNoContact => !this.ShowEmailRow && !this.ShowPhoneRow && !this.ShowNotesRow;
    public bool ShowNoRats => this.Rats.Count == 0;

    public static OwnerProfileDisplay Create(Owner owner)
    {
        var email = string.IsNullOrWhiteSpace(owner.Email) ? null : owner.Email;
        var phone = string.IsNullOrWhiteSpace(owner.Phone) ? null : owner.Phone;
        var notes = string.IsNullOrWhiteSpace(owner.Notes) ? null : owner.Notes;
        return new OwnerProfileDisplay
        {
            DisplayName = string.IsNullOrWhiteSpace(owner.Name) ? "Unnamed owner" : owner.Name!.Trim(),
            Email = email,
            Phone = phone,
            Notes = notes,
            Rats = owner.Rats
                .Select(rat => new OwnerRatDisplayItem(
                    rat.Id.Value,
                    string.IsNullOrWhiteSpace(rat.Name) ? "Unnamed rat" : rat.Name!.Trim()))
                .ToList()
        };
    }
}

public sealed record OwnerRatDisplayItem(long Id, string DisplayName);
