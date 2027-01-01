using System.ComponentModel;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Settings.Persistence;
using Basemix.Shared;

namespace Basemix.Litters;

public class BulkAddOffspringViewModel : PageViewModel, IInitializableViewModel
{
    private readonly ILittersRepository repository;
    private readonly IProfileRepository profileRepository;
    private Litter? litter;
    private BulkAddOffspringForm form = new();
    private bool litterLoaded;
    private string? errorMessage;
    private string? resultSummary;

    public BulkAddOffspringViewModel(ILittersRepository repository, IProfileRepository profileRepository)
    {
        this.repository = repository;
        this.profileRepository = profileRepository;
        this.form.PropertyChanged += this.OnFormPropertyChanged;
    }

    public long LitterId { get; set; }

    public bool LitterLoaded
    {
        get => this.litterLoaded;
        private set
        {
            if (this.SetProperty(ref this.litterLoaded, value))
            {
                this.NotifyVisibility();
            }
        }
    }

    public Litter? Litter
    {
        get => this.litter;
        private set
        {
            if (this.SetProperty(ref this.litter, value))
            {
                this.OnPropertyChanged(nameof(this.LitterSummary));
            }
        }
    }

    public BulkAddOffspringForm Form
    {
        get => this.form;
        private set
        {
            if (ReferenceEquals(this.form, value))
            {
                return;
            }

            this.form.PropertyChanged -= this.OnFormPropertyChanged;
            this.SetProperty(ref this.form, value);
            value.PropertyChanged += this.OnFormPropertyChanged;
            this.OnPropertyChanged(nameof(this.PrefixSwitchEnabled));
        }
    }

    public bool PrefixSwitchEnabled => this.form.HasBreederName;

    public string? ErrorMessage
    {
        get => this.errorMessage;
        private set
        {
            if (this.SetProperty(ref this.errorMessage, value))
            {
                this.OnPropertyChanged(nameof(this.HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrEmpty(this.ErrorMessage);

    public string? ResultSummary
    {
        get => this.resultSummary;
        private set
        {
            if (this.SetProperty(ref this.resultSummary, value))
            {
                this.OnPropertyChanged(nameof(this.StatusMessage));
            }
        }
    }

    public string? StatusMessage => this.resultSummary;

    public string LitterSummary => this.litter == null
        ? string.Empty
        : $"{LitterNames.DisplayName(this.litter)} · {this.litter.Offspring.Count} " +
          $"{(this.litter.Offspring.Count == 1 ? "rat" : "rats")} · {this.litter.Stillborn} stillborn";

    public bool ShowContent => this.HasCompletedLoad && !this.IsLoading && this.LitterLoaded;
    public bool ShowNotFound => this.HasCompletedLoad && !this.IsLoading && !this.LitterLoaded;

    protected override void OnPageLoadStateChanged() => this.NotifyVisibility();

    public async Task InitializeAsync()
    {
        var litter = await this.repository.GetLitter(this.LitterId);
        if (litter == null)
        {
            this.Litter = null;
            this.LitterLoaded = false;
            return;
        }

        var profile = await this.profileRepository.GetDefaultProfile();
        this.Litter = litter;
        this.Form = BulkAddOffspringForm.Create(profile.RatteryName);
        this.ErrorMessage = null;
        this.ResultSummary = null;
        this.LitterLoaded = true;
    }

    public async Task<bool> SaveAsync()
    {
        if (!this.LitterLoaded || this.Litter == null)
        {
            return false;
        }

        this.ErrorMessage = null;
        if (!this.Form.TryBuildRequest(out var request, out var errors))
        {
            this.ErrorMessage = string.Join("\n", errors);
            return false;
        }

        var result = await this.Litter.BulkAddOffspring(this.repository, request);
        if (!result.IsSuccess)
        {
            this.ErrorMessage = result.Errors.Count > 0
                ? string.Join("\n", result.Errors)
                : "Could not add offspring to this litter.";
            return false;
        }

        this.ResultSummary = BulkAddOffspringSummary.Saved(result);
        this.OnPropertyChanged(nameof(this.LitterSummary));
        return true;
    }

    private void OnFormPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BulkAddOffspringForm.BreederName))
        {
            this.OnPropertyChanged(nameof(this.PrefixSwitchEnabled));
        }

        if (this.ErrorMessage != null)
        {
            this.ErrorMessage = null;
        }
    }

    private void NotifyVisibility()
    {
        this.OnPropertyChanged(nameof(this.ShowContent));
        this.OnPropertyChanged(nameof(this.ShowNotFound));
    }
}
