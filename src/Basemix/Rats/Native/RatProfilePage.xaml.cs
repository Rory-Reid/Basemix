using System.Globalization;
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

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<RatProfileViewModel>();
            if (long.TryParse(this.RatId, out var id))
            {
                this.viewModel.Id = id;
            }
        }

        this.BindingContext = null;
        await Task.Run(() => this.viewModel.InitializeAsync());
        this.BindingContext = this.viewModel;

        this.Body.IsVisible = this.viewModel.RatLoaded;
        this.Missing.IsVisible = !this.viewModel.RatLoaded;
        if (!this.viewModel.RatLoaded)
        {
            return;
        }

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

        var hasPhoto = vm.Photo != null;
        this.PhotoImage.Source = PhotoHelper.ToImageSource(vm.Photo);
        this.PhotoImage.IsVisible = hasPhoto;
        this.PhotoFrame.IsVisible = hasPhoto;
        this.MissingPhotoLabel.IsVisible = vm.PhotoMissing;

        if (rat.OwnerId != null)
        {
            this.OwnerLabel.Text = rat.OwnerName ?? "Unnamed Owner";
            this.OwnerLabel.TextColor = Color.FromArgb("#0692AA");
        }
        else
        {
            this.OwnerLabel.Text = rat.Owned ? "Owned by me" : "Not owned";
            this.OwnerLabel.TextColor = Color.FromArgb("#1C1C1E");
        }

        this.OwnerUpdatesButton.IsVisible = rat.OwnerId != null || !rat.Owned;

        this.SetRow(this.SexRow, this.SexLabel, rat.Sex?.ToString(), rat.Sex != null);
        this.SetRow(this.DobRow, this.DobLabel, FormatDate(rat.DateOfBirth), rat.DateOfBirth.HasValue);
        if (rat.DateOfBirth.HasValue && !vm.RatTooOld)
        {
            var age = vm.RatAge;
            if (vm.RatIsSenior)
            {
                age += " (age will not be calculated after 4 years unless date of death is set)";
            }

            this.SetRow(this.AgeRow, this.AgeLabel, age, true);
        }
        else
        {
            this.AgeRow.IsVisible = false;
        }

        this.SetRow(this.DodRow, this.DodLabel, FormatDate(rat.DateOfDeath), rat.DateOfDeath.HasValue);
        this.SetRow(this.CauseRow, this.CauseLabel, rat.DeathReason?.Reason, rat.DeathReason != null);
        this.SetRow(this.VarietyRow, this.VarietyLabel, rat.Variety, !string.IsNullOrEmpty(rat.Variety));
        this.SetRow(this.NotesRow, this.NotesLabel, rat.Notes, !string.IsNullOrEmpty(rat.Notes));

        this.NoLittersLabel.IsVisible = vm.LitterSummaries.Count == 0;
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

    private void SetRow(Grid row, Label label, string? text, bool visible)
    {
        label.Text = text;
        row.IsVisible = visible;
    }

    private static string? FormatDate(DateOnly? date) =>
        date?.ToString("d MMM yyyy");

    private void OnEditClicked(object? sender, EventArgs e) => this.viewModel?.Edit();

    private void OnOwnerUpdatesClicked(object? sender, EventArgs e) => this.viewModel?.OpenOwnerUpdates();

    private void OnOwnerTapped(object? sender, TappedEventArgs e) => this.viewModel?.OpenOwnerProfile();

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
        await Shell.Current.Navigation.PushModalAsync(ModalNavigation.Create(exportPage));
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

    private void OnPedigreeRatClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: long ratId })
        {
            this.viewModel?.OpenRatProfile(ratId);
        }
    }
}

public class HasTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text && !string.IsNullOrWhiteSpace(text);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
