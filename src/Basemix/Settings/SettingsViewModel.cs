using System.Collections.ObjectModel;
using Basemix.Lib.Settings;
using Basemix.Lib.Settings.Persistence;
using Basemix.Shared;

namespace Basemix.Settings;

public class SettingsViewModel : ConfirmingViewModel, IInitializableViewModel, IDraftPreservingViewModel
{
    private IProfileRepository Repository { get; }
    private IUiModeStore UiModeStore { get; }
    private INavigator Nav { get; }

    public SettingsViewModel(IProfileRepository repository, IUiModeStore uiModeStore, INavigator nav)
    {
        this.Repository = repository;
        this.UiModeStore = uiModeStore;
        this.Nav = nav;
    }

    private bool settingsLoaded;
    private Profile profile = null!;
    private SettingsForm form = new();
    private bool usingNewUi;
    private string? uiChangeMessage;

    public bool SettingsLoaded
    {
        get => this.settingsLoaded;
        private set
        {
            if (this.SetProperty(ref this.settingsLoaded, value))
            {
                this.OnPropertyChanged(nameof(this.ShowLoading));
            }
        }
    }

    public bool ShowLoading => !this.SettingsLoaded || this.IsLoading;

    protected override void OnPageLoadStateChanged() => this.OnPropertyChanged(nameof(this.ShowLoading));

    public ObservableCollection<string> ErrorMessages { get; } = new();
    public bool ShowError => this.ErrorMessages.Count > 0;
    public string? ErrorMessage => !this.ShowError
        ? null
        : this.ErrorMessages.Count == 1 && this.ErrorMessages[0] == SettingsForm.InvalidNumbersMessage
            ? SettingsForm.InvalidNumbersMessage
            : "Settings are invalid and could not be saved:\n" +
              string.Join('\n', this.ErrorMessages.Select(m => $"• {m}"));

    public Profile Profile
    {
        get => this.profile;
        private set => this.SetProperty(ref this.profile, value);
    }

    public SettingsForm Form
    {
        get => this.form;
        private set => this.SetProperty(ref this.form, value);
    }

    public bool UsingNewUi
    {
        get => this.usingNewUi;
        private set
        {
            if (this.SetProperty(ref this.usingNewUi, value))
            {
                this.OnPropertyChanged(nameof(this.InterfaceStatus));
                this.OnPropertyChanged(nameof(this.ToggleButtonText));
            }
        }
    }

    public string? UiChangeMessage
    {
        get => this.uiChangeMessage;
        private set => this.SetProperty(ref this.uiChangeMessage, value);
    }

    public string InterfaceStatus => this.UsingNewUi ? "Using the new interface." : "Using the classic interface.";

    public string ToggleButtonText => this.UsingNewUi
        ? "Switch back to classic interface"
        : "Use new interface (experimental)";

    public async Task InitializeAsync()
    {
        this.Profile = await this.Repository.GetDefaultProfile();
        this.UsingNewUi = this.UiModeStore.Get() == UiMode.Native;
        this.Form = SettingsForm.FromProfile(this.Profile);
        this.SettingsLoaded = true;
    }

    /// <summary>
    /// Reloads the persisted profile after returning from child pages while keeping the user's
    /// in-progress form edits.
    /// </summary>
    public async Task RefreshPreservingDraftAsync()
    {
        var draft = this.SettingsLoaded ? this.Form : null;
        var profile = await this.Repository.GetDefaultProfile();
        this.Profile = profile;
        this.UsingNewUi = this.UiModeStore.Get() == UiMode.Native;
        if (draft == null)
        {
            this.Form = SettingsForm.FromProfile(profile);
        }

        this.SettingsLoaded = true;
    }

    public async Task<bool> SaveAsync()
    {
        if (!this.ValidateSettings())
        {
            return false;
        }

        await this.Repository.UpdateProfileSettings(this.Profile);
        return true;
    }

