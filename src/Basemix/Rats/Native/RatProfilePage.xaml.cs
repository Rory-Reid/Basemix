using Basemix.Services;
using Basemix.Shared.Native;

namespace Basemix.Rats.Native;

[QueryProperty(nameof(RatId), "id")]
public partial class RatProfilePage : ContentPage
{
    private RatProfileViewModel? viewModel;

    public RatProfilePage()
    {
        this.InitializeComponent();
    }

    public string RatId { get; set; } = string.Empty;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        this.viewModel = ServiceHelper.GetRequiredService<RatProfileViewModel>();
        if (long.TryParse(this.RatId, out var id))
        {
            this.viewModel.Id = id;
        }

        await this.viewModel.InitializeAsync();

        this.Body.IsVisible = this.viewModel.RatLoaded;
        this.Missing.IsVisible = !this.viewModel.RatLoaded;
        if (!this.viewModel.RatLoaded)
        {
            return;
        }

        this.BindingContext = this.viewModel;
        this.RefreshDetails();
    }

    private void RefreshDetails()
    {
        if (this.viewModel == null)
        {
            return;
        }

        var vm = this.viewModel;
        var rat = vm.Rat;

        this.PhotoImage.Source = PhotoHelper.ToImageSource(vm.Photo);
        this.PhotoImage.IsVisible = vm.Photo != null;
        this.MissingPhotoLabel.IsVisible = vm.PhotoMissing;

        if (rat.OwnerId != null)
        {
            this.OwnerLabel.Text = $"Owned by {rat.OwnerName ?? "Unnamed Owner"}";
            this.OwnerLabel.IsVisible = true;
        }
        else
        {
            this.OwnerLabel.Text = rat.Owned ? "Owned by me" : "Not owned";
            this.OwnerLabel.IsVisible = true;
        }

        this.OwnerUpdatesButton.IsVisible = rat.OwnerId != null || !rat.Owned;

        this.SetLabel(this.DobLabel, $"Date of birth: {rat.DateOfBirth}", rat.DateOfBirth.HasValue);
        if (rat.DateOfBirth.HasValue && !vm.RatTooOld)
        {
            var age = vm.RatAge;
            if (vm.RatIsSenior)
            {
                age += " (age will not be calculated after 4 years unless date of death is set)";
            }

            this.SetLabel(this.AgeLabel, $"Age: {age}", true);
        }
        else
        {
            this.AgeLabel.IsVisible = false;
        }

        this.SetLabel(this.DodLabel, $"Date of death: {rat.DateOfDeath}", rat.DateOfDeath.HasValue);
        this.SetLabel(this.CauseLabel, $"Cause of death: {rat.DeathReason?.Reason}", rat.DeathReason != null);
        this.SetLabel(this.SexLabel, $"Sex: {rat.Sex}", rat.Sex != null);
        this.SetLabel(this.VarietyLabel, $"Variety: {rat.Variety}", !string.IsNullOrEmpty(rat.Variety));
        this.SetLabel(this.NotesLabel, rat.Notes, !string.IsNullOrEmpty(rat.Notes));

        this.NoPedigree.IsVisible = !vm.PedigreeLoaded;
        this.PedigreeSection.IsVisible = vm.PedigreeLoaded;

        if (vm.ExportSuccess is true)
        {
            this.ExportMessage.Text = "Export successful!";
            this.ExportMessage.IsVisible = true;
        }
        else if (vm.ExportSuccess is false)
        {
            this.ExportMessage.Text = "Export failed! Check the Tools page for the error details.";
            this.ExportMessage.IsVisible = true;
        }
        else
        {
            this.ExportMessage.IsVisible = false;
        }
    }

    private void SetLabel(Label label, string? text, bool visible)
    {
        label.Text = text;
        label.IsVisible = visible;
    }

    private void OnEditClicked(object? sender, EventArgs e) => this.viewModel?.Edit();

    private void OnOwnerUpdatesClicked(object? sender, EventArgs e) => this.viewModel?.OpenOwnerUpdates();

    private async void OnNewLitterClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.NewLitter();
        }
    }

    private void OnLitterTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long id)
        {
            this.viewModel?.OpenLitterProfile(id);
        }
    }

    private async void OnExportClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        var exportPage = new PedigreeExportPage(this.viewModel);
        await Shell.Current.Navigation.PushModalAsync(new NavigationPage(exportPage));
        this.RefreshDetails();
    }

    private void OnExpandAllClicked(object? sender, EventArgs e) => this.viewModel?.ExpandAllPedigree();

    private void OnCollapseAllClicked(object? sender, EventArgs e) => this.viewModel?.CollapseAllPedigree();

    private void OnPedigreeToggleClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: string path })
        {
            this.viewModel?.TogglePedigreeRow(path);
        }
    }

    private void OnPedigreeRatTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long ratId)
        {
            this.viewModel?.OpenRatProfile(ratId);
        }
    }
}
