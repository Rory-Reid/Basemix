using Basemix.Lib.Rats;

namespace Basemix.Rats;

/// <summary>
/// Pure display model for the rat profile page. Owns formatting and visibility rules so native
/// pages can bind directly without computing text or flags in code-behind.
/// </summary>
public sealed record RatProfileDisplay
{
    public const string OwnerLinkColour = "#0692AA";
    public const string DefaultTextColour = "#1C1C1E";

    public static RatProfileDisplay Empty { get; } = new();

    public bool HasPhoto { get; init; }
    public bool ShowMissingPhoto { get; init; }
    public string OwnerText { get; init; } = string.Empty;
    public string OwnerTextColour { get; init; } = DefaultTextColour;
    public bool CanOpenOwner { get; init; }
    public bool ShowOwnerUpdates { get; init; }
    public string? SexText { get; init; }
    public bool HasSex => this.SexText != null;
    public string? DateOfBirthText { get; init; }
    public bool HasDateOfBirth => this.DateOfBirthText != null;
    public string? AgeText { get; init; }
    public bool ShowAge => this.AgeText != null;
    public string? DateOfDeathText { get; init; }
    public bool HasDateOfDeath => this.DateOfDeathText != null;
    public string? CauseOfDeathText { get; init; }
    public bool HasCauseOfDeath => this.CauseOfDeathText != null;
    public string? VarietyText { get; init; }
    public bool HasVariety => !string.IsNullOrEmpty(this.VarietyText);
    public string? NotesText { get; init; }
    public bool HasNotes => !string.IsNullOrEmpty(this.NotesText);
    public bool ShowNoLitters { get; init; }
    public bool ShowNoPedigree { get; init; }
    public bool ShowPedigree { get; init; }

    public static RatProfileDisplay Create(
        Rat rat,
        bool hasPhoto,
        bool photoMissing,
        string? age,
        bool ratIsSenior,
        bool ratTooOld,
        bool pedigreeLoaded,
        int litterCount)
    {
        var ageText = rat.DateOfBirth.HasValue && !ratTooOld ? age : null;
        if (ageText != null && ratIsSenior)
        {
            ageText += " (age will not be calculated after 4 years unless date of death is set)";
        }

        var hasOwner = rat.OwnerId != null;
        var ownerText = hasOwner
            ? rat.OwnerName ?? "Unnamed Owner"
            : rat.Owned ? "Owned by me" : "Not owned";

        return new RatProfileDisplay
        {
            HasPhoto = hasPhoto,
            ShowMissingPhoto = photoMissing,
            OwnerText = ownerText,
            OwnerTextColour = hasOwner ? OwnerLinkColour : DefaultTextColour,
            CanOpenOwner = hasOwner,
            ShowOwnerUpdates = hasOwner || !rat.Owned,
            SexText = rat.Sex?.ToString(),
            DateOfBirthText = FormatDate(rat.DateOfBirth),
            AgeText = ageText,
            DateOfDeathText = FormatDate(rat.DateOfDeath),
            CauseOfDeathText = rat.DeathReason?.Reason,
            VarietyText = rat.Variety,
            NotesText = rat.Notes,
            ShowNoLitters = litterCount == 0,
            ShowNoPedigree = !pedigreeLoaded,
            ShowPedigree = pedigreeLoaded
        };
    }

    private static string? FormatDate(DateOnly? date) => date?.ToString("d MMM yyyy");
}
