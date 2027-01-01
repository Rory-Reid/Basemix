using System.Collections.ObjectModel;
using Basemix.Lib.Litters;
using Basemix.Shared;

namespace Basemix.Litters;

public sealed class BulkAddOffspringForm : ObservableViewModel
{
    private const int UnsexedModeIndex = 0;
    private const int SexedModeIndex = 1;

    private int selectedModeIndex;
    private string? unsexedCountText = "1";
    private string? bucksText = "0";
    private string? doesText = "0";
    private string? stillbornText = "0";
    private bool useBreederNamePrefix = true;
    private string? breederName;

    public ObservableCollection<string> ModeOptions { get; } = new(new[] { "Unsexed", "Bucks and does" });

    public static BulkAddOffspringForm Create(string? breederName) => new()
    {
        BreederName = breederName
    };

    public int SelectedModeIndex
    {
        get => this.selectedModeIndex;
        set
        {
            if (value is not (UnsexedModeIndex or SexedModeIndex))
            {
                return;
            }

            if (this.SetProperty(ref this.selectedModeIndex, value))
            {
                this.OnPropertyChanged(nameof(this.IsUnsexedMode));
                this.OnPropertyChanged(nameof(this.IsSexedMode));
                this.OnPropertyChanged(nameof(this.SummaryText));
            }
        }
    }

    public bool IsUnsexedMode => this.SelectedModeIndex == UnsexedModeIndex;
    public bool IsSexedMode => this.SelectedModeIndex == SexedModeIndex;

    public string? UnsexedCountText
    {
        get => this.unsexedCountText;
        set
        {
            if (this.SetProperty(ref this.unsexedCountText, value))
            {
                this.OnPropertyChanged(nameof(this.SummaryText));
            }
        }
    }

    public string? BucksText
    {
        get => this.bucksText;
        set
        {
            if (this.SetProperty(ref this.bucksText, value))
            {
                this.OnPropertyChanged(nameof(this.SummaryText));
            }
        }
    }

    public string? DoesText
    {
        get => this.doesText;
        set
        {
            if (this.SetProperty(ref this.doesText, value))
            {
                this.OnPropertyChanged(nameof(this.SummaryText));
            }
        }
    }

    public string? StillbornText
    {
        get => this.stillbornText;
        set
        {
            if (this.SetProperty(ref this.stillbornText, value))
            {
                this.OnPropertyChanged(nameof(this.SummaryText));
            }
        }
    }

    public bool UseBreederNamePrefix
    {
        get => this.useBreederNamePrefix;
        set
        {
            if (this.SetProperty(ref this.useBreederNamePrefix, value))
            {
                this.OnPropertyChanged(nameof(this.PrefixDescription));
                this.OnPropertyChanged(nameof(this.SummaryText));
            }
        }
    }

    public string? BreederName
    {
        get => this.breederName;
        set
        {
            if (this.SetProperty(ref this.breederName, value))
            {
                this.OnPropertyChanged(nameof(this.HasBreederName));
                this.OnPropertyChanged(nameof(this.PrefixDescription));
                this.OnPropertyChanged(nameof(this.SummaryText));
            }
        }
    }

    public bool HasBreederName => !string.IsNullOrWhiteSpace(this.BreederName);

    public string PrefixDescription => !this.HasBreederName
        ? "No breeder name is configured in Settings."
        : this.UseBreederNamePrefix
            ? $"Names start with \"{this.BreederName!.Trim()}\"."
            : "Names will not include the breeder name prefix.";

    public string SummaryText =>
        this.TryBuildRequest(out var request, out _)
            ? BulkAddOffspringSummary.Preview(request)
            : "Enter valid counts to see a summary.";

    public bool TryBuildRequest(out BulkAddOffspringRequest request, out List<string> errors)
    {
        request = new BulkAddOffspringRequest();
        errors = new List<string>();
        var unsexed = 0;
        var bucks = 0;
        var does = 0;
        var stillborn = 0;

        if (this.IsUnsexedMode)
        {
            if (!TryParseCount(this.UnsexedCountText, out unsexed))
            {
                errors.Add("Unsexed count must be a whole number of 0 or more.");
            }
        }
        else
        {
            if (!TryParseCount(this.BucksText, out bucks))
            {
                errors.Add("Bucks must be a whole number of 0 or more.");
            }

            if (!TryParseCount(this.DoesText, out does))
            {
                errors.Add("Does must be a whole number of 0 or more.");
            }
        }

        if (!TryParseCount(this.StillbornText, out stillborn))
        {
            errors.Add("Stillborn must be a whole number of 0 or more.");
        }

        if (errors.Count == 0 && (long)unsexed + bucks + does > BulkAddOffspringValidator.MaxLiveRatsPerSubmission)
        {
            errors.Add(BulkAddOffspringValidator.TooManyLiveRatsError);
        }

        if (errors.Count == 0 && (long)unsexed + bucks + does + stillborn <= 0)
        {
            errors.Add("Enter at least one live rat or stillborn.");
        }

        if (errors.Count > 0)
        {
            return false;
        }

        request = new BulkAddOffspringRequest
        {
            Mode = this.IsUnsexedMode ? BulkAddOffspringMode.Unsexed : BulkAddOffspringMode.Sexed,
            UnsexedCount = this.IsUnsexedMode ? unsexed : 0,
            Bucks = this.IsSexedMode ? bucks : 0,
            Does = this.IsSexedMode ? does : 0,
            Stillborn = stillborn,
            UseBreederNamePrefix = this.UseBreederNamePrefix,
            BreederName = this.BreederName
        };
        return true;
    }

    private static bool TryParseCount(string? value, out int count) =>
        int.TryParse(value?.Trim(), out count) && count >= 0;
}