    public async Task SaveAndGoBack()
    {
        if (await this.SaveAsync())
        {
            await this.Nav.BackAsync();
        }
    }

    /// <summary>
    /// Applies the native form state to the profile, parses numeric entries and saves through the
    /// same validation path as the classic page.
    /// </summary>
    public async Task<bool> SaveFormAsync()
    {
        if (!this.SettingsLoaded || this.Profile == null)
        {
            return false;
        }

        if (!this.Form.TryApplyTo(this.Profile, out var parseErrors))
        {
            this.SetErrorMessages(parseErrors);
            return false;
        }

        return await this.SaveAsync();
    }

    public ConfirmationPrompt ToggleUiPrompt
    {
        get
        {
            var target = this.UsingNewUi ? UiMode.Classic : UiMode.Native;
            var targetName = target == UiMode.Native ? "the new interface" : "the classic interface";
            return new ConfirmationPrompt(
                target == UiMode.Native ? "Switch to the new interface?" : "Switch back to the classic interface?",
                $"Basemix will use {targetName} the next time you open the app. Your data is kept.",
                "Switch");
        }
    }

    public void RequestToggleUi() => this.RequestConfirmation(this.ToggleUiPrompt, this.ToggleUiAsync);

    public Task ToggleUiAsync()
    {
        var target = this.UsingNewUi ? UiMode.Classic : UiMode.Native;
        var targetName = target == UiMode.Native ? "the new interface" : "the classic interface";
        this.UiModeStore.Set(target);
        this.UsingNewUi = target == UiMode.Native;
        this.UiChangeMessage = $"Interface changed. Close and reopen Basemix to use {targetName}.";
        return Task.CompletedTask;
    }

    public Task OpenDeathReasons() => this.Nav.NavigateToAsync("/settings/death-reasons");

    public bool ValidateSettings()
    {
        this.ErrorMessages.Clear();

        if (this.Profile.Photo.MaxResolution is < 100 or > 4320)
        {
            this.ErrorMessages.Add("Photo max resolution must be between 100 and 4320 pixels.");
        }

        var litterEstimation = this.Profile.LitterEstimation;
        if (litterEstimation.MinBirthDaysAfterPairing > litterEstimation.MaxBirthDaysAfterPairing)
        {
            this.ErrorMessages.Add("Minimum DOB after pairing must be before maximum.");
        }

        if (litterEstimation.MinBirthDaysAfterPairing is < 19 or > 23 ||
            litterEstimation.MaxBirthDaysAfterPairing is < 21 or > 25)
        {
            this.ErrorMessages.Add("Gestation is typically 21-23 days.");
        }

        if (litterEstimation.MinWeaningDaysAfterBirth > litterEstimation.MinSeparationDaysAfterBirth)
        {
            this.ErrorMessages.Add("Rats should be weaned before they are separated.");
        }

        if (litterEstimation.MinWeaningDaysAfterBirth is < 7 * 3 or > (7 * 4) + 4)
        {
            this.ErrorMessages.Add("Rats should be fully weaned around 3.5-4 weeks after birth.");
        }

        if (litterEstimation.MinSeparationDaysAfterBirth is < (7 * 4) - 1 or > (7 * 5) + 1)
        {
            this.ErrorMessages.Add("Rats should be separated around 4-5 weeks after birth.");
        }

        if (litterEstimation.MinRehomeDaysAfterBirth < 7 * 6)
        {
            this.ErrorMessages.Add("Rehoming should be no sooner than 6 weeks after birth.");
        }

        this.NotifyErrorsChanged();
        return !this.ShowError;
    }

    private void SetErrorMessages(IEnumerable<string> errors)
    {
        this.ErrorMessages.Clear();
        foreach (var error in errors)
        {
            this.ErrorMessages.Add(error);
        }

        this.NotifyErrorsChanged();
    }

    private void NotifyErrorsChanged()
    {
        this.OnPropertyChanged(nameof(this.ShowError));
        this.OnPropertyChanged(nameof(this.ErrorMessage));
    }
}
