using Basemix.Lib.Settings;
using Basemix.Lib.Settings.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Settings;

public class SettingsViewModel : ConfirmingViewModel, IInitializableViewModel
{
    public IProfileRepository Repository { get; set; } = null!;
    public IUiModeStore UiModeStore { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;

    private bool settingsLoaded;
    private Profile profile = null!;
    private bool usingNewUi;
    private string? uiChangeMessage;

    public bool SettingsLoaded
    {
        get => this.settingsLoaded;
        private set => this.SetProperty(ref this.settingsLoaded, value);
    }

    public List<string> ErrorMessages { get; } = new();
    public bool ShowError => this.ErrorMessages.Any();

    public Profile Profile
    {
        get => this.profile;
        private set => this.SetProperty(ref this.profile, value);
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
            this.Nav.Back();
        }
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

        return !this.ShowError;
    }
}
