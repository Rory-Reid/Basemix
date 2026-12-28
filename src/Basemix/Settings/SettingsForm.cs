using System.Collections.ObjectModel;
using Basemix.Lib.Pedigrees;
using Basemix.Lib.Settings;
using Basemix.Shared;

namespace Basemix.Settings;

/// <summary>
/// Pure, observable form state for the settings page. Entries stay as text so the view model owns
/// parsing and validation while native controls bind directly to the form.
/// </summary>
public sealed class SettingsForm : ObservableViewModel
{
    public const string InvalidNumbersMessage = "Enter valid numbers for all numeric settings.";

    public static readonly PedigreeOrientation[] Orientations =
    {
        PedigreeOrientation.LeftToRight,
        PedigreeOrientation.RightToLeft,
        PedigreeOrientation.TopToBottom,
        PedigreeOrientation.BottomToTop
    };

    public static readonly string[] OrientationLabels =
    {
        "Left to right",
        "Right to left",
        "Top to bottom",
        "Bottom to top"
    };

    private string? ratteryName;
    private string? ageWeeksBeforeMonths;
    private string? pedigreeFooter;
    private bool showRatSex;
    private int selectedOrientationIndex;
    private string? fontLabel;
    private string? photoMaxResolution;
    private bool compressPhotos;
    private string? minBirthDaysAfterPairing;
    private string? maxBirthDaysAfterPairing;
    private string? minWeaningDaysAfterBirth;
    private string? minSeparationDaysAfterBirth;
    private string? minRehomeDaysAfterBirth;

    public ObservableCollection<string> OrientationOptions { get; } = new(OrientationLabels);

    public string? RatteryName
    {
        get => this.ratteryName;
        set => this.SetProperty(ref this.ratteryName, value);
    }

    public string? AgeWeeksBeforeMonths
    {
        get => this.ageWeeksBeforeMonths;
        set => this.SetProperty(ref this.ageWeeksBeforeMonths, value);
    }

    public string? PedigreeFooter
    {
        get => this.pedigreeFooter;
        set => this.SetProperty(ref this.pedigreeFooter, value);
    }

    public bool ShowRatSex
    {
        get => this.showRatSex;
        set => this.SetProperty(ref this.showRatSex, value);
    }

    public int SelectedOrientationIndex
    {
        get => this.selectedOrientationIndex;
        set
        {
            if (value < 0 || value >= Orientations.Length)
            {
                return;
            }

            this.SetProperty(ref this.selectedOrientationIndex, value);
        }
    }

    public string? FontLabel
    {
        get => this.fontLabel;
        private set => this.SetProperty(ref this.fontLabel, value);
    }

    public string? PhotoMaxResolution
    {
        get => this.photoMaxResolution;
        set => this.SetProperty(ref this.photoMaxResolution, value);
    }

    public bool CompressPhotos
    {
        get => this.compressPhotos;
        set => this.SetProperty(ref this.compressPhotos, value);
    }

    public string? MinBirthDaysAfterPairing
    {
        get => this.minBirthDaysAfterPairing;
        set => this.SetProperty(ref this.minBirthDaysAfterPairing, value);
    }

    public string? MaxBirthDaysAfterPairing
    {
        get => this.maxBirthDaysAfterPairing;
        set => this.SetProperty(ref this.maxBirthDaysAfterPairing, value);
    }

    public string? MinWeaningDaysAfterBirth
    {
        get => this.minWeaningDaysAfterBirth;
        set => this.SetProperty(ref this.minWeaningDaysAfterBirth, value);
    }

    public string? MinSeparationDaysAfterBirth
    {
        get => this.minSeparationDaysAfterBirth;
        set => this.SetProperty(ref this.minSeparationDaysAfterBirth, value);
    }

    public string? MinRehomeDaysAfterBirth
    {
        get => this.minRehomeDaysAfterBirth;
        set => this.SetProperty(ref this.minRehomeDaysAfterBirth, value);
    }

    public static SettingsForm FromProfile(Profile profile) => new()
    {
        RatteryName = profile.RatteryName,
        AgeWeeksBeforeMonths = profile.AgeDisplay.WeeksBeforeMonths.ToString(),
        PedigreeFooter = profile.Pedigree.Footer,
        ShowRatSex = profile.Pedigree.ShowSex,
        SelectedOrientationIndex = Math.Max(0, Array.IndexOf(Orientations, profile.Pedigree.Pdf.Orientation)),
        FontLabel = $"Font family: {profile.Pedigree.Pdf.Font} (currently fixed)",
        PhotoMaxResolution = profile.Photo.MaxResolution.ToString(),
        CompressPhotos = profile.Photo.CompressionEnabled,
        MinBirthDaysAfterPairing = profile.LitterEstimation.MinBirthDaysAfterPairing.ToString(),
        MaxBirthDaysAfterPairing = profile.LitterEstimation.MaxBirthDaysAfterPairing.ToString(),
        MinWeaningDaysAfterBirth = profile.LitterEstimation.MinWeaningDaysAfterBirth.ToString(),
        MinSeparationDaysAfterBirth = profile.LitterEstimation.MinSeparationDaysAfterBirth.ToString(),
        MinRehomeDaysAfterBirth = profile.LitterEstimation.MinRehomeDaysAfterBirth.ToString()
    };

    /// <summary>
    /// Parses all numeric entries before touching the profile. If any entry is invalid, the profile
    /// is left unchanged and an error is reported through <paramref name="errors"/>.
    /// </summary>
    public bool TryApplyTo(Profile profile, out List<string> errors)
    {
        errors = new List<string>();

        if (!int.TryParse(this.AgeWeeksBeforeMonths, out var weeksBeforeMonths) ||
            !int.TryParse(this.PhotoMaxResolution, out var maxResolution) ||
            !int.TryParse(this.MinBirthDaysAfterPairing, out var minBirth) ||
            !int.TryParse(this.MaxBirthDaysAfterPairing, out var maxBirth) ||
            !int.TryParse(this.MinWeaningDaysAfterBirth, out var weaning) ||
            !int.TryParse(this.MinSeparationDaysAfterBirth, out var separation) ||
            !int.TryParse(this.MinRehomeDaysAfterBirth, out var rehome))
        {
            errors.Add(InvalidNumbersMessage);
            return false;
        }

        profile.RatteryName = this.RatteryName;
        profile.AgeDisplay.WeeksBeforeMonths = weeksBeforeMonths;
        profile.Pedigree.Footer = this.PedigreeFooter;
        profile.Pedigree.ShowSex = this.ShowRatSex;
        profile.Pedigree.Pdf.Orientation = Orientations[
            Math.Clamp(this.SelectedOrientationIndex, 0, Orientations.Length - 1)];
        profile.Photo.MaxResolution = maxResolution;
        profile.Photo.CompressionEnabled = this.CompressPhotos;
        profile.LitterEstimation.MinBirthDaysAfterPairing = minBirth;
        profile.LitterEstimation.MaxBirthDaysAfterPairing = maxBirth;
        profile.LitterEstimation.MinWeaningDaysAfterBirth = weaning;
        profile.LitterEstimation.MinSeparationDaysAfterBirth = separation;
        profile.LitterEstimation.MinRehomeDaysAfterBirth = rehome;
        return true;
    }
}
