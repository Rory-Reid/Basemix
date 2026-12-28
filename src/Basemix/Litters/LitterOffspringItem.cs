using Basemix.Lib.Litters;

namespace Basemix.Litters;

/// <summary>
/// Observable-list item for displaying a litter's offspring in native pages.
/// </summary>
public sealed record LitterOffspringItem(long Id, string Name, string? OwnerName, Offspring Source)
{
    public LitterOffspringItem(Offspring offspring)
        : this(
            offspring.Id.Value,
            string.IsNullOrWhiteSpace(offspring.Name) ? "Unnamed rat" : offspring.Name!.Trim(),
            offspring.OwnerName,
            offspring)
    {
    }

    public bool HasOwnerName => !string.IsNullOrWhiteSpace(this.OwnerName);
}
