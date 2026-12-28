using Basemix.Lib.Litters;

namespace Basemix.Litters;

/// <summary>
/// Pure parent presentation for the edit litter page.
/// </summary>
public sealed record EditLitterDisplay
{
    public static EditLitterDisplay Empty { get; } = new();

    public string DamText { get; init; } = string.Empty;
    public bool ShowDam { get; init; }
    public bool ShowDamActions { get; init; }
    public string SireText { get; init; } = string.Empty;
    public bool ShowSire { get; init; }
    public bool ShowSireActions { get; init; }

    public static EditLitterDisplay Create(Litter litter)
    {
        var hasDam = litter.DamId != null;
        var hasSire = litter.SireId != null;

        return new EditLitterDisplay
        {
            DamText = hasDam ? litter.DamName ?? "Unnamed Dam" : string.Empty,
            ShowDam = hasDam,
            ShowDamActions = !hasDam,
            SireText = hasSire ? litter.SireName ?? "Unnamed Sire" : string.Empty,
            ShowSire = hasSire,
            ShowSireActions = !hasSire
        };
    }
}
