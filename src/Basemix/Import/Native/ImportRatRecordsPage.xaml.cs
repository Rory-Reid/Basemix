using Basemix.Services;

namespace Basemix.Import.Native;

public partial class ImportRatRecordsPage : ContentPage
{
    private ImportRatRecordsViewModel? viewModel;

    public ImportRatRecordsPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<ImportRatRecordsViewModel>();
            await this.viewModel.InitializeAsync();
        }

        this.Refresh();
    }

    private void Refresh()
    {
        if (this.viewModel == null)
        {
            return;
        }

        var vm = this.viewModel;
        this.LoadErrorLabel.Text = vm.LoadError;
        this.LoadErrorLabel.IsVisible = !string.IsNullOrEmpty(vm.LoadError);

        var validation = vm.ValidationResult;
        this.SummarySection.IsVisible = validation != null;
        if (validation != null)
        {
            this.RatsCountLabel.Text = $"Loaded rats: {validation.NumberOfRatsToAdd}";
            this.LittersCountLabel.Text = $"Loaded litters: {validation.NumberOfLittersToAdd}";
            this.OwnersCountLabel.Text = $"Loaded owners: {validation.NumberOfOwnersToAdd}";
            this.ProblemsList.Children.Clear();
            this.ProblemsHeader.IsVisible = validation.Problems.Any();
            this.ProblemsHeader.Text = $"The following {validation.Problems.Count} problems were noted:";
            foreach (var problem in validation.Problems)
            {
                this.ProblemsList.Children.Add(new Label { Text = $"• {problem.Message}" });
            }
        }

        this.ImportSection.IsVisible = vm.LoadedData != null;
        this.ImportedLabel.IsVisible = vm.Imported;
    }

    private async void OnLoadClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        await this.viewModel.LoadSpreadsheet();
        this.Refresh();
    }

    private async void OnImportClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null || this.viewModel.LoadedData == null)
        {
            return;
        }

        this.ImportButton.IsEnabled = false;
        this.viewModel.OwnerName = this.OwnerNameEntry.Text;
        await this.viewModel.Import();
        this.ImportButton.IsEnabled = true;
        this.Refresh();
    }
}
