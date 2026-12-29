using Basemix.Lib.Litters;
using Basemix.Shared;

namespace Basemix.Litters;

/// <summary>
/// Pure display model for the litter profile page. Owns formatting and visibility rules so native
/// pages can bind directly without computing text or flags in code-behind.
/// </summary>
public sealed record LitterProfileDisplay
{
    public static LitterProfileDisplay Empty { get; } = new();

    public static LitterProfileDisplay NotFound { get; } = new()
    {
        ShowNotFound = true
    };

    public bool ShowContent { get; init; }
    public bool ShowNotFound { get; init; }
    public string Title { get; init; } = string.Empty;
    public string DamText { get; init; } = string.Empty;
    public bool ShowDam { get; init; }
    public bool ShowDamActions { get; init; }
    public string SireText { get; init; } = string.Empty;
    public bool ShowSire { get; init; }
    public bool ShowSireActions { get; init; }
    public string PairingText { get; init; } = string.Empty;
    public string BirthText { get; init; } = string.Empty;
    public string StillbornText { get; init; } = string.Empty;
    public bool ShowStillborn { get; init; }
    public string? NotesText { get; init; }
    public bool ShowNotes { get; init; }
    public bool ShowEstimates { get; init; }
    public string? EarliestBirthText { get; init; }
    public bool ShowEarliestBirth => !string.IsNullOrEmpty(this.EarliestBirthText);
    public string? LatestBirthText { get; init; }
    public bool ShowLatestBirth => !string.IsNullOrEmpty(this.LatestBirthText);
    public string? WeanedText { get; init; }
    public bool ShowWeaned => !string.IsNullOrEmpty(this.WeanedText);
    public string? SeparateSexesText { get; init; }
    public bool ShowSeparateSexes => !string.IsNullOrEmpty(this.SeparateSexesText);
    public string? RehomeText { get; init; }
    public bool ShowRehome => !string.IsNullOrEmpty(this.RehomeText);
    public bool ShowNoOffspring { get; init; }

    public static LitterProfileDisplay Create(
        Litter litter,
        Estimation estimates,
        bool showEstimates,
        int offspringCount)
    {
        var hasDam = litter.DamId != null;
        var hasSire = litter.SireId != null;

        return new LitterProfileDisplay
        {
            ShowContent = true,
            Title = LitterNames.DisplayName(litter),
            DamText = hasDam ? litter.DamName ?? "Unnamed Dam" : string.Empty,
            ShowDam = hasDam,
            ShowDamActions = !hasDam,
            SireText = hasSire ? litter.SireName ?? "Unnamed Sire" : string.Empty,
            ShowSire = hasSire,
            ShowSireActions = !hasSire,
            PairingText = DateDisplay.FormatOrFallback(litter.DateOfPairing, "Not set"),
            BirthText = DateDisplay.FormatOrFallback(litter.DateOfBirth, "Not set"),
            StillbornText = litter.Stillborn.ToString(),
            ShowStillborn = litter.Stillborn > 0,
            NotesText = litter.Notes,
            ShowNotes = !string.IsNullOrEmpty(litter.Notes),
            ShowEstimates = showEstimates,
            EarliestBirthText = DateDisplay.FormatDate(estimates.EarliestDateOfBirth),
            LatestBirthText = DateDisplay.FormatDate(estimates.LatestDateOfBirth),
            WeanedText = DateDisplay.FormatDate(estimates.EarliestFullyWeanedDate),
            SeparateSexesText = DateDisplay.FormatDate(estimates.EarliestSeparateSexesDate),
            RehomeText = DateDisplay.FormatDate(estimates.EarliestRehomeDate),
            ShowNoOffspring = offspringCount == 0
        };
    }
}
