using Basemix.Lib.Pedigrees;
using Basemix.Services;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Settings.Native;

public partial class SettingsPage : ContentPage
{
    private static readonly PedigreeOrientation[] Orientations =
    {
        PedigreeOrientation.LeftToRight,
        PedigreeOrientation.RightToLeft,
        PedigreeOrientation.TopToBottom,
        PedigreeOrientation.BottomToTop
    };

    private static readonly string[] OrientationLabels =
    {
        "Left to right",
        "Right to left",
        "Top to bottom",
        "Bottom to top"
    };

    private SettingsViewModel? viewModel;

    public SettingsPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<SettingsViewModel>();
            await this.viewModel.InitializeAsync();
            this.BindingContext = this.viewModel;
        }

        this.Populate();
    }

    private void Populate()
    {
        if (this.viewModel == null)
        {
            return;
        }

        var profile = this.viewModel.Profile;
        this.RatteryNameEntry.Text = profile.RatteryName;
        this.AgeWeeksEntry.Text = profile.AgeDisplay.WeeksBeforeMonths.ToString();
        this.FooterEntry.Text = profile.Pedigree.Footer;
        this.ShowSexSwitch.IsToggled = profile.Pedigree.ShowSex;
        this.OrientationPicker.ItemsSource = OrientationLabels.ToList();
        this.OrientationPicker.SelectedIndex = Math.Max(0, Array.IndexOf(Orientations, profile.Pedigree.Pdf.Orientation));
        this.FontLabel.Text = $"Font family: {profile.Pedigree.Pdf.Font} (currently fixed)";
        this.PhotoMaxResEntry.Text = profile.Photo.MaxResolution.ToString();
        this.CompressSwitch.IsToggled = profile.Photo.CompressionEnabled;
        this.MinBirthEntry.Text = profile.LitterEstimation.MinBirthDaysAfterPairing.ToString();
        this.MaxBirthEntry.Text = profile.LitterEstimation.MaxBirthDaysAfterPairing.ToString();
        this.WeaningEntry.Text = profile.LitterEstimation.MinWeaningDaysAfterBirth.ToString();
        this.SeparationEntry.Text = profile.LitterEstimation.MinSeparationDaysAfterBirth.ToString();
        this.RehomeEntry.Text = profile.LitterEstimation.MinRehomeDaysAfterBirth.ToString();
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        this.ErrorMessageLabel.IsVisible = false;

        if (!this.TryReadInt(this.AgeWeeksEntry.Text, out var weeks) ||
            !this.TryReadInt(this.PhotoMaxResEntry.Text, out var maxRes) ||
            !this.TryReadInt(this.MinBirthEntry.Text, out var minBirth) ||
            !this.TryReadInt(this.MaxBirthEntry.Text, out var maxBirth) ||
            !this.TryReadInt(this.WeaningEntry.Text, out var weaning) ||
            !this.TryReadInt(this.SeparationEntry.Text, out var separation) ||
            !this.TryReadInt(this.RehomeEntry.Text, out var rehome))
        {
            this.ErrorMessageLabel.Text = "Enter valid numbers for all numeric settings.";
            this.ErrorMessageLabel.IsVisible = true;
            return;
        }

        var profile = this.viewModel.Profile;
        profile.RatteryName = this.RatteryNameEntry.Text;
        profile.AgeDisplay.WeeksBeforeMonths = weeks;
        profile.Pedigree.Footer = this.FooterEntry.Text;
        profile.Pedigree.ShowSex = this.ShowSexSwitch.IsToggled;
        profile.Pedigree.Pdf.Orientation = Orientations[Math.Max(0, this.OrientationPicker.SelectedIndex)];
        profile.Photo.MaxResolution = maxRes;
        profile.Photo.CompressionEnabled = this.CompressSwitch.IsToggled;
        profile.LitterEstimation.MinBirthDaysAfterPairing = minBirth;
        profile.LitterEstimation.MaxBirthDaysAfterPairing = maxBirth;
        profile.LitterEstimation.MinWeaningDaysAfterBirth = weaning;
        profile.LitterEstimation.MinSeparationDaysAfterBirth = separation;
        profile.LitterEstimation.MinRehomeDaysAfterBirth = rehome;

        if (await this.viewModel.SaveAsync())
        {
            await ServiceHelper.GetRequiredService<IUserMessageService>().ShowSuccessAsync("Settings saved.");
        }
        else
        {
            this.ErrorMessageLabel.Text = "Settings are invalid and could not be saved:\n" +
                                          string.Join('\n', this.viewModel.ErrorMessages.Select(m => $"• {m}"));
            this.ErrorMessageLabel.IsVisible = true;
        }
    }

    private bool TryReadInt(string? text, out int value) => int.TryParse(text, out value);

    private void OnDeathReasonsClicked(object? sender, EventArgs e)
    {
        this.viewModel?.Nav.NavigateTo("/settings/death-reasons");
    }

    private async void OnToggleInterfaceClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null && await this.ConfirmAsync(this.viewModel.ToggleUiPrompt))
        {
            await this.viewModel.ToggleUiAsync();
        }
    }
}
